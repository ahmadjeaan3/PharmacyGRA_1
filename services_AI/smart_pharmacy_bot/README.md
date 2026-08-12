# Smart Pharmacy Bot API v3

نسخة محسنة ومناسبة كأساس قوي للإنتاج لمساعد صيدلي عربي يعتمد على RAG.

## ما الذي تغير؟

- نموذج Embedding متعدد اللغات مناسب للعربية: `intfloat/multilingual-e5-small` افتراضيًا لتشغيل عملي على المعالج.
- Reranker متعدد اللغات: `cross-encoder/mmarco-mMiniLMv2-L12-H384-v1`.
- بحث هجين: Dense + BM25 + Reciprocal Rank Fusion + Exact-field boosts.
- عتبة ثقة تمنع إرسال نتائج عشوائية إلى Gemini.
- Structured Output من Gemini في `/ask` باستخدام Pydantic.
- مصادر مرقمة وإحالات `[1]` داخل الإجابة.
- ذاكرة وكاش معزولان حسب الجلسة؛ Redis اختياري محليًا وموصى به للإنتاج.
- حفظ Embeddings على القرص وإعادة بنائها فقط عند تغير CSV أو نموذج Embedding.
- Safety routing يفرق بين إيذاء النفس، الجرعة الزائدة، وطلبات إساءة الاستخدام.
- Rate limiting وAPI key اختياري وSession ID مولد من السيرفر.
- Streaming حقيقي باستخدام Server-Sent Events.

## بيانات الأدوية العربية

ضع الملف في `Data/local_clean.csv`. الحقول المدعومة:

```text
medicineName,arabicName,activeIngredient,form,strength,manufacturer,package,source
```

يُحفظ قاموس الأسماء التجارية العربية المعتمد في `Data/arabic_names.json`، ويُدمج
تلقائياً مع `local_clean.csv` عند الإقلاع. يدخل `arabicName` في الفهرسة والبحث
الهجين والمصادر المعادة وقراءة الوصفات، لذلك يمكن للمستخدم إدخال الاسم العربي
حتى عندما يكون الاسم الأساسي في CSV باللغة الإنكليزية. عند تعديل CSV أو قاموس
الأسماء العربية يُعاد بناء Embeddings تلقائياً في أول تشغيل فقط.

أي عمود ناقص سيملأ بـ `غير متوفر`، لكن جودة الإجابة تعتمد على جودة البيانات نفسها.

## بناء قاعدة المعرفة الرسمية

قاعدة المنتجات السورية تبقى في `Data/local_clean.csv`. أما الاستطبابات والتحذيرات
والآثار والتداخلات فتُبنى في ملف مستقل مع المصدر والرابط وتاريخ الجلب:

```powershell
python scripts/build_clinical_knowledge.py --max-ingredients 25
```

بعد التحقق من العينة شغّل الاستيراد لكل المواد النظيفة:

```powershell
python scripts/build_clinical_knowledge.py
```

يدعم المستورد حاليًا:

- openFDA Drug Labels: أقسام النشرة الرسمية المطابقة للمادة الفعالة.
- RxNorm API: توحيد المادة إلى RxCUI، ولا يقبل المطابقات الضعيفة.
- MedlinePlus: استيراد XML رسمي اختياري عبر `--medlineplus-xml FILE`.

تُحفظ الاستجابات الخام في `Data/source_cache` لإعادة التشغيل والتدقيق، ولا تُرفع
إلى Git. لا يدمج المشروع DDInter أو DrugBank دون ترخيص صريح. ICD-11 يحتاج بيانات
OAuth من WHO، وEMA يُستورد من ملف رسمي محدد بدل scraping.

يمكن تبديل النموذجين من `.env` إلى نسخ أكبر عند توفر ذاكرة ومعالج أقوى، دون تعديل الكود.

## تشغيل محلي

```bash
python -m venv .venv

# Windows
.venv\Scripts\activate
Copy-Item env.example .env

# Linux/macOS
source .venv/bin/activate
cp env.example .env

pip install -r requirements.txt
# عدّل GEMINI_API_KEY ويفضل ترك REDIS_URL فارغًا إذا لم تشغّل Redis محليًا.
uvicorn app:app --host 127.0.0.1 --port 8000 --workers 1
```

الوثائق التفاعلية:

```text
http://localhost:8000/docs
```

## تشغيل Docker

```bash
cp env.example .env
# عدّل المفاتيح والإعدادات
mkdir -p Data
# ضع Data/local_clean.csv
docker compose up --build
```

## طلب عادي

```bash
curl -X POST "http://localhost:8000/ask" \
  -H "Content-Type: application/json" \
  -H "X-API-Key: change_this_in_production" \
  -d '{"question":"هل يوجد دواء باسم Panadol عيار 500؟"}'
```

احفظ `session_id` الذي يعيده السيرفر وأرسله في الأسئلة التالية:

```bash
curl -X POST "http://localhost:8000/ask" \
  -H "Content-Type: application/json" \
  -H "X-API-Key: change_this_in_production" \
  -d '{"question":"وما المادة الفعالة؟","session_id":"SESSION_FROM_PREVIOUS_RESPONSE"}'
```

## Streaming عبر SSE

الأحداث الممكنة:

- `metadata`: الجلسة والمصادر والاستعلام المعاد صياغته.
- `token`: جزء جديد من الإجابة.
- `replacement`: إجابة بديلة كاملة إذا فشل البث.
- `done`: النتيجة النهائية الكاملة.

```bash
curl -N -X POST "http://localhost:8000/ask-stream" \
  -H "Content-Type: application/json" \
  -H "X-API-Key: change_this_in_production" \
  -d '{"question":"ابحث عن دواء يحتوي باراسيتامول 500 mg"}'
```

## نقاط التكامل مع ASP.NET Core

- `GET /health`: حالة الخدمة بالصيغة التي يستهلكها الباك.
- `POST /alternatives`: يقترح مستحضرات أخرى فقط عند تطابق المادة الفعالة والعيار والشكل الصيدلاني، ولا يمثل قرار استبدال علاجي.
- `POST /predict-stockout`: يحسب خطر النفاد بتوقع شفاف مبني على الاستهلاك الفعلي ومخزون أمان لسبعة أيام.
- `POST /extract-prescription`: يقرأ الوصفات المطبوعة عبر Gemini Vision، مع محاولة OCR محلية للصور عند تعطل الخدمة السحابية.
- `POST /ask`: إجابة RAG عادية.
- `POST /ask-stream`: إجابة RAG متدفقة عبر SSE.

تشترك النقاط الوظيفية في حماية `X-API-Key` وتحديد معدل الطلبات. أما `/health/live` و`/health/ready` فمخصصتان لفحص الحاوية.

## ضبط عتبة الثقة

`MIN_RERANK_SCORE=0.45` قيمة بداية وليست قيمة طبية مضمونة. أنشئ ملف تقييم عربي يحتوي:

- سؤال.
- رقم/اسم الصف الصحيح.
- أسئلة يجب ألا تعيد أي نتيجة.

ثم جرّب عدة قيم واحسب Precision/Recall. في بوت دوائي يفضل رفع Precision حتى لو انخفض Recall، لأن قول «لا توجد نتيجة موثوقة» أفضل من إرجاع دواء خاطئ.

## ملاحظات إنتاجية

- استخدم Worker واحدًا لكل Container؛ كل Worker يحمل نسخة مستقلة من النماذج.
- وسّع الخدمة بزيادة عدد الحاويات، واستخدم Redis لمشاركة الذاكرة والكاش والـrate limit.
- لا تسجل نصوص الأسئلة الصحية كاملة في logs.
- شغّل الخدمة خلف HTTPS وReverse Proxy.
- راجع نتائج النظام مع صيدلي، ولا تعتمد على بيانات الأسماء والعيارات للإجابة عن الاستعمالات أو الجرعات أو التداخلات.
