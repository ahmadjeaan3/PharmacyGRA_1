# خدمات الذكاء في PharmacyGRA

يحتوي هذا المجلد على ثلاث خدمات داخلية مستقلة عن واجهات المستخدم:

- `license_ai_service`: قراءة صورة ترخيص الصيدلية عبر OCR ومقارنة اسم صاحب الترخيص بالاسم المسجل.
- `drug_search_api_out`: فهم بحث الدواء مع الأخطاء الإملائية، اختلاف لوحة المفاتيح، والكتابة العربية/الإنكليزية.
- `smart_pharmacy_bot`: مساعد صيدلي عربي يعتمد على Hybrid RAG، ويقدم المحادثة الموثقة وقراءة الوصفات والبدائل المتكافئة ومؤشر خطر نفاد المخزون.

يتصل تطبيق `ASP.NET Core` بالخدمات فقط من الخادم إلى الخادم. لا يتصل تطبيق Flutter أو React بها مباشرة، ولا تصل أي خدمة Python إلى قاعدة البيانات.

## مصدر الأسماء العربية

تُستورد الأسماء التجارية العربية أولاً إلى جدول الأدوية في قاعدة بيانات
`ASP.NET Core` من ملف الكتالوج السوري المعتمد. وتُشتق من المصدر نفسه نسختان
محليتان لخدمات الذكاء:

- `smart_pharmacy_bot/Data/arabic_names.json`: يضيف الاسم العربي إلى فهرس RAG والمصادر وقراءة الوصفات.
- `drug_search_api_out/app/data/aliases.json`: يحول الإدخال العربي الآمن إلى اسم العائلة الإنكليزي الذي يفهمه محرك البحث.

قاعدة البيانات هي مصدر الحقيقة للتطبيق، أما الملفان فهما فهارسهما المحلية ولا
يجب تعديلهما يدوياً بمعزل عن كتالوج الأدوية المعتمد.

## الإعداد الآمن

1. انسخ `env.example` إلى `.env` داخل كل خدمة.
2. أنشئ مفتاحاً عشوائياً مختلفاً لكل خدمة، بطول 32 محرفاً على الأقل. استخدم
   `SERVICE_API_KEY` لخدمتي فحص الترخيص وبحث الأدوية، و`APP_API_KEY` لخدمة
   المساعد الصيدلي.
3. خزّن القيمة المطابقة في `ASP.NET User Secrets` أثناء التطوير:

```powershell
dotnet user-secrets set "LicenseAiService:Enabled" "true" --project ..\PharmacyGRA_1\PharmacyGRA_1.csproj
dotnet user-secrets set "LicenseAiService:ApiKey" "<LICENSE_KEY>" --project ..\PharmacyGRA_1\PharmacyGRA_1.csproj
dotnet user-secrets set "DrugSearchService:Enabled" "true" --project ..\PharmacyGRA_1\PharmacyGRA_1.csproj
dotnet user-secrets set "DrugSearchService:ApiKey" "<DRUG_SEARCH_KEY>" --project ..\PharmacyGRA_1\PharmacyGRA_1.csproj
dotnet user-secrets set "SmartPharmacyBot:Enabled" "true" --project ..\PharmacyGRA_1\PharmacyGRA_1.csproj
dotnet user-secrets set "SmartPharmacyBot:ApiKey" "<SMART_BOT_KEY>" --project ..\PharmacyGRA_1\PharmacyGRA_1.csproj
```

في الإنتاج تُمرّر القيم كمتغيرات بيئة أو من Secret Manager، ولا تُحفظ في Git أو تطبيق الجوال. ملفا `.env` مستبعدان من Git ومن صور Docker.

## التشغيل بـ Docker

من هذا المجلد:

```powershell
docker compose up --build -d
docker compose ps
```

الخدمات مربوطة افتراضياً بعنوان الجهاز المحلي فقط:

- المساعد الصيدلي: `http://127.0.0.1:8000/health/ready`
- فحص الترخيص: `http://127.0.0.1:8001/health/live`
- بحث الأدوية: `http://127.0.0.1:8002/health`

ثم شغّل `ASP.NET Core`. لإيقاف الخدمات:

```powershell
docker compose down
```

## التشغيل المحلي دون Docker

داخل كل خدمة، أنشئ بيئة Python مستقلة وثبّت `requirements.txt`، ثم:

```powershell
# license_ai_service
uvicorn app:app --host 127.0.0.1 --port 8001 --workers 1

# drug_search_api_out
uvicorn app.main:app --host 127.0.0.1 --port 8002 --workers 1

# smart_pharmacy_bot
uvicorn app:app --host 127.0.0.1 --port 8000 --workers 1
```

قد يستغرق أول طلب ترخيص وقتاً أطول بسبب تنزيل نماذج PaddleOCR. بعد تنزيلها تُستخدم النسخة المخزنة محلياً.

## حدود المسؤولية

- خدمة البحث تقترح اسماً موحداً فقط؛ `ASP.NET` يبحث بعد ذلك في مخزون الصيدليات وقاعدة البيانات ويطبق الموقع والصلاحيات.
- خدمة الترخيص تستخرج وتقارن فقط؛ قرار اعتماد الصيدلية النهائي يبقى للإدارة.
- عند تعطل خدمة البحث يعود النظام تلقائياً إلى البحث التقليدي في SQL.
- فحص الترخيص يعمل في عامل خلفي مع إعادة المحاولة، لذلك لا يفقد الطلب عند إعادة تشغيل الخادم.
- المساعد لا يقرر العلاج أو الاستبدال الطبي؛ يعرض مصادر الكتالوج ويطلب تأكيد الصيدلي.
