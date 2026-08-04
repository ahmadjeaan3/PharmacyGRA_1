# -*- coding: utf-8 -*-
"""
main.py
=======
نقطة تشغيل تطبيق FastAPI. شغّله بـ:

    uvicorn app.main:app --reload

بعدها افتح:
    http://127.0.0.1:8000/docs   -> واجهة Swagger التفاعلية (بتقدر تجرب البحث مباشرة منها)
    http://127.0.0.1:8000/health -> فحص صحة الخدمة
"""

from contextlib import asynccontextmanager

from fastapi import FastAPI

from app.config import APP_DESCRIPTION, APP_TITLE, APP_VERSION
from app.routers import health, search
from app.services.engine import get_engine

@asynccontextmanager
async def lifespan(_: FastAPI):
    """
    منحمّل محرك البحث مرة وحدة لما السيرفر يقلع (مش بكل طلب)، هيك أول
    طلب بيوصل ما بينتظر تحميل drugs.json من الصفر.
    """
    get_engine()
    yield


app = FastAPI(
    title=APP_TITLE,
    version=APP_VERSION,
    description=APP_DESCRIPTION,
    lifespan=lifespan,
)


app.include_router(health.router)
app.include_router(search.router)
