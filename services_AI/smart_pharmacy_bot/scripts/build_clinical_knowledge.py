"""Build a small, licensed clinical knowledge index for the pharmacy bot.

The pipeline is deliberately ingredient-driven: it reads the active ingredients
already present in the Syrian catalogue, fetches only matching official records,
and writes normalized JSONL consumed by app.py. Raw responses are cached so a
failed or repeated run does not hammer public services.
"""

from __future__ import annotations

import argparse
import concurrent.futures
import csv
import hashlib
import json
import re
import urllib.error
import urllib.parse
import urllib.request
import xml.etree.ElementTree as ET
from datetime import datetime, timezone
from pathlib import Path
from typing import Any, Iterable

USER_AGENT = "DawaaiAcademicProject/1.0 (contact: project-maintainer)"
OPENFDA_URL = "https://api.fda.gov/drug/label.json"
RXNORM_URL = "https://rxnav.nlm.nih.gov/REST/approximateTerm.json"

FDA_SECTIONS = {
    "indications_and_usage": "الاستطبابات والاستخدام",
    "dosage_and_administration": "الجرعة وطريقة الاستعمال",
    "contraindications": "موانع الاستعمال",
    "warnings_and_cautions": "التحذيرات والاحتياطات",
    "adverse_reactions": "الآثار الجانبية",
    "drug_interactions": "التداخلات الدوائية",
    "pregnancy": "الحمل",
    "overdosage": "الجرعة الزائدة",
    "storage_and_handling": "التخزين والتعامل",
}


def fetch_json(url: str, cache_file: Path, timeout: int = 45) -> dict[str, Any]:
    if cache_file.exists():
        return json.loads(cache_file.read_text(encoding="utf-8"))
    request = urllib.request.Request(url, headers={"User-Agent": USER_AGENT})
    with urllib.request.urlopen(request, timeout=timeout) as response:
        payload = json.loads(response.read().decode("utf-8"))
    cache_file.parent.mkdir(parents=True, exist_ok=True)
    cache_file.write_text(json.dumps(payload, ensure_ascii=False), encoding="utf-8")
    return payload


def slug(value: str) -> str:
    return hashlib.sha256(value.encode("utf-8")).hexdigest()[:20]


def clean(value: Any, limit: int = 7000) -> str:
    if isinstance(value, list):
        value = "\n".join(str(item) for item in value if item)
    return " ".join(str(value or "").split())[:limit]


def normalized_name(value: Any) -> str:
    return " ".join(re.sub(r"[^a-z0-9]+", " ", str(value or "").casefold()).split())


FORM_WORDS = {
    "amp", "ampoule", "tab", "tablet", "c tab", "coated tab", "caps", "capsule",
    "syrup", "susp", "solution", "cream", "ointment", "oint", "gel", "supp",
    "vial", "spray", "drops", "drop", "sachet", "inhaler",
}

INGREDIENT_ALIASES = {
    "vit d2": "ergocalciferol",
    "vit d3": "cholecalciferol",
    "vit b1": "thiamine",
    "vit b6": "pyridoxine",
    "vit b12": "cyanocobalamin",
}


def extract_ingredient_names(raw: str) -> list[str]:
    value = re.sub(r"\([^)]*\)", " ", raw)
    value = value.split("/", 1)[0]
    value = re.sub(r"(?<=[a-z])(?=[A-Z])", " ", value)
    parts = re.split(r"\s*[+;]\s*", value)
    names: list[str] = []
    for part in parts:
        part = re.sub(
            r"\b\d+(?:[.,]\d+)?\s*(?:mg|mcg|µg|g|ml|iu|i\.u\.?|%)(?:\s*/\s*\w+)?\b",
            " ",
            part,
            flags=re.IGNORECASE,
        )
        part = re.sub(r"[^A-Za-z\- ]", " ", part)
        part = " ".join(part.split()).strip(" -").lower()
        if part in FORM_WORDS or len(part) < 3:
            continue
        part = INGREDIENT_ALIASES.get(part, part)
        names.append(part)
    return names


def catalogue_ingredients(path: Path, maximum: int | None) -> list[str]:
    values: dict[str, str] = {}
    with path.open("r", encoding="utf-8-sig", newline="") as stream:
        for row in csv.DictReader(stream):
            raw = clean(row.get("activeIngredient"), 500)
            for ingredient in extract_ingredient_names(raw):
                if ingredient and ingredient.lower() not in {"غير متوفر", "n/a", "na"}:
                    values.setdefault(ingredient.casefold(), ingredient)
    result = sorted(values.values(), key=str.casefold)
    return result[:maximum] if maximum else result


def base_record(ingredient: str, source: str, url: str) -> dict[str, str]:
    return {
        "documentType": "clinical",
        "medicineName": "غير متوفر",
        "arabicName": "غير متوفر",
        "activeIngredient": ingredient,
        "form": "غير متوفر",
        "strength": "غير متوفر",
        "manufacturer": "غير متوفر",
        "package": "غير متوفر",
        "source": source,
        "sourceUrl": url,
        "updatedAt": datetime.now(timezone.utc).date().isoformat(),
    }


def openfda_records(ingredient: str, cache: Path, api_key: str | None) -> Iterable[dict[str, str]]:
    query = f'openfda.substance_name.exact:"{ingredient.upper()}"'
    params = {"search": query, "limit": "3", "sort": "effective_time:desc"}
    if api_key:
        params["api_key"] = api_key
    url = OPENFDA_URL + "?" + urllib.parse.urlencode(params)
    try:
        payload = fetch_json(url, cache / "openfda" / f"{slug('v3|' + url)}.json")
    except urllib.error.HTTPError as error:
        if error.code == 404:
            return
        raise
    for label in payload.get("results", []):
        openfda = label.get("openfda") or {}
        substances = {normalized_name(item) for item in (openfda.get("substance_name") or [])}
        if normalized_name(ingredient) not in substances:
            continue
        title = clean((openfda.get("brand_name") or openfda.get("generic_name") or [ingredient])[0], 500)
        for field, section_label in FDA_SECTIONS.items():
            content = clean(label.get(field))
            if not content:
                continue
            record = base_record(ingredient, "openFDA Drug Labels", url)
            record.update({"title": title, "section": section_label, "content": content})
            yield record


def rxnorm_record(ingredient: str, cache: Path) -> dict[str, str] | None:
    params = {"term": ingredient, "maxEntries": "25", "option": "1"}
    url = RXNORM_URL + "?" + urllib.parse.urlencode(params)
    payload = fetch_json(url, cache / "rxnorm" / f"{slug('v2|' + url)}.json")
    candidates = payload.get("approximateGroup", {}).get("candidate") or []
    expected = normalized_name(ingredient)
    candidate = next(
        (item for item in candidates if normalized_name(item.get("name")) == expected),
        None,
    )
    if candidate is None:
        return None
    record = base_record(ingredient, "RxNorm API", url)
    record.update(
        {
            "title": f"مطابقة RxNorm للمادة {ingredient}",
            "section": "توحيد الاسم والمعرف",
            "content": (
                f"RxCUI: {candidate.get('rxcui', 'غير متوفر')}; "
                f"درجة المطابقة: {candidate.get('score', 'غير متوفر')}; "
                f"الترتيب: {candidate.get('rank', 'غير متوفر')}"
            ),
        }
    )
    return record


def medlineplus_records(xml_path: Path) -> Iterable[dict[str, str]]:
    root = ET.parse(xml_path).getroot()
    for topic in root.findall(".//health-topic"):
        title = clean(topic.get("title") or topic.findtext("title"), 500)
        url = clean(topic.get("url"), 1000)
        summary = clean(topic.findtext("full-summary"))
        if not title or not summary:
            continue
        record = base_record("غير متوفر", "MedlinePlus", url)
        record.update({"title": title, "section": "معلومات صحية للمريض", "content": summary})
        yield record


def deduplicate(records: Iterable[dict[str, str]]) -> list[dict[str, str]]:
    unique: dict[str, dict[str, str]] = {}
    for record in records:
        key = hashlib.sha256(
            f"{record['source']}|{record['title']}|{record['section']}|{record['content']}".encode("utf-8")
        ).hexdigest()
        unique.setdefault(key, record)
    return list(unique.values())


def write_records(path: Path, records: Iterable[dict[str, str]]) -> int:
    normalized = deduplicate(records)
    path.parent.mkdir(parents=True, exist_ok=True)
    temporary = path.with_suffix(path.suffix + ".tmp")
    with temporary.open("w", encoding="utf-8", newline="\n") as stream:
        for record in normalized:
            stream.write(json.dumps(record, ensure_ascii=False) + "\n")
    temporary.replace(path)
    return len(normalized)


def ingredient_records(
    ingredient: str,
    cache: Path,
    api_key: str | None,
    use_openfda: bool,
    use_rxnorm: bool,
) -> list[dict[str, str]]:
    records: list[dict[str, str]] = []
    if use_openfda:
        records.extend(openfda_records(ingredient, cache, api_key))
    if use_rxnorm:
        match = rxnorm_record(ingredient, cache)
        if match:
            records.append(match)
    return records


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--catalog", type=Path, default=Path("Data/local_clean.csv"))
    parser.add_argument("--output", type=Path, default=Path("Data/clinical_knowledge.jsonl"))
    parser.add_argument("--cache", type=Path, default=Path("Data/source_cache"))
    parser.add_argument("--max-ingredients", type=int)
    parser.add_argument("--openfda-api-key")
    parser.add_argument("--medlineplus-xml", type=Path)
    parser.add_argument("--skip-openfda", action="store_true")
    parser.add_argument("--skip-rxnorm", action="store_true")
    parser.add_argument("--workers", type=int, default=4)
    args = parser.parse_args()

    ingredients = catalogue_ingredients(args.catalog, args.max_ingredients)
    records: list[dict[str, str]] = []
    workers = max(1, min(args.workers, 6))
    with concurrent.futures.ThreadPoolExecutor(max_workers=workers) as executor:
        jobs = {
            executor.submit(
                ingredient_records,
                ingredient,
                args.cache,
                args.openfda_api_key,
                not args.skip_openfda,
                not args.skip_rxnorm,
            ): ingredient
            for ingredient in ingredients
        }
        for index, future in enumerate(concurrent.futures.as_completed(jobs), start=1):
            ingredient = jobs[future]
            try:
                records.extend(future.result())
            except (OSError, ValueError, json.JSONDecodeError) as error:
                print(f"[{index}/{len(ingredients)}] {ingredient}: skipped ({error})", flush=True)
            else:
                print(f"[{index}/{len(ingredients)}] {ingredient}", flush=True)
            if index % 25 == 0:
                write_records(args.output, records)
    if args.medlineplus_xml:
        records.extend(medlineplus_records(args.medlineplus_xml))

    count = write_records(args.output, records)
    print(f"Wrote {count} records to {args.output}")


if __name__ == "__main__":
    main()
