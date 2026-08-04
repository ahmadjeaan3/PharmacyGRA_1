# -*- coding: utf-8 -*-
"""
schemas.py
==========
نماذج Pydantic لطلبات واستجابات الـ API. هاد الملف بيحدد "شكل" البيانات
اللي بتنرجع بالـ JSON، وبيظهر تلقائياً بصفحة /docs (Swagger).
"""

from typing import List, Optional

from pydantic import BaseModel, Field


class SearchMatchOut(BaseModel):
    name: str = Field(..., description="اسم عائلة الدواء (بدون جرعة محددة)")
    score: float = Field(..., description="نسبة التطابق من 0 إلى 100")
    variants: List[str] = Field(
        default_factory=list,
        description="كل الأسماء/الجرعات الفعلية الموجودة بقاعدة البيانات لهاد الدواء",
    )


class SearchResponse(BaseModel):
    status: str = Field(
        ...,
        description=(
            "exact | suggestions | keyboard_mismatch | phonetic_suggestion | no_match"
        ),
    )
    query: str = Field(..., description="النص الأصلي اللي بحث عنه المستخدم")
    matches: List[SearchMatchOut] = Field(default_factory=list)
    keyboard_suggestion: Optional[str] = Field(
        default=None, description="النص المقترح بعد تصحيح لوحة المفاتيح، إن وجد"
    )
    keyboard_matches: List[SearchMatchOut] = Field(default_factory=list)
    message: str = Field(..., description="جملة جاهزة بالعربي لعرضها للمستخدم مباشرة")


class SearchRequest(BaseModel):
    query: str = Field(..., min_length=1, description="اسم الدواء اللي كتبه المستخدم")
    limit: int = Field(
        default=5, ge=1, le=20, description="أقصى عدد نتائج مقترحة يرجعها البحث"
    )


class HealthResponse(BaseModel):
    status: str
    drugs_loaded: int
