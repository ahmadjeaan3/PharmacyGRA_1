# -*- coding: utf-8 -*-
"""
routers/search.py
==================
كل الـ endpoints المتعلقة بالبحث عن اسم دواء.
"""

from fastapi import APIRouter, Depends, Query

from app.config import DEFAULT_SEARCH_LIMIT
from app.schemas import SearchRequest, SearchResponse
from app.security import require_service_api_key
from app.services.engine import get_engine

router = APIRouter(
    prefix="/api/search",
    tags=["search"],
    dependencies=[Depends(require_service_api_key)],
)


@router.get("", response_model=SearchResponse, summary="بحث عن اسم دواء (GET)")
def search_get(
    q: str = Query(..., min_length=1, description="اسم الدواء اللي كتبه المستخدم"),
    limit: int = Query(DEFAULT_SEARCH_LIMIT, ge=1, le=20),
):
    """
    مثال:
        GET /api/search?q=اوجمنتين
        GET /api/search?q=panadol%20extar&limit=3
    """
    engine = get_engine()
    result = engine.search(q, limit=limit)
    return result.to_dict()


@router.post("", response_model=SearchResponse, summary="بحث عن اسم دواء (POST)")
def search_post(payload: SearchRequest):
    """
    نفس البحث، بس بجسم JSON بدل query params - مناسب لو الفرونت
    بده يرسل بيانات إضافية مستقبلاً (متل موقع المستخدم) بنفس الطلب.

    Body:
        { "query": "اوجمنتين", "limit": 5 }
    """
    engine = get_engine()
    result = engine.search(payload.query, limit=payload.limit)
    return result.to_dict()
