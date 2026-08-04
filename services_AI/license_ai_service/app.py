from __future__ import annotations

import base64
import logging
import re
import threading
import time
import uuid
from contextlib import asynccontextmanager
from dataclasses import dataclass
from difflib import SequenceMatcher
from pathlib import Path
from typing import Any, Dict, List, Literal, Optional

import cv2
import numpy as np
from fastapi import Depends, FastAPI, Header, HTTPException, Request, status
from pydantic import BaseModel, Field, SecretStr
from pydantic_settings import BaseSettings, SettingsConfigDict

from paddleocr import PaddleOCR

# ============================================================
# 1) Configuration
# ============================================================


class Settings(BaseSettings):
    """Application settings loaded and validated from environment variables."""

    model_config = SettingsConfigDict(
        env_file=".env",
        env_file_encoding="utf-8",
        extra="ignore",
        case_sensitive=False,
    )

    app_name: str = "Pharmacy License Verification AI Service"
    app_version: str = "1.0.0"
    environment: Literal["development", "testing", "production"] = "development"

    # OCR
    ocr_lang: str = "ar"
    ocr_text_detection_model: str = "PP-OCRv5_mobile_det"
    ocr_text_recognition_model: str = "arabic_PP-OCRv5_mobile_rec"
    use_doc_orientation_classify: bool = False
    use_doc_unwarping: bool = False
    use_textline_orientation: bool = True
    ocr_min_word_score: float = 0.4

    # Name matching
    min_name_match_score: float = 0.75

    # Request limits
    max_image_mb: int = 8

    # Access control (service-to-service, called from ASP.NET only)
    service_api_key: Optional[SecretStr] = None

    @property
    def max_image_bytes(self) -> int:
        return self.max_image_mb * 1024 * 1024


settings = Settings()


# ============================================================
# 2) Logging
# ============================================================


logging.basicConfig(
    level=logging.INFO,
    format="%(asctime)s | %(levelname)s | %(name)s | %(message)s",
)
logger = logging.getLogger("license_ai")


# ============================================================
# 3) API schemas
# ============================================================


class VerifyLicenseRequest(BaseModel):
    registered_name: str = Field(min_length=2, max_length=200)
    file_name: str = Field(min_length=1, max_length=260)
    content_type: Literal["image/jpeg", "image/png"]
    base64_data: str = Field(min_length=20, max_length=14_000_000)


class ExtractLicenseRequest(BaseModel):
    file_name: str = Field(min_length=1, max_length=260)
    content_type: Literal["image/jpeg", "image/png"]
    base64_data: str = Field(min_length=20, max_length=14_000_000)


class ExtractedLicenseData(BaseModel):
    full_name: Optional[str] = None
    parent_name: Optional[str] = None
    birth_place: Optional[str] = None
    birth_year: Optional[str] = None
    registry_number: Optional[str] = None
    registry_date: Optional[str] = None
    decree_number: Optional[str] = None
    decree_date: Optional[str] = None
    document_serial_number: Optional[str] = None
    raw_text: str
    ocr_avg_confidence: float


class MatchResult(BaseModel):
    registered_name: str
    extracted_name: Optional[str] = None
    match_score: float
    is_match: bool
    threshold: float


class VerifyLicenseResponse(BaseModel):
    success: bool
    is_readable: bool
    rejection_reason: Optional[str] = None
    extracted: Optional[ExtractedLicenseData] = None
    match: Optional[MatchResult] = None
    request_id: str
    latency_ms: int


class ExtractLicenseResponse(BaseModel):
    success: bool
    is_readable: bool
    rejection_reason: Optional[str] = None
    extracted: Optional[ExtractedLicenseData] = None
    request_id: str
    latency_ms: int


# ============================================================
# 4) Arabic text utilities (normalization, digit conversion, matching)
# ============================================================

_ARABIC_DIACRITICS = re.compile(r"[\u0617-\u061A\u064B-\u0652\u0670\u06D6-\u06ED]")

# Eastern Arabic-Indic and Persian digits -> Western digits.
_DIGIT_MAP = str.maketrans(
    "٠١٢٣٤٥٦٧٨٩۰۱۲۳۴۵۶۷۸۹",
    "01234567890123456789",
)


def to_western_digits(text: str) -> str:
    return text.translate(_DIGIT_MAP)


def normalize_arabic_name(text: Optional[str]) -> str:
    """Normalize an Arabic name for comparison only (not for display)."""
    if not text:
        return ""
    value = text.strip()
    value = _ARABIC_DIACRITICS.sub("", value)
    value = value.replace("ـ", "")
    value = re.sub(r"[أإآٱ]", "ا", value)
    value = value.replace("ى", "ي").replace("ؤ", "و").replace("ئ", "ي").replace("ة", "ه")
    value = re.sub(r"[^\u0600-\u06FF\s]", " ", value)
    value = re.sub(r"\s+", " ", value).strip()
    return value


def _per_token_best_scores(tokens_x: List[str], tokens_y: List[str]) -> List[float]:
    """
    For each token in tokens_x, find its best character-level similarity
    against any token in tokens_y. Unlike an exact-match token intersection,
    a single OCR-dropped/added letter inside a word only lowers that word's
    score slightly instead of zeroing it out.
    """
    if not tokens_x or not tokens_y:
        return []
    scores = []
    for token in tokens_x:
        best = max(SequenceMatcher(None, token, other).ratio() for other in tokens_y)
        scores.append(best)
    return scores


def name_match_score(name_a: Optional[str], name_b: Optional[str]) -> float:
    """
    Score two Arabic names in [0, 1].

    Combines:
    - Fuzzy token similarity (robust to word order / a missing middle name /
      a single OCR typo inside a word — unlike an exact-match Dice
      coefficient, which drops a token's contribution to zero on any
      character mismatch)
    - Character-level sequence ratio over the full name (robust to small
      OCR typos and to token-order noise)

    The token similarity itself blends the *average* per-token score with
    the *worst* per-token score (equal weight). The average alone lets one
    exactly-matching word (e.g. a shared first name) mask a completely
    different other word (e.g. a different family name) — two different
    people named "Sarin al-Haj" and "Sarin al-Bash" would otherwise score
    as a match just because "Sarin" matches perfectly. Folding in the worst
    per-token score means a genuinely mismatched word drags the score down
    even when another word matches exactly.
    """
    norm_a = normalize_arabic_name(name_a)
    norm_b = normalize_arabic_name(name_b)
    if not norm_a or not norm_b:
        return 0.0

    tokens_a = norm_a.split()
    tokens_b = norm_b.split()

    token_sim = 0.0
    if tokens_a and tokens_b:
        per_token_scores = _per_token_best_scores(tokens_a, tokens_b) + _per_token_best_scores(
            tokens_b, tokens_a
        )
        avg_score = sum(per_token_scores) / len(per_token_scores)
        worst_score = min(per_token_scores)
        token_sim = 0.5 * avg_score + 0.5 * worst_score

    seq_ratio = SequenceMatcher(None, norm_a, norm_b).ratio()
    return round(0.7 * token_sim + 0.3 * seq_ratio, 4)


# ============================================================
# 5) License text parsing
#
# NOTE: These patterns are tuned to a Syrian Ministry of Health pharmacy
# practice license ("ترخيص بمزاولة مهنة الصيدلة"), which reads as one
# flowing sentence rather than clean label:value fields, roughly:
#
#   "ترخّص <name> بنت/ابن <parent> المولود(ة) في <place> عام <year>
#    والمسجل(ة) في سجل الصيادلة رقم <n> وتاريخ <date> ..."
#
# OCR output is noisy (missing shadda marks, extra/missing spaces), so
# every pattern below is intentionally loose. Validate against more real
# samples and adjust these regexes before relying on this in production.
# ============================================================

_DATE_RE = r"\d{1,4}[/.\-]\d{1,2}[/.\-]\d{1,4}"

_NAME_WITH_PARENT_RE = re.compile(
    r"ترخ[\u0600-\u06FF]{0,3}[^\u0600-\u06FF]*(?P<name>[\u0600-\u06FF ]+?)\s+"
    r"(?:بن[\u0600-\u06FF]{0,3}|ابن)\s+"
    r"(?P<parent>[\u0600-\u06FF]+)\s+الم[\u0600-\u06FF]*\s+في"
)

_NAME_ONLY_RE = re.compile(
    r"ترخ[\u0600-\u06FF]{0,3}[^\u0600-\u06FF]*(?P<name>[\u0600-\u06FF ]+?)\s+"
    r"الم(?:ولود|وله|ولوده)[\u0600-\u06FF]*\s+في"
)

_BIRTH_RE = re.compile(
    r"المولود[ةه]?\s+في\s+(?P<place>[\u0600-\u06FF]+)\s+عام\s+(?P<year>\d{4})"
)

_REGISTRY_NUMBER_RE = re.compile(r"سجل\s+الصيادل[ةه]\s*رقم\s*(?P<reg>\d+)")

_REGISTRY_DATE_RE = re.compile(
    r"سجل\s+الصيادل[ةه]\s*رقم\s*\d+\s*و?تاريخ\s*(?P<date>" + _DATE_RE + r")"
)

_DECREE_RE = re.compile(
    r"المرسوم\s+التشريعي\s+رقم\s*(?P<decree_no>\d+)\s+الصادر\s+في\s+"
    r"(?P<decree_date>" + _DATE_RE + r")"
)

_ALL_RAQM_RE = re.compile(r"رقم\s*(?P<num>\d{3,6})")


def _first_match(pattern: re.Pattern, text: str) -> Optional[re.Match]:
    match = pattern.search(text)
    return match if match else None


def _document_serial_number(text: str) -> Optional[str]:
    """
    Best-effort extraction of the standalone serial number that typically
    appears in a corner of the document. We exclude numbers that are part
    of a known labeled field (registry number, decree number) so we don't
    pick those up by mistake.
    """
    excluded: set[str] = set()
    reg_match = _REGISTRY_NUMBER_RE.search(text)
    if reg_match:
        excluded.add(reg_match.group("reg"))
    decree_match = _DECREE_RE.search(text)
    if decree_match:
        excluded.add(decree_match.group("decree_no"))

    for match in _ALL_RAQM_RE.finditer(text):
        number = match.group("num")
        if number not in excluded:
            return number
    return None


def parse_license_fields(raw_text: str) -> Dict[str, Optional[str]]:
    text = to_western_digits(raw_text)
    text = _ARABIC_DIACRITICS.sub("", text)
    text = re.sub(r"\s+", " ", text).strip()

    fields: Dict[str, Optional[str]] = {
        "full_name": None,
        "parent_name": None,
        "birth_place": None,
        "birth_year": None,
        "registry_number": None,
        "registry_date": None,
        "decree_number": None,
        "decree_date": None,
        "document_serial_number": None,
    }

    match = _first_match(_NAME_WITH_PARENT_RE, text)
    if match:
        fields["full_name"] = match.group("name").strip()
        fields["parent_name"] = match.group("parent").strip()
    else:
        match = _first_match(_NAME_ONLY_RE, text)
        if match:
            fields["full_name"] = match.group("name").strip()

    birth_match = _first_match(_BIRTH_RE, text)
    if birth_match:
        fields["birth_place"] = birth_match.group("place").strip()
        fields["birth_year"] = birth_match.group("year").strip()

    reg_match = _first_match(_REGISTRY_NUMBER_RE, text)
    if reg_match:
        fields["registry_number"] = reg_match.group("reg").strip()

    reg_date_match = _first_match(_REGISTRY_DATE_RE, text)
    if reg_date_match:
        fields["registry_date"] = reg_date_match.group("date").strip()

    decree_match = _first_match(_DECREE_RE, text)
    if decree_match:
        fields["decree_number"] = decree_match.group("decree_no").strip()
        fields["decree_date"] = decree_match.group("decree_date").strip()

    fields["document_serial_number"] = _document_serial_number(text)

    return fields


# ============================================================
# 6) OCR engine
# ============================================================


class LicenseOCREngine:
    """
    Thin wrapper around PaddleOCR.

    The underlying Paddle inference engine is not guaranteed to be
    thread-safe for concurrent `predict` calls, so all OCR calls are
    serialized behind a lock. Run this service with a single worker per
    container and scale horizontally with more containers, same as any
    other single-process ML model server.
    """

    def __init__(self, cfg: Settings):
        self.cfg = cfg
        self._ocr: Optional[PaddleOCR] = None
        self._lock = threading.Lock()

    def _ensure_loaded(self) -> None:
        if self._ocr is not None:
            return
        with self._lock:
            if self._ocr is None:
                logger.info("Loading PaddleOCR model (lang=%s)...", self.cfg.ocr_lang)
                ocr_options: Dict[str, Any] = {
                    "text_detection_model_name": self.cfg.ocr_text_detection_model,
                    "text_recognition_model_name": self.cfg.ocr_text_recognition_model,
                    "use_doc_orientation_classify": self.cfg.use_doc_orientation_classify,
                    "use_doc_unwarping": self.cfg.use_doc_unwarping,
                    "use_textline_orientation": self.cfg.use_textline_orientation,
                    "enable_mkldnn": False,
                }
                if not self.cfg.ocr_text_detection_model and not self.cfg.ocr_text_recognition_model:
                    ocr_options["lang"] = self.cfg.ocr_lang
                self._ocr = PaddleOCR(**ocr_options)
                logger.info("PaddleOCR model loaded")

    def run(self, image_bgr: np.ndarray) -> tuple[str, float]:
        self._ensure_loaded()
        assert self._ocr is not None

        with self._lock:
            results = self._ocr.predict(
                image_bgr,
                use_doc_orientation_classify=self.cfg.use_doc_orientation_classify,
                use_doc_unwarping=self.cfg.use_doc_unwarping,
                use_textline_orientation=self.cfg.use_textline_orientation,
            )

        texts: List[str] = []
        scores: List[float] = []
        for res in results:
            try:
                rec_texts = res["rec_texts"]
                rec_scores = res["rec_scores"]
            except Exception:
                rec_texts = getattr(res, "rec_texts", [])
                rec_scores = getattr(res, "rec_scores", [])
            for word_text, word_score in zip(rec_texts, rec_scores):
                if word_text and word_text.strip() and float(word_score) >= self.cfg.ocr_min_word_score:
                    texts.append(word_text.strip())
                    scores.append(float(word_score))

        full_text = " ".join(texts)
        avg_confidence = round(sum(scores) / len(scores), 4) if scores else 0.0
        return full_text, avg_confidence


# ============================================================
# 7) Image decoding and pipeline
# ============================================================


def decode_base64_image(base64_data: str) -> bytes:
    try:
        content = base64.b64decode(base64_data, validate=True)
    except Exception as exception:
        raise HTTPException(
            status_code=status.HTTP_400_BAD_REQUEST,
            detail="ترميز base64 للصورة غير صالح.",
        ) from exception

    if len(content) > settings.max_image_bytes:
        raise HTTPException(
            status_code=status.HTTP_413_REQUEST_ENTITY_TOO_LARGE,
            detail=f"حجم الصورة يتجاوز الحد المسموح ({settings.max_image_mb} MB).",
        )
    return content


def bytes_to_bgr_image(content: bytes) -> np.ndarray:
    array = np.frombuffer(content, dtype=np.uint8)
    image = cv2.imdecode(array, cv2.IMREAD_COLOR)
    if image is None:
        raise HTTPException(
            status_code=status.HTTP_400_BAD_REQUEST,
            detail="تعذر فتح الصورة. تأكد أن الملف JPG أو PNG صالح.",
        )
    return image


@dataclass
class ExtractionOutcome:
    is_readable: bool
    rejection_reason: Optional[str]
    data: Optional[ExtractedLicenseData]


def extract_license(engine: LicenseOCREngine, content: bytes) -> ExtractionOutcome:
    image = bytes_to_bgr_image(content)

    try:
        raw_text, avg_confidence = engine.run(image)
    except Exception as exception:
        logger.exception("OCR failed")
        raise HTTPException(
            status_code=status.HTTP_503_SERVICE_UNAVAILABLE,
            detail="تعذرت قراءة الترخيص حاليًا. حاول مرة أخرى.",
        ) from exception

    if not raw_text.strip():
        return ExtractionOutcome(
            is_readable=False,
            rejection_reason="لم يتم العثور على نص واضح في الصورة. ارفع صورة أوضح وغير مائلة.",
            data=None,
        )

    fields = parse_license_fields(raw_text)

    if not fields["full_name"]:
        return ExtractionOutcome(
            is_readable=False,
            rejection_reason=(
                "تم قراءة نص من الصورة لكن تعذر التعرف على اسم صاحب الترخيص. "
                "تأكد أن الصورة كاملة وواضحة وغير مقصوصة عند اسم المرخّص له."
            ),
            data=ExtractedLicenseData(
                raw_text=raw_text,
                ocr_avg_confidence=avg_confidence,
            ),
        )

    return ExtractionOutcome(
        is_readable=True,
        rejection_reason=None,
        data=ExtractedLicenseData(
            raw_text=raw_text,
            ocr_avg_confidence=avg_confidence,
            **fields,
        ),
    )


# ============================================================
# 8) Application resources, lifecycle, and security
# ============================================================


@dataclass
class AppResources:
    cfg: Settings
    engine: LicenseOCREngine


def request_guard(
    request: Request,
    x_api_key: Optional[str] = Header(default=None, alias="X-API-Key"),
) -> None:
    configured_key = settings.service_api_key.get_secret_value() if settings.service_api_key else None
    if configured_key:
        import secrets

        if not x_api_key or not secrets.compare_digest(x_api_key, configured_key):
            raise HTTPException(
                status_code=status.HTTP_401_UNAUTHORIZED,
                detail="API key غير صالح",
            )


@asynccontextmanager
async def lifespan(app: FastAPI):
    engine = LicenseOCREngine(settings)
    app.state.resources = AppResources(cfg=settings, engine=engine)
    logger.info("Service ready (model loads lazily on first request)")
    yield


app = FastAPI(
    title=settings.app_name,
    description=(
        "Internal AI microservice: extracts fields from a pharmacy practice "
        "license image with PaddleOCR and matches the extracted name against "
        "the name entered at registration."
    ),
    version=settings.app_version,
    lifespan=lifespan,
)


@app.middleware("http")
async def request_metadata(request: Request, call_next):
    request_id = request.headers.get("X-Request-ID") or uuid.uuid4().hex
    request.state.request_id = request_id
    started = time.perf_counter()
    response = await call_next(request)
    response.headers["X-Request-ID"] = request_id
    response.headers["X-Process-Time-Ms"] = str(round((time.perf_counter() - started) * 1000, 2))
    return response


def get_resources(request: Request) -> AppResources:
    resources = getattr(request.app.state, "resources", None)
    if resources is None:
        raise HTTPException(status_code=503, detail="الخدمة لم تجهز بعد")
    return resources


# ============================================================
# 9) Endpoints
# ============================================================


@app.get("/")
def home() -> Dict[str, Any]:
    return {
        "message": f"{settings.app_name} is running",
        "version": settings.app_version,
        "docs": "/docs",
        "health": "/health/live",
    }


@app.get("/health/live")
def health_live() -> Dict[str, str]:
    return {"status": "ok"}


@app.post(
    "/extract-license",
    response_model=ExtractLicenseResponse,
    dependencies=[Depends(request_guard)],
)
def extract_license_endpoint(
    payload: ExtractLicenseRequest,
    request: Request,
) -> ExtractLicenseResponse:
    """Extraction only — no name matching. Useful for debugging/QA."""
    started = time.perf_counter()
    resources = get_resources(request)
    request_id = request.state.request_id

    content = decode_base64_image(payload.base64_data)
    outcome = extract_license(resources.engine, content)

    return ExtractLicenseResponse(
        success=True,
        is_readable=outcome.is_readable,
        rejection_reason=outcome.rejection_reason,
        extracted=outcome.data,
        request_id=request_id,
        latency_ms=round((time.perf_counter() - started) * 1000),
    )


@app.post(
    "/verify-license",
    response_model=VerifyLicenseResponse,
    dependencies=[Depends(request_guard)],
)
def verify_license_endpoint(
    payload: VerifyLicenseRequest,
    request: Request,
) -> VerifyLicenseResponse:
    """
    Full pipeline used at pharmacist registration:
    OCR -> parse fields -> compare extracted name with the registration name.

    ASP.NET is expected to make the final accept/reject decision, but this
    endpoint already returns a ready-to-use `is_match` boolean and score so
    ASP.NET does not need to re-implement Arabic name comparison.
    """
    started = time.perf_counter()
    resources = get_resources(request)
    request_id = request.state.request_id

    content = decode_base64_image(payload.base64_data)
    outcome = extract_license(resources.engine, content)

    match_result: Optional[MatchResult] = None
    if outcome.is_readable and outcome.data and outcome.data.full_name:
        score = name_match_score(payload.registered_name, outcome.data.full_name)
        match_result = MatchResult(
            registered_name=payload.registered_name,
            extracted_name=outcome.data.full_name,
            match_score=score,
            is_match=score >= settings.min_name_match_score,
            threshold=settings.min_name_match_score,
        )
    else:
        match_result = MatchResult(
            registered_name=payload.registered_name,
            extracted_name=outcome.data.full_name if outcome.data else None,
            match_score=0.0,
            is_match=False,
            threshold=settings.min_name_match_score,
        )

    return VerifyLicenseResponse(
        success=True,
        is_readable=outcome.is_readable,
        rejection_reason=outcome.rejection_reason,
        extracted=outcome.data,
        match=match_result,
        request_id=request_id,
        latency_ms=round((time.perf_counter() - started) * 1000),
    )
