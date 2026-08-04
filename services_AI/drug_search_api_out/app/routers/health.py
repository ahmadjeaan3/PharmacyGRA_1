# -*- coding: utf-8 -*-
"""
routers/health.py
==================
endpoint بسيط للتأكد إن السيرفر شغال وقاعدة بيانات الأدوية اتحمّلت صح
(مفيد لمراقبة الخدمة بالإنتاج - health checks).
"""

from fastapi import APIRouter

from app.schemas import HealthResponse
from app.services.engine import drugs_count

router = APIRouter(tags=["health"])


@router.get("/health", response_model=HealthResponse, summary="فحص صحة الخدمة")
def health():
    return HealthResponse(status="ok", drugs_loaded=drugs_count())
