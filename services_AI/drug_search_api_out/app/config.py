# -*- coding: utf-8 -*-
"""
config.py
=========
إعدادات المشروع المركزية. أي رقم أو مسار ممكن يتغيّر لاحقاً (thresholds،
مسار قاعدة البيانات، عدد النتائج الافتراضي...) منحطه هون بدل ما يكون
متوزع بمنتصف الكود.
"""

from pathlib import Path

from pydantic import SecretStr
from pydantic_settings import BaseSettings, SettingsConfigDict

# جذر المشروع (drug_search_api/)
BASE_DIR = Path(__file__).resolve().parent.parent


class ServiceSettings(BaseSettings):
    model_config = SettingsConfigDict(
        env_file=BASE_DIR / ".env",
        env_file_encoding="utf-8",
        extra="ignore",
        case_sensitive=False,
    )

    environment: str = "development"
    service_api_key: SecretStr | None = None


settings = ServiceSettings()

# مسار قاعدة بيانات الأدوية
DRUGS_JSON_PATH = BASE_DIR / "app" / "data" / "drugs.json"

# عدد النتائج الافتراضي لكل بحث
DEFAULT_SEARCH_LIMIT = 5

# اسم التطبيق وإصداره (يظهر بصفحة /docs)
APP_TITLE = "Drug Search API"
APP_VERSION = "1.0.0"
APP_DESCRIPTION = (
    "واجهة برمجية (API) لمحرك بحث الأدوية الذكي: يتحمل الأخطاء الإملائية، "
    "أخطاء لوحة المفاتيح (عربي/إنكليزي)، وكتابة اسم الدواء بالعربي بدل اللاتيني."
)

# قائمة الأصول المسموح لها تنادي الـ API من المتصفح (CORS)
# بالتطوير خليها "*" ، وبالإنتاج حطها دومين الفرونت الفعلي فقط.
CORS_ALLOW_ORIGINS: list[str] = []
