# Drug Search API (FastAPI)

باك اند FastAPI مستقل لمحرك بحث الأدوية الذكي (نفس منطق `nlp_drug_search.py`
الأصلي)، بدون أي واجهة أمامية مضمّنة — كل التفاعل بصير عبر REST API،
وأي فرونت (ويب، موبايل، أي شي) بيتصل فيه عبر HTTP عادي.

## البنية

```
drug_search_api/
├── app/
│   ├── main.py                    # نقطة إقلاع FastAPI
│   ├── config.py                  # إعدادات عامة (مسارات، thresholds، CORS)
│   ├── schemas.py                 # نماذج Pydantic لطلبات/استجابات الـ API
│   ├── data/
│   │   └── drugs.json             # قاعدة بيانات الأدوية
│   ├── services/
│   │   ├── engine.py              # تحميل محرك البحث كـ singleton
│   │   └── nlp_drug_search.py     # نواة البحث (fuzzy + لوحة مفاتيح + صوتي)
│   └── routers/
│       ├── health.py              # GET /health
│       └── search.py              # GET|POST /api/search
├── requirements.txt
└── README.md
```

## التشغيل

```bash
pip install -r requirements.txt
uvicorn app.main:app --host 127.0.0.1 --port 8002 --workers 1
```

بعدها افتح:
- `http://127.0.0.1:8002/docs` → واجهة Swagger تفاعلية.
- `http://127.0.0.1:8002/health` → فحص إن الخدمة شغالة وعدد الأدوية المحمّلة.

يجب إرسال المفتاح الموجود في `SERVICE_API_KEY` ضمن الترويسة `X-API-Key`
مع نقاط البحث. نقطة الصحة وحدها متاحة دون مفتاح. لا تربط تطبيق الجوال بهذه
الخدمة مباشرة؛ المستهلك المسموح هو خادم `ASP.NET`.

## استخدام الـ API

### بحث (GET)
```
GET /api/search?q=اوجمنتين&limit=5
```

### بحث (POST)
```
POST /api/search
Content-Type: application/json

{ "query": "panadol extar", "limit": 5 }
```

### مثال استجابة
```json
{
  "status": "suggestions",
  "query": "panadol extar",
  "matches": [
    { "name": "Panadol Extra", "score": 91.0, "variants": ["Panadol Extra 500mg", "..."] }
  ],
  "keyboard_suggestion": null,
  "keyboard_matches": [],
  "message": "ما لقينا تطابق تام، هل تقصد أحد هالأسماء؟"
}
```

`status` بيكون واحد من:
`exact` | `suggestions` | `keyboard_mismatch` | `phonetic_suggestion` | `no_match`

## ربطه بميزة "أقرب 3 صيدليات"

نفس فكرة الملف الأصلي: هاد الـ API **ما إله علاقة ببيانات الصيدليات إطلاقاً**.
شغلته الوحيدة إنه ياخد إدخال غامض من المستخدم ويرجعلك اسم/أسماء دواء دقيقة
موجودة أصلاً بقاعدة بياناتك (`matches[].variants`)، وبعدين انت بتمررها
كما هي لمنطق البحث عن الصيدليات عندك (endpoint تاني بمشروعك).

## ضبط الحساسية (Thresholds)

بأعلى الكلاس `DrugSearchEngine` بملف `app/services/nlp_drug_search.py`:
```python
EXACT_THRESHOLD = 95
SUGGEST_THRESHOLD = 70
KEYBOARD_MARGIN = 15
KEYBOARD_FALLBACK_THRESHOLD = 85
```

### تحديث إضافي: كشف لوحة مفاتيح بالاتجاه التاني (عربي فعّال بدل إنكليزي)

بلاغ تاني اتصلح: لما تكتب بلوحة مفاتيح عربية وانت قاصد اسم لاتيني
(مثلاً تكتب `شسحهقهى` وانت قاصد `aspirin`)، المقارنة "المباشرة" (عربي
مقابل قاعدة بيانات لاتينية بالكامل) ما إلها أي معنى أصلاً - نتيجتها
ضجيج. هلق لما يكون المباشر ضعيف (تحت 55) وتصحيح لوحة المفاتيح طلّع
score قوي (65+)، بنثق فيه مباشرة كـ `keyboard_mismatch` حتى لو الفرق
مش كبير جداً - بس ما بنعطي ثقة زايدة لمجرد تشابه عرضي ضعيف (جربت هالحد
65 خصيصاً حتى نص عشوائي كامل زي `xyzxyzxyz` يضل `no_match` وما يطلع
اقتراح لوحة مفاتيح غلط).

## جديد v2 بـ `nlp_drug_search.py`

- **إصلاح بَگ حقيقي**: بحث زي `hsfdvdk` (المستخدم قاصد "اسبيرين" بس
  لوحة المفاتيح كانت إنكليزي) كان ما يشتغل، لأنو تصحيح لوحة المفاتيح
  كان يوقف عند النص العربي المصحّح (`اسبيرين`) بلا ما يكمل يحوّله
  صوتياً للاتيني (`aspirin`) ليطابق قاعدة بيانات أسماؤها لاتينية.
  هلق البحث عن `hsfdvdk` بيرجع `status: keyboard_mismatch` مع
  `keyboard_suggestion: "اسبيرين"` و `keyboard_matches[0].name == "Aspirin"`
  (score 100). **جربتها فعلياً وتأكدت انها صارت تشتغل.**
- **Alias Dictionary**: قاموس يدوي مدمج بالكود (`DEFAULT_MANUAL_ALIASES`)
  + قاموس تلقائي (جذر الاسم بعد شيل لواحق متل Forte/Plus/SR) + ملف
  خارجي اختياري `app/data/aliases.json` (لو موجود بينحمّل تلقائياً،
  شكله `{"بندول": "Panadol Extra"}`). أي alias هدفه مش موجود فعلياً
  بقاعدة بياناتك بينتجاهل بهدوء.
- **Normalization** أقوى: أرقام عربية↔لاتينية، تقليص تكرار الحروف
  (تطويل)، حروف فارسية شائعة (پ چ گ).
- **Keyboard/Phonetic** مسلسلين مع بعض (الإصلاح الأساسي أعلاه) + دعم
  نص "mixed" (يجرب الاتجاهين).
- **Search Index**: فهرس token يقلّل عدد المرشحين قبل التطابق التقريبي
  (بقاعدة بيانات فيها ~11 ألف اسم كان في تسريع ملموس).
- **Re-ranking**: كل الإشارات (alias/فازي/صوتي/لوحة مفاتيح/دلالي)
  بتنجمع بقائمة وحدة، كل عائلة دوا بتاخد أعلى score إلها، وبعدين ترتيب
  نهائي.
- **Cache**: نتائج البحث تنخزن بذاكرة (LRU بسيط، حجمه قابل للتعديل عبر
  `query_cache_size`)، جربتها وأكدت إنو نفس البحث المكرر بيرجع فوري.
- **حقل إضافي** `matched_via` جوا كل نتيجة (direct/alias/phonetic/
  keyboard/keyboard_phonetic/semantic) - للتشخيص بس، ما بيأثر عالشكل
  الأساسي للـ JSON.

### طبقة MiniLM (اختيارية) - ⚠️ ملاحظة صراحة

كتبتها بس **ما قدرت أثبّت `sentence-transformers` ولا حمّل نموذج
MiniLM بهالبيئة (ما في اتصال إنترنت هون)**، فما قدرت أتحقق منها
فعلياً بالتشغيل - بعكس كل الميزات فوق يلي جربتها وأكدت شغلها. الكود
مكتوب بحيث:
- إذا `sentence-transformers`/`numpy` مش مثبتين -> الطبقة الدلالية
  تتعطّل تلقائياً بهدوء، والمحرك يكمل يشتغل عادي بكل الاستراتيجيات
  التانية (هيك جربته فعلياً بهالبيئة).
- إذا مثبتين ومفعّلين (`enable_semantic=True` عند `from_json`)، بيحمّل
  نموذج `all-MiniLM-L6-v2` مرة وحدة (lazy)، يحسب embeddings لكل أسماء
  الأدوية، ويخزّنها بملف cache (`app/data/.embedding_cache.pkl`) حتى
  ما يعيد الحساب كل إقلاع.
- بيستخدمها فقط كخط دفاع أخير (`status: suggestions`) لما كل
  الاستراتيجيات النصية ما تلاقي شي مقنع.

**رجاءً جربها ببيئتك (فيها إنترنت) بعد `pip install sentence-transformers
numpy` وفعّل `enable_semantic=True`، وأخبرني إذا في أي مشكلة.**

## ملف Aliases خارجي (اختياري)

حط ملف `app/data/aliases.json` بهالشكل:
```json
{
  "بندول": "Panadol",
  "ادول اطفال": "Adol Kids"
}
```
وبينحمّل تلقائياً عند `DrugSearchEngine.from_json(...)` بدون أي تعديل
إضافي بالكود.

## ملاحظة

هاد المشروع بنية أولية قياسية لـ FastAPI. إذا عندك بنية محددة بمشروعك
الأصلي (مثلاً من ملف `license_ai_service.rar`) وبدك نطابقها بالضبط،
ابعتلي محتواها كـ `.zip` وبعدّل التنظيم ليطابقها.
