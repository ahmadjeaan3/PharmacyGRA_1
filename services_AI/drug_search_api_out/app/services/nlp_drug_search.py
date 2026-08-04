# -*- coding: utf-8 -*-
"""
nlp_drug_search.py
===================
محرّك بحث ذكي عن أسماء الأدوية، مصمم للتعامل مع أخطاء المستخدم الشائعة:

    1. الأخطاء الإملائية / الكتابة الناقصة   -> "هل تقصد ...؟"
    2. الكتابة بلوحة مفاتيح خاطئة (عربي بدل إنكليزي أو العكس)
    3. كتابة اسم الدواء بنطقه العربي بدل اسمه اللاتيني (Phonetic)
    4. أسماء مستعارة/دارجة ما إلها علاقة صوتية مباشرة بالاسم العلمي
       (مثلاً "بندول" -> Panadol) عن طريق قاموس Aliases
    5. البحث بالاستخدام/الاستطباب ("خافض حرارة"، "مضاد حيوي"...) عبر
       قاموس يدوي بسيط يربط كل مادة فعالة معروفة (composition) بكلمات
       استخدام عربية - Deterministic بالكامل، بدون أي نموذج ذكاء
       اصطناعي أو اعتماديات ثقيلة.

هالنسخة (v2) بتضيف فوق النواة الأصلية:
    - قاموس Aliases (يدوي مدمج بالكود + تلقائي مبني من قاعدة البيانات
      نفسها + ملف خارجي اختياري aliases.json)
    - تطبيع أقوى (أرقام عربية، تطويل/تكرار حروف، حروف فارسية شائعة)
    - تحويل صوتي عربي->لاتيني موسّع (بدائل أكتر لأصوات ما إلها مقابل
      بالعربي: P/B، Q/K، C/K، TH/S...)
    - كشف لوحة مفاتيح محسّن: بيدعم النص المختلط، وبيسلسل تصحيح لوحة
      المفاتيح مع التحويل الصوتي (هاي كانت الثغرة الأساسية بالنسخة
      الأولى - بحث متل "hsfdvdk" يلي قصدو "اسبيرين" ما كان يشتغل لأنو
      بعد تصحيح لوحة المفاتيح كنا منوقف عالنص العربي المصحح بلا ما
      نكمل نحوله صوتياً للاتيني عشان يطابق قاعدة بيانات أسماؤها لاتينية)
    - فهرس بحث (token index) يسرّع تصفية المرشحين قبل التطابق التقريبي
    - قاموس استخدام/استطباب (ingredient -> usage) مبني على composition
    - إعادة ترتيب (re-ranking) توحّد كل الإشارات (تطابق مباشر / alias /
      صوتي / لوحة مفاتيح / استخدام) بقائمة نتائج وحدة مرتبة
    - Cache خفيف على نتائج البحث (LRU بسيط بالذاكرة)

ملاحظة: طبقة البحث الدلالي (MiniLM Embeddings) يلي كانت موجودة بنسخة
سابقة اتشالت بالكامل بناءً على طلب صريح - المحرك هلق ما إله أي
اعتمادية على sentence-transformers أو numpy إطلاقاً، وكل ميزاته
(بما فيها البحث بالاستخدام/الاستطباب) Deterministic 100%.

الاعتماديات:
    pip install rapidfuzz          (الاعتمادية الوحيدة المطلوبة)

الاستخدام السريع (نفس الواجهة القديمة تماماً):
    from nlp_drug_search import DrugSearchEngine

    engine = DrugSearchEngine.from_json("drugs.json")
    result = engine.search("اوجمنتين")
    print(result.to_dict())
"""

from __future__ import annotations

import hashlib
import json
import re
import time
import unicodedata
from dataclasses import dataclass, field
from pathlib import Path
from typing import Dict, Iterable, List, Optional, Set, Tuple

from rapidfuzz import fuzz, process


# --------------------------------------------------------------------------- #
# 1) تطبيع النصوص (Normalization) - نسخة مقوّاة
# --------------------------------------------------------------------------- #

_ARABIC_DIACRITICS = re.compile(
    r"[\u0610-\u061A\u064B-\u065F\u06D6-\u06DC\u06DF-\u06E8\u06EA-\u06ED\u0640]"
)

_ARABIC_NORMALIZE_MAP = {
    "أ": "ا", "إ": "ا", "آ": "ا", "ٱ": "ا",
    "ى": "ي", "ئ": "ي",
    "ة": "ه",
    "ؤ": "و",
    # حروف فارسية/أردية شائعة الاستخدام غلط بدل أقرب حرف عربي
    "پ": "ب", "چ": "ج", "ژ": "ز", "گ": "ك",
}

# أرقام عربية/فارسية -> لاتينية (يساعد بمطابقة الجرعات: "٥٠٠" -> "500")
_ARABIC_DIGITS_MAP = str.maketrans("٠١٢٣٤٥٦٧٨٩۰۱۲۳۴۵۶۷۸۹", "01234567890123456789")

# تكرار حرف لاتيني أكتر من مرتين متتاليتين -> نرجّعه لمرتين بس
_LATIN_ELONGATION_RE = re.compile(r"([a-zA-Z])\1{2,}")
# نفس الفكرة للعربي - وبما إنو التطويل بالعربي أشيع، منرجعه لحرف وحيد
_ARABIC_ELONGATION_RE = re.compile(r"([\u0600-\u06FF])\1{1,}")


def strip_diacritics_latin(text: str) -> str:
    """يشيل أي تشكيل/رموز فوق الحروف اللاتينية (accents) مثل é -> e."""
    nfkd = unicodedata.normalize("NFKD", text)
    return "".join(c for c in nfkd if not unicodedata.combining(c))


def normalize_text(text: str) -> str:
    """
    تطبيع عام قوي: يشتغل على عربي ولاتيني سوا.
    - يشيل التشكيل العربي والتطويل (ـ)
    - يوحّد الحروف المتشابهة (أ/إ/آ -> ا، ة -> ه، پ -> ب ...)
    - يوحّد الأرقام العربية/الفارسية للاتينية
    - يقلّص تكرار الحروف الزائد (اسبيريييين -> اسبيرين)
    - يشيل الحركات اللاتينية (accents) و lowercase
    - يوحّد المسافات ويشيل رموز الترقيم غير المهمة
    """
    if not text:
        return ""
    text = text.strip()
    text = _ARABIC_DIACRITICS.sub("", text)
    for src, dst in _ARABIC_NORMALIZE_MAP.items():
        text = text.replace(src, dst)
    text = text.translate(_ARABIC_DIGITS_MAP)
    text = _ARABIC_ELONGATION_RE.sub(r"\1", text)
    text = strip_diacritics_latin(text)
    text = text.lower()
    text = _LATIN_ELONGATION_RE.sub(r"\1\1", text)
    # نخلي بس أرقام/حروف عربي/حروف لاتيني ومسافات
    text = re.sub(r"[^\w\u0600-\u06FF\s]", " ", text, flags=re.UNICODE)
    text = re.sub(r"\s+", " ", text).strip()
    return text


_TRAILING_DOSAGE_RE = re.compile(r"^([^\d]+?)[\s]*[\d].*$")

# لواحق/أوصاف شائعة بأسماء الأدوية - منشيلها لتوليد "alias جذري" تلقائي
# إضافي، بس منخليها كـ alias ثانوي مش كاسم عائلة أساسي (حتى ما نلخبط
# دوا "Augmentin Forte" مع "Augmentin" العادي بالعرض، بس منخليهم
# قابلين للـ match سوا).
_COMMON_SUFFIX_TOKENS = {
    "forte", "plus", "extra", "advance", "retard", "sr", "er", "ds", "bd",
    "gel", "syrup", "susp", "suspension", "drops", "cream", "ointment",
    "tablets", "tablet", "tabs", "tab", "caps", "capsule", "capsules",
    "amp", "ampoule", "inj", "injection", "cap",
}


def base_name(name: str) -> str:
    """
    يشيل الجرعة/الرقم من آخر اسم الدواء عشان المطابقة تصير عالعائلة
    مش عالجرعة بالتحديد. مثال: 'Augmentin 228' -> 'Augmentin'
    """
    m = _TRAILING_DOSAGE_RE.match(name.strip())
    if m and m.group(1).strip():
        return m.group(1).strip()
    return name.strip()


def root_alias(name: str) -> Optional[str]:
    """
    يولّد alias جذري تلقائي بإزالة اللواحق الوصفية الشائعة (Forte, SR, Plus...)
    من اسم العائلة. بيرجع None لو ما في شي يتشال.
    """
    fam = base_name(name)
    tokens = fam.split()
    if len(tokens) <= 1:
        return None
    kept = [t for t in tokens if normalize_text(t) not in _COMMON_SUFFIX_TOKENS]
    if not kept or len(kept) == len(tokens):
        return None
    root = " ".join(kept).strip()
    return root or None


def detect_script(text: str) -> str:
    """يحدد نوع النص الغالب: 'ar' عربي، 'en' لاتيني، 'mixed' مختلط، 'none' ولا شي."""
    arabic = len(re.findall(r"[\u0600-\u06FF]", text))
    latin = len(re.findall(r"[A-Za-z]", text))
    if arabic and latin:
        return "mixed"
    if arabic:
        return "ar"
    if latin:
        return "en"
    return "none"


# --------------------------------------------------------------------------- #
# 2) تبديل لوحة المفاتيح (Arabic 101 <-> QWERTY)
# --------------------------------------------------------------------------- #

_EN_TO_AR = {
    "`": "ذ", "q": "ض", "w": "ص", "e": "ث", "r": "ق", "t": "ف", "y": "غ",
    "u": "ع", "i": "ه", "o": "خ", "p": "ح", "[": "ج", "]": "د",
    "a": "ش", "s": "س", "d": "ي", "f": "ب", "g": "ل", "h": "ا", "j": "ت",
    "k": "ن", "l": "م", ";": "ك", "'": "ط",
    "z": "ئ", "x": "ء", "c": "ؤ", "v": "ر", "b": "لا", "n": "ة", "m": "و",
    ",": "و", ".": "ء", "/": "؟",
}
_AR_TO_EN = {v: k for k, v in _EN_TO_AR.items() if len(v) == 1}
# "ى" (ألف مقصورة) وياء عادية "ي" نفس المفتاح فعلياً بأغلب لوحات
# الجوال/الأوتوكوريكت بيلخبط بينهم - منخلي "ى" ترجع نفس مفتاح "ي"
_AR_TO_EN.setdefault("ى", _AR_TO_EN.get("ي", "d"))


def remap_keyboard(text: str, direction: str) -> str:
    """
    يحوّل نص متل انو انكتب بلوحة مفاتيح غلط.
    direction='ar_to_en': النص مكتوب عربي بالغلط (كان لازم يكون إنكليزي)
    direction='en_to_ar': النص مكتوب إنكليزي بالغلط (كان لازم يكون عربي)
    """
    text = text.lower()
    out = []
    i = 0
    if direction == "ar_to_en":
        while i < len(text):
            if text[i : i + 2] == "لا":
                out.append("b")
                i += 2
                continue
            ch = text[i]
            out.append(_AR_TO_EN.get(ch, ch))
            i += 1
    elif direction == "en_to_ar":
        for ch in text:
            out.append(_EN_TO_AR.get(ch, ch))
    else:
        raise ValueError("direction must be 'ar_to_en' or 'en_to_ar'")
    return "".join(out)


def remap_keyboard_best_effort(text: str, script: str) -> List[str]:
    """
    بيرجع لائحة نصوص مُعاد تخطيطها للجرب - عادةً احتمال وحيد حسب اتجاه
    النص، بس لو النص 'mixed' منجرب الاتجاهين الاثنين لأنو مش دايماً
    واضح شو كان قصد المستخدم.
    """
    candidates = []
    if script in ("ar", "mixed"):
        candidates.append(remap_keyboard(text, "ar_to_en"))
    if script in ("en", "mixed"):
        candidates.append(remap_keyboard(text, "en_to_ar"))
    return candidates


# --------------------------------------------------------------------------- #
# 2.b) تحويل صوتي عربي -> لاتيني (Phonetic transliteration) - موسّع
# --------------------------------------------------------------------------- #

_ARABIC_TO_LATIN_PHONETIC = {
    "ا": "a", "ب": "b", "ت": "t", "ث": "th", "ج": "j", "ح": "h", "خ": "kh",
    "د": "d", "ذ": "th", "ر": "r", "ز": "z", "س": "s", "ش": "sh", "ص": "s",
    "ض": "d", "ط": "t", "ظ": "z", "ع": "a", "غ": "gh", "ف": "f", "ق": "q",
    "ك": "k", "ل": "l", "م": "m", "ن": "n", "ه": "h", "و": "o", "ي": "i",
    "ء": "", "ئ": "i",
}


def transliterate_arabic_to_latin(text: str) -> str:
    """تحويل صوتي تقريبي من عربي لحروف لاتينية، لمطابقة أسماء الأدوية اللاتينية."""
    norm = normalize_text(text)
    out = []
    for ch in norm:
        if ch == " ":
            out.append(" ")
        else:
            out.append(_ARABIC_TO_LATIN_PHONETIC.get(ch, ch))
    return "".join(out)


# كل بديل بيغطي أصوات ما إلها مقابل مباشر بالعربي الفصيح (P, V, C-hard)
# ولهجات بتلفظ حروف تانية (ق ك بالعامية، ث س...).
_PHONETIC_SUBSTITUTIONS: List[Tuple[str, str]] = [
    ("b", "p"),
    ("k", "c"),
    ("q", "k"),
    ("th", "s"),
]


def transliterate_variants(text: str) -> List[str]:
    """بيرجع كم نسخة صوتية بديلة لتغطية لهجات/أصوات مش إلها مقابل عربي مباشر."""
    base = transliterate_arabic_to_latin(text)
    variants: Set[str] = {base}
    for old, new in _PHONETIC_SUBSTITUTIONS:
        variants |= {v.replace(old, new) for v in list(variants)}
    return list(variants)


# --------------------------------------------------------------------------- #
# 3) قاموس الأسماء المستعارة (Alias Dictionary) - يدوي + تلقائي
# --------------------------------------------------------------------------- #

# قاموس يدوي مدمج: أسماء دارجة/تجارية شائعة بالسوق العربي (خصوصاً بلاد
# الشام) ما إلها تطابق صوتي مباشر بالخوارزمية، فبنربطها يدوياً بالاسم
# المتوقع بقاعدة البيانات (family name). المفتاح لازم يكون نص مطبّع.
# القيمة لو مش موجودة فعلياً بالداتا المحمّلة، الـ alias هاد ببساطة
# بينتجاهل (ما بيسبب أي خطأ عند التحميل).
DEFAULT_MANUAL_ALIASES: Dict[str, str] = {
    "بندول": "Panadol",
    "بندول اكسترا": "Panadol Extra",
    "اسبرين": "Aspirin",
    "اسبيرين": "Aspirin",
    "اوجمنتين": "Augmentin",
    "أوجمنتين": "Augmentin",
    "بروفين": "Brufen",
    "ادول": "Adol",
    "كتافلام": "Cataflam",
    "فولتارين": "Voltaren",
    "زيرتك": "Zyrtec",
    "كلاريتين": "Claritine",
    "فلاجيل": "Flagyl",
    "امبيسلين": "Ampicillin",
    "بنادول": "Panadol",
}


# --------------------------------------------------------------------------- #
# 3.b) قاموس الاستخدام/الاستطباب (Ingredient -> Usage) - يدوي، على مستوى
#      "المادة الفعالة" مش على مستوى كل اسم دواء لحاله
# --------------------------------------------------------------------------- #
#
# هاد جواب مباشر على ملاحظتك: بدل ما نتّكل بس على Embeddings احتمالية
# لفهم إنو "خافض حرارة" = "paracetamol"، منحط معرفة طبية بسيطة ومؤكدة
# يدوياً *مرة وحدة لكل مادة فعالة شائعة* (مش لكل اسم دواء - فبتغطي آلاف
# الأدوية بقاعدتك تلقائياً من خلال حقل composition الموجود أصلاً).
#
# كل مادة فعالة (بالإنكليزي متل ما بتنكتب بـ composition) مرتبطة بكلمات
# استخدام/استطباب بالعربي. وقت البحث، منقارن كلمات سؤال المستخدم مع
# هالكلمات مباشرة (Deterministic Match) - بدون أي نموذج أو اعتمادية
# إضافية، بس rapidfuzz العادي.
#
# ⚠️ هاي قائمة تغطي أشيع الفئات/الأدوية بس - مش شاملة كل الأدوية ولا
# كل الاستخدامات الطبية. توسيعها (تركيبة -> استخدام جديد) سهل: بس ضيف
# سطر جديد بالقاموس.
_INGREDIENT_USAGE_AR: Dict[str, str] = {
    "paracetamol": "خافض حرارة مسكن ألم مسكن صداع",
    "acetaminophen": "خافض حرارة مسكن ألم مسكن صداع",
    "ibuprofen": "مسكن ألم خافض حرارة مضاد التهاب",
    "diclofenac": "مسكن ألم مضاد التهاب آلام مفاصل",
    "aspirin": "مسكن ألم خافض حرارة سيولة دم",
    "naproxen": "مسكن ألم مضاد التهاب",
    "tramadol": "مسكن ألم قوي",
    "amoxicillin": "مضاد حيوي التهاب بكتيري",
    "azithromycin": "مضاد حيوي التهاب صدري التهاب حلق",
    "cefotaxime": "مضاد حيوي التهاب حاد",
    "cefepime": "مضاد حيوي التهاب حاد",
    "ceftriaxone": "مضاد حيوي التهاب حاد",
    "metronidazole": "مضاد حيوي طفيليات التهاب معوي",
    "ciprofloxacin": "مضاد حيوي التهاب مسالك بولية",
    "clarithromycin": "مضاد حيوي التهاب صدري",
    "doxycycline": "مضاد حيوي حب الشباب",
    "cetirizine": "مضاد حساسية حكة زكام",
    "loratadine": "مضاد حساسية حكة زكام",
    "chlorpheniramine": "مضاد حساسية زكام",
    "fexofenadine": "مضاد حساسية حكة",
    "omeprazole": "حموضة معدة قرحة",
    "pantoprazole": "حموضة معدة قرحة",
    "ranitidine": "حموضة معدة قرحة",
    "domperidone": "غثيان استفراغ",
    "metoclopramide": "غثيان استفراغ",
    "loperamide": "اسهال",
    "oralRehydration": "اسهال جفاف",
    "metformin": "سكري",
    "gliclazide": "سكري",
    "insulin": "سكري",
    "amlodipine": "ضغط دم",
    "atenolol": "ضغط دم قلب",
    "losartan": "ضغط دم",
    "valsartan": "ضغط دم",
    "bisoprolol": "ضغط دم قلب",
    "atorvastatin": "كوليسترول دهون",
    "rosuvastatin": "كوليسترول دهون",
    "salbutamol": "ربو ضيق تنفس بخاخ صدرية",
    "montelukast": "ربو حساسية صدرية",
    "prednisolone": "التهاب كورتيزون حساسية",
    "dexamethasone": "التهاب كورتيزون حساسية",
    "hydrocortisone": "التهاب جلدي كورتيزون",
    "clotrimazole": "فطريات جلدية",
    "fluconazole": "فطريات",
    "folicAcid": "فيتامين حمل",
    "ascorbicAcid": "فيتامين سي مناعة",
    "vitaminD": "فيتامين د",
    "ferrous": "فقر دم حديد",
    "calcium": "كالسيوم عظام",
}


def _usage_keywords_for_composition(compositions: List[str]) -> str:
    """
    يفحص نصوص composition (المادة الفعالة + الجرعة كما هي بقاعدة
    البيانات) ويرجّع كل كلمات الاستخدام العربية المتطابقة من القاموس
    أعلاه (بدون تكرار)، أو نص فاضي لو ما في مادة فعالة معروفة عنا.
    """
    if not compositions:
        return ""
    blob = " ".join(compositions).lower()
    found_words: List[str] = []
    for ingredient, usage in _INGREDIENT_USAGE_AR.items():
        if ingredient.lower() in blob:
            for w in usage.split():
                if w not in found_words:
                    found_words.append(w)
    return " ".join(found_words)


def _load_external_aliases(path: Optional[Path]) -> Dict[str, str]:
    """يحمّل aliases.json خارجي (اختياري) لو موجود، غير هيك برجع dict فاضي."""
    if not path or not path.exists():
        return {}
    try:
        with open(path, "r", encoding="utf-8") as f:
            data = json.load(f)
        return {normalize_text(k): v for k, v in data.items()}
    except (json.JSONDecodeError, OSError):
        return {}


# --------------------------------------------------------------------------- #
# 4) نماذج البيانات
# --------------------------------------------------------------------------- #

@dataclass
class DrugRecord:
    name: str
    forms: List[str] = field(default_factory=list)
    manufacturers: List[str] = field(default_factory=list)
    composition: str = ""


@dataclass
class SearchMatch:
    name: str
    score: float
    variants: List[str] = field(default_factory=list)
    record: Optional[DrugRecord] = None
    matched_via: str = "direct"  # direct | alias | phonetic | keyboard | keyboard_phonetic | usage


@dataclass
class SearchResult:
    status: str  # exact | suggestions | keyboard_mismatch | phonetic_suggestion | no_match
    query: str
    matches: List[SearchMatch] = field(default_factory=list)
    keyboard_suggestion: Optional[str] = None
    keyboard_matches: List[SearchMatch] = field(default_factory=list)
    message: str = ""

    def to_dict(self) -> dict:
        # أبقينا نفس شكل الـ JSON القديم بالضبط (نفس المفاتيح) عشان ما
        # ننكسر أي عميل حالي للـ API. matched_via حقل إضافي داخل كل
        # match - أي عميل قديم بيتجاهله بسهولة (ما بيغيّر شكل الاستجابة
        # المعروف بـ schemas.py، لأنو الحقول الغريبة تنطرح تلقائياً).
        return {
            "status": self.status,
            "query": self.query,
            "matches": [
                {
                    "name": m.name,
                    "score": round(m.score, 1),
                    "variants": m.variants,
                    "matched_via": m.matched_via,
                }
                for m in self.matches
            ],
            "keyboard_suggestion": self.keyboard_suggestion,
            "keyboard_matches": [
                {
                    "name": m.name,
                    "score": round(m.score, 1),
                    "variants": m.variants,
                    "matched_via": m.matched_via,
                }
                for m in self.keyboard_matches
            ],
            "message": self.message,
        }


# --------------------------------------------------------------------------- #
# 5) محرك البحث
# --------------------------------------------------------------------------- #

class DrugSearchEngine:
    """
    محرك بحث fuzzy + alias + صوتي + لوحة مفاتيح + استخدام/استطباب، مع
    cache وفهرسة تسريع وإعادة ترتيب موحّدة. Deterministic بالكامل - بدون
    أي نموذج ذكاء اصطناعي أو اعتمادية غير rapidfuzz.

    منطق القرار عند search() (مبسّط):
        1. تطابق شبه تام (مباشر أو عبر alias) -> "exact"
        2. غير هيك، منجمع كل الإشارات الممكنة (فازي مباشر، صوتي مباشر،
           لوحة مفاتيح [+ صوتي على النص المصحح]، استخدام/استطباب)
           وبنقرر الحالة الأنسب.
    """

    EXACT_THRESHOLD = 95
    SUGGEST_THRESHOLD = 70
    KEYBOARD_MARGIN = 15
    KEYBOARD_FALLBACK_THRESHOLD = 85  # يمنع قبول تشابهات عشوائية بعد تبديل لوحة المفاتيح
    PHONETIC_THRESHOLD = 72
    ALIAS_SCORE = 100.0

    def __init__(
        self,
        drugs: Iterable[DrugRecord],
        manual_aliases: Optional[Dict[str, str]] = None,
        aliases_path: Optional[Path] = None,
        query_cache_size: int = 512,
    ):
        self.records: Dict[str, DrugRecord] = {d.name: d for d in drugs}

        self._family_to_variants: Dict[str, List[str]] = {}
        self._normalized_to_family: Dict[str, str] = {}
        self._choices: List[str] = []
        # فهرس token -> مجموعة أسماء عائلات مطبّعة تحتوي هالـ token
        # (يستخدم لتصفية المرشحين بسرعة قبل الفازي ماتش على قواعد بيانات كبيرة)
        self._token_index: Dict[str, Set[str]] = {}
        # alias المطبّع -> اسم العائلة (فقط للـ alias يلي إلها تطابق فعلي بالداتا)
        self._alias_index: Dict[str, str] = {}
        # كل التركيبات (composition) الفعلية لكل عائلة - نجمعها هون عشان
        # نبني عليها قاموس الاستخدام/الاستطباب تحت (بدل الاعتماد على
        # اسم الدواء لحاله).
        self._family_compositions: Dict[str, List[str]] = {}

        for original in self.records:
            fam = base_name(original)
            self._family_to_variants.setdefault(fam, []).append(original)
            norm = normalize_text(fam)
            if norm not in self._normalized_to_family:
                self._normalized_to_family[norm] = fam
                self._choices.append(norm)
                for tok in norm.split():
                    self._token_index.setdefault(tok, set()).add(norm)
            comp = (self.records[original].composition or "").strip()
            if comp:
                bucket = self._family_compositions.setdefault(fam, [])
                if comp not in bucket:
                    bucket.append(comp)

        # -- بناء نص/فهرس الاستخدام (usage) لكل عائلة من تركيبتها الفعلية --
        # (deterministic - ما بيحتاج أي embeddings ولا مكتبات اختيارية)
        self._family_usage: Dict[str, str] = {}
        self._usage_token_index: Dict[str, Set[str]] = {}
        for fam, comps in self._family_compositions.items():
            usage_text = _usage_keywords_for_composition(comps)
            if usage_text:
                self._family_usage[fam] = usage_text
                for tok in usage_text.split():
                    # نطبّع التوكن (نفس تطبيع الاستعلام تماماً - مثلاً
                    # "حساسية" -> "حساسيه") وإلا ما رح تتطابق مع سؤال
                    # المستخدم المطبّع أصلاً بـ normalize_text.
                    norm_tok = normalize_text(tok)
                    if norm_tok:
                        self._usage_token_index.setdefault(norm_tok, set()).add(fam)

        # -- alias تلقائي: جذر الاسم بعد إزالة اللواحق الوصفية الشائعة --
        auto_aliases: Dict[str, str] = {}
        for fam in list(self._family_to_variants.keys()):
            r = root_alias(fam)
            if r:
                auto_aliases[normalize_text(r)] = fam

        # -- ترتيب الأولوية: يدوي مدمج < ملف خارجي < تلقائي (التلقائي ما
        # بيلخبط أسماء موجودة أصلاً بالقاموس اليدوي) --
        merged_aliases: Dict[str, str] = {}
        merged_aliases.update({normalize_text(k): v for k, v in (manual_aliases or DEFAULT_MANUAL_ALIASES).items()})
        merged_aliases.update(_load_external_aliases(aliases_path))
        for k, v in auto_aliases.items():
            merged_aliases.setdefault(k, v)

        # منفعّل بس الـ aliases يلي القيمة تبعها موجودة فعلاً بقاعدة البيانات
        for alias_norm, target in merged_aliases.items():
            target_fam = self._resolve_family(target)
            if target_fam:
                self._alias_index[alias_norm] = target_fam

        # -- cache نتائج البحث (يدوي بسيط - LRU خفيف) --
        self._query_cache_size = max(0, query_cache_size)
        self._query_cache: Dict[Tuple[str, int], SearchResult] = {}
        self._query_cache_order: List[Tuple[str, int]] = []

    # -- مساعدات داخلية -------------------------------------------------------
    def _resolve_family(self, name_like: str) -> Optional[str]:
        """يحاول يلاقي اسم عائلة فعلي بقاعدة البيانات مطابق لاسم معطى (alias target)."""
        norm = normalize_text(base_name(name_like))
        return self._normalized_to_family.get(norm)

    def _candidate_pool(self, normalized_query: str) -> List[str]:
        """
        فهرسة سريعة: يجيب أسماء العائلات يلي بتشارك على الأقل token
        وحدة مع النص، وهيك منقلل عدد المرشحين قبل ما نشغّل الفازي ماتش
        (مفيد بقواعد بيانات كبيرة زي هاي). لو المجموعة صغيرة كتير
        (احتمال خطأ إملائي بالحرف الأول)، منرجع للقائمة الكاملة تحسباً.
        """
        tokens = normalized_query.split()
        pool: Set[str] = set()
        for tok in tokens:
            pool |= self._token_index.get(tok, set())
            if len(tok) >= 3:
                for known_tok, fams in self._token_index.items():
                    if known_tok.startswith(tok[:3]):
                        pool |= fams
        if len(pool) < 20:
            return self._choices
        return list(pool)

    def _raw_match(self, normalized_query: str, limit: int = 5) -> List[SearchMatch]:
        if not normalized_query:
            return []
        pool = self._candidate_pool(normalized_query)
        results = process.extract(
            normalized_query,
            pool,
            scorer=fuzz.WRatio,
            limit=limit,
        )
        matches: List[SearchMatch] = []
        for norm_match, score, _ in results:
            fam = self._normalized_to_family.get(norm_match, norm_match)
            variants = self._family_to_variants.get(fam, [fam])
            matches.append(
                SearchMatch(
                    name=fam,
                    score=score,
                    variants=variants,
                    record=self.records.get(variants[0]) if variants else None,
                    matched_via="direct",
                )
            )
        return matches

    def _alias_match(self, normalized_query: str) -> List[SearchMatch]:
        """تطابق مباشر عبر قاموس الـ aliases (تطابق تام على النص المطبّع فقط)."""
        fam = self._alias_index.get(normalized_query)
        if not fam:
            return []
        variants = self._family_to_variants.get(fam, [fam])
        return [
            SearchMatch(
                name=fam,
                score=self.ALIAS_SCORE,
                variants=variants,
                record=self.records.get(variants[0]) if variants else None,
                matched_via="alias",
            )
        ]

    def _phonetic_match(self, raw_text: str, limit: int) -> Tuple[List[SearchMatch], float]:
        """أفضل تطابق عبر تجربة كل البدائل الصوتية لنص عربي معطى."""
        best_matches: List[SearchMatch] = []
        best_score = 0.0
        for variant in transliterate_variants(raw_text):
            vm = self._raw_match(variant, limit=limit)
            vscore = vm[0].score if vm else 0
            if vscore > best_score:
                best_score = vscore
                best_matches = [
                    SearchMatch(m.name, m.score, m.variants, m.record, "phonetic") for m in vm
                ]
        return best_matches, best_score

    def _usage_match(self, norm_query: str, limit: int) -> List[SearchMatch]:
        """
        بحث مباشر (Deterministic) بالاستخدام/الاستطباب:
        لو كلمات سؤال المستخدم ("خافض حرارة") متطابقة مع كلمات استخدام
        معروفة لمادة فعالة موجودة بتركيبة دواء ما، منرجع هالدواء.
        بدون أي نموذج ذكاء اصطناعي أو اعتمادية خارجية - بس rapidfuzz.
        """
        tokens = norm_query.split()
        if not tokens:
            return []
        hits: Dict[str, int] = {}
        for tok in tokens:
            for fam in self._usage_token_index.get(tok, ()):
                hits[fam] = hits.get(fam, 0) + 1
        if not hits:
            return []
        # النتيجة تتناسب مع عدد كلمات السؤال المتطابقة (تغطية أكبر = ثقة أعلى)
        max_possible = len(tokens)
        matches: List[SearchMatch] = []
        for fam, count in hits.items():
            variants = self._family_to_variants.get(fam, [fam])
            score = 75.0 + 20.0 * (count / max_possible)  # 75-95 حسب قوة التطابق
            matches.append(
                SearchMatch(
                    name=fam,
                    score=min(score, 95.0),
                    variants=variants,
                    record=self.records.get(variants[0]) if variants else None,
                    matched_via="usage",
                )
            )
        matches.sort(key=lambda m: m.score, reverse=True)
        return matches[:limit]

    @staticmethod
    def _rerank(pools: List[List[SearchMatch]], limit: int) -> List[SearchMatch]:
        """
        يوحّد عدة قوائم نتائج (من استراتيجيات مختلفة) بقائمة وحدة: نفس
        اسم العائلة بياخد أعلى score وصلو. النتيجة مرتبة تنازلياً
        ومحدودة بـ limit.
        """
        best_by_family: Dict[str, SearchMatch] = {}
        for pool in pools:
            for m in pool:
                current = best_by_family.get(m.name)
                if current is None or m.score > current.score:
                    best_by_family[m.name] = m
        ranked = sorted(best_by_family.values(), key=lambda m: m.score, reverse=True)
        return ranked[:limit]

    # -- بناء من مصادر مختلفة ------------------------------------------------
    @classmethod
    def from_json(
        cls,
        path: str,
        aliases_path: Optional[str] = None,
    ) -> "DrugSearchEngine":
        with open(path, "r", encoding="utf-8") as f:
            data = json.load(f)
        records = [
            DrugRecord(
                name=d["name"],
                forms=d.get("forms", []),
                manufacturers=d.get("manufacturers", []),
                composition=d.get("composition", ""),
            )
            for d in data
        ]
        # لو ما انعطى مسار aliases صريح، منجرب نلاقي aliases.json جنب
        # drugs.json تلقائياً (اختياري تماماً - ما بيوقف الإقلاع لو مش موجود)
        resolved_aliases_path = Path(aliases_path) if aliases_path else Path(path).parent / "aliases.json"
        return cls(records, aliases_path=resolved_aliases_path)

    @classmethod
    def from_names(cls, names: Iterable[str]) -> "DrugSearchEngine":
        return cls([DrugRecord(name=n) for n in names])

    # -- Cache -----------------------------------------------------------------
    def _cache_get(self, key: Tuple[str, int]) -> Optional[SearchResult]:
        return self._query_cache.get(key)

    def _cache_put(self, key: Tuple[str, int], value: SearchResult) -> None:
        if self._query_cache_size <= 0:
            return
        if key in self._query_cache:
            self._query_cache_order.remove(key)
        self._query_cache[key] = value
        self._query_cache_order.append(key)
        while len(self._query_cache_order) > self._query_cache_size:
            oldest = self._query_cache_order.pop(0)
            self._query_cache.pop(oldest, None)

    def clear_cache(self) -> None:
        """يفضّي كاش نتائج البحث (مفيد بعد ما تحدّث aliases.json مثلاً)."""
        self._query_cache.clear()
        self._query_cache_order.clear()

    # -- البحث الأساسي --------------------------------------------------------
    def search(self, query: str, limit: int = 5) -> SearchResult:
        raw_query = query
        norm_query = normalize_text(query)

        cache_key = (norm_query, limit)
        cached = self._cache_get(cache_key)
        if cached is not None:
            return cached

        result = self._search_uncached(raw_query, norm_query, limit)
        self._cache_put(cache_key, result)
        return result

    def _search_uncached(self, raw_query: str, norm_query: str, limit: int) -> SearchResult:
        # -- 1) alias مباشر: أعلى ثقة ممكنة --
        alias_matches = self._alias_match(norm_query)

        # -- 2) تطابق مباشر (فازي عادي) --
        direct_matches = self._raw_match(norm_query, limit=limit)
        direct_best = direct_matches[0].score if direct_matches else 0

        combined_direct = self._rerank([alias_matches, direct_matches], limit)
        combined_direct_best = combined_direct[0].score if combined_direct else 0

        if combined_direct_best >= self.EXACT_THRESHOLD:
            return SearchResult(
                status="exact",
                query=raw_query,
                matches=combined_direct,
                message="تطابق مباشر.",
            )

        script = detect_script(norm_query)

        # -- 3) لوحة مفاتيح: نجرب إعادة التخطيط، وإذا النتيجة المُعاد
        # تخطيطها طلعت عربي (يعني المستخدم قصد يكتب عربي بلوحة إنكليزي)
        # منكمل نحوّلها صوتياً للاتيني كمان - هاي كانت الثغرة يلي خلت
        # حالات متل "hsfdvdk" (قصدو "اسبيرين") ما تنحل بالنسخة القديمة.
        keyboard_pool: List[SearchMatch] = []
        keyboard_best = 0.0
        keyboard_suggestion: Optional[str] = None

        for remapped in remap_keyboard_best_effort(raw_query, script):
            norm_remapped = normalize_text(remapped)
            remapped_script = detect_script(norm_remapped)

            direct_kb = self._raw_match(norm_remapped, limit=limit)
            direct_kb = [
                SearchMatch(m.name, m.score, m.variants, m.record, "keyboard") for m in direct_kb
            ]
            direct_kb_best = direct_kb[0].score if direct_kb else 0
            best_local_matches, best_local_score, best_local_suggestion = direct_kb, direct_kb_best, remapped

            if remapped_script in ("ar", "mixed"):
                phon_matches, phon_score = self._phonetic_match(remapped, limit)
                phon_matches = [
                    SearchMatch(m.name, m.score, m.variants, m.record, "keyboard_phonetic")
                    for m in phon_matches
                ]
                if phon_score > best_local_score:
                    # منقترح عالمستخدم النص العربي المصحح (أوضح إلو
                    # للقراءة) مش الشكل اللاتيني الداخلي
                    best_local_matches, best_local_score = phon_matches, phon_score
                    best_local_suggestion = remapped

            if best_local_score > keyboard_best:
                keyboard_best = best_local_score
                keyboard_pool = best_local_matches
                keyboard_suggestion = best_local_suggestion

        # قرار: نثق بنتيجة تصحيح لوحة المفاتيح بحالتين:
        #   أ) فرق واضح (margin) عن المباشر + score قوي (متل قبل)
        #   ب) أو: المباشر أصلاً "ضجيج" مالوش معنى (تحت SUGGEST_THRESHOLD -
        #      متوقع لما تقارن نص عربي بأسماء لاتينية بالكامل أو العكس)
        #      وبنفس الوقت تصحيح لوحة المفاتيح طلّع اسم دوا معقول
        #      (>= SUGGEST_THRESHOLD). هاي بالضبط حالة "شسحهقهى" يلي
        #      قصدها المستخدم "aspirin" بس الكيبورد كان عربي - المباشر
        #      ما إلو أي معنى (نقارن عربي بلاتيني) فمنعطي الأولوية
        #      لنتيجة الكيبورد المصحّح حتى لو مش بفرق كبير.
        keyboard_confident = keyboard_pool and (
            ((keyboard_best - direct_best) >= self.KEYBOARD_MARGIN and keyboard_best >= 70)
            or (keyboard_best >= self.KEYBOARD_FALLBACK_THRESHOLD and direct_best < self.SUGGEST_THRESHOLD)
        )

        if keyboard_confident:
            return SearchResult(
                status="keyboard_mismatch",
                query=raw_query,
                matches=[],
                keyboard_suggestion=keyboard_suggestion,
                keyboard_matches=self._rerank([keyboard_pool], limit),
                message=(
                    "يبدو انو لوحة المفاتيح كانت على لغة غير مقصودة. "
                    f"هل قصدك تكتب: {keyboard_suggestion} ؟"
                ),
            )

        # -- 4) تحويل صوتي مباشر (المستخدم كتب عربي قصداً لاسم دوا لاتيني) --
        if script in ("ar", "mixed"):
            phon_matches, phon_score = self._phonetic_match(raw_query, limit)
            if phon_matches and phon_score >= self.PHONETIC_THRESHOLD and phon_score > direct_best:
                return SearchResult(
                    status="phonetic_suggestion",
                    query=raw_query,
                    matches=self._rerank([alias_matches, phon_matches], limit),
                    keyboard_suggestion=None,
                    message="لقينا أدوية قريبة من نطق الاسم اللي كتبته:",
                )

        # -- 5) تطابق تقريبي عادي --
        if combined_direct_best >= self.SUGGEST_THRESHOLD:
            return SearchResult(
                status="suggestions",
                query=raw_query,
                matches=combined_direct,
                message="ما لقينا تطابق تام، هل تقصد أحد هالأسماء؟",
            )

        # -- 6) بحث بالاستخدام/الاستطباب (deterministic - بدون أي نموذج) --
        usage_matches = self._usage_match(norm_query, limit)
        if usage_matches:
            return SearchResult(
                status="suggestions",
                query=raw_query,
                matches=usage_matches,
                message="ما لقينا اسم دواء مطابق، بس هيدول أدوية معروفة لهاد الاستخدام/الاستطباب:",
            )

        # -- 7) ولا شي مقنع --
        return SearchResult(
            status="no_match",
            query=raw_query,
            matches=[],
            message="ما لقينا نتيجة قريبة كفاية. جرب تدقق بالاسم أو دور بلوحة مفاتيح تانية.",
        )


# --------------------------------------------------------------------------- #
# 6) تشغيل تجريبي من سطر الأوامر
# --------------------------------------------------------------------------- #
if __name__ == "__main__":
    import sys

    engine = DrugSearchEngine.from_json("drugs.json")

    tests = sys.argv[1:] or [
        "بنادول",
        "Augmentin",
        "hsfdvdk",          # لوحة مفاتيح غلط لكلمة "اسبيرين" (Aspirin)
        "panadol extar",
    ]

    for q in tests:
        t0 = time.time()
        res = engine.search(q)
        dt = (time.time() - t0) * 1000
        print("=" * 60)
        print(f"query: {q}   ({dt:.1f} ms)")
        print(json.dumps(res.to_dict(), ensure_ascii=False, indent=2))
