# -*- coding: utf-8 -*-
"""
engine.py
=========
مسؤول عن تحميل محرك البحث (DrugSearchEngine) مرة وحدة بس عند إقلاع
السيرفر، وإرجاعه لأي مكان محتاجه (بدل ما نعيد قراءة drugs.json من
القرص بكل طلب - هيك أسرع بكثير).
"""

from functools import lru_cache

from app.config import DRUGS_JSON_PATH
from app.services.nlp_drug_search import DrugSearchEngine


@lru_cache(maxsize=1)
def get_engine() -> DrugSearchEngine:
    """يرجع نسخة وحيدة (singleton) من محرك البحث، محمّلة من drugs.json."""
    return DrugSearchEngine.from_json(str(DRUGS_JSON_PATH))

def drugs_count() -> int:
    """عدد أسماء الأدوية المحمّلة حالياً (تستخدم بـ /health)."""
    return len(get_engine().records)
