# Pharmacy License Verification — AI Service

خدمة Python مستقلة (FastAPI) مسؤولة بس عن الجزء الملوّن بالمخطط:

```
Python AI Service → PaddleOCR → Extract Text → Parser → JSON
```

بتستقبل صورة الترخيص + الاسم يلي كتبه المستخدم بالتسجيل من ASP.NET Core، وبترجع:
1. البيانات المستخرجة من الترخيص (structured JSON).
2. نتيجة المطابقة (`is_match` + `match_score`) بين اسم التسجيل واسم الترخيص.

**القرار النهائي (إنشاء الحساب أو رفضه) لسا من مسؤولية ASP.NET** — هاي الخدمة بترجع نتيجة جاهزة بس ما بتاخد القرار ولا توصل بقاعدة بيانات المستخدمين.

## بنية الترخيص المفترَضة

الخدمة مبنية على عيّنة ترخيص وزارة الصحة السورية بمزاولة مهنة الصيدلة، يلي بتنكتب كجملة متصلة:

```
ترخّص <الاسم> بنت/ابن <اسم الأب> المولود(ة) في <المكان> عام <السنة>
والمسجل(ة) في سجل الصيادلة رقم <رقم> وتاريخ <تاريخ> ...
```

⚠️ **مهم:** الـ Regex بملف `app.py` (قسم 5) اتبنى على عيّنة وحيدة. جرّبه على عدة صور ترخيص حقيقية (خط مختلف، جودة سكان مختلفة) وعدّل الأنماط عند الحاجة قبل الإنتاج. كل حقل رجعته الخدمة اختياري (`Optional`) بالضبط لهاد السبب — إذا نمط الترخيص تغيّر شوي، الحقول التانية بتضل تنستخرج وبس الحقل يلي ما انطبق منه الـ pattern بيرجع `null`.

## المطابقة بين الاسمين

`name_match_score()` بتحسب Arabic name similarity بدمج:
- **Dice coefficient** على الكلمات (token overlap) — ما بتتأثر بترتيب الكلمات.
- **SequenceMatcher ratio** على الحروف — بتمسك أخطاء OCR البسيطة داخل الكلمة.

قبل المقارنة، بيصير تطبيع (`normalize_arabic_name`): حذف التشكيل، توحيد الألف والهمزات والتاء المربوطة. **ما** بنشيل "ال" التعريف عمداً، تجنّبًا لتطابقات خاطئة بين أسماء عائلات مختلفة فعليًا.

عتبة القبول الافتراضية `MIN_NAME_MATCH_SCORE=0.75`. جرّبها على أسماء حقيقية وعدّلها — كل ما رفعتها قلّت الأخطاء الإيجابية الكاذبة (قبول اسم غلط) وزادت احتمال رفض تسجيل صحيح.

## التشغيل محليًا

```bash
python -m venv .venv
source .venv/bin/activate   # أو .venv\Scripts\activate على Windows
pip install -r requirements.txt
cp env.example .env
# عدّل SERVICE_API_KEY وMIN_NAME_MATCH_SCORE حسب الحاجة
uvicorn app:app --host 0.0.0.0 --port 8001 --workers 1
```

أول طلب OCR رح يكون بطيء (تحميل نماذج PaddleOCR وتنزيلها إذا أول مرة). التوثيق التفاعلي: `http://localhost:8001/docs`.

## نقطة النهاية الرئيسية

```bash
curl -X POST "http://localhost:8001/verify-license" \
  -H "Content-Type: application/json" \
  -H "X-API-Key: change_this_in_production" \
  -d '{
        "registered_name": "نسرين الباش",
        "file_name": "license.jpg",
        "content_type": "image/jpeg",
        "base64_data": "<BASE64_OF_IMAGE>"
      }'
```

مثال الرد:

```json
{
  "success": true,
  "is_readable": true,
  "rejection_reason": null,
  "extracted": {
    "full_name": "نسرين الباش",
    "parent_name": "ناصر",
    "birth_place": "حلب",
    "birth_year": "1997",
    "registry_number": "39",
    "registry_date": "2022/3/6",
    "decree_number": "12",
    "decree_date": "1970/1/7",
    "document_serial_number": null,
    "raw_text": "...",
    "ocr_avg_confidence": 0.91
  },
  "match": {
    "registered_name": "نسرين الباش",
    "extracted_name": "نسرين الباش",
    "match_score": 1.0,
    "is_match": true,
    "threshold": 0.75
  },
  "request_id": "...",
  "latency_ms": 7
}
```

من جهة ASP.NET، القرار بسيط:

```csharp
if (response.IsReadable && response.Match.IsMatch)
{
    // أنشئ الحساب
}
else
{
    // ارفض واعرض response.RejectionReason أو "الاسم لا يطابق الترخيص"
}
```

## نقطة نهاية إضافية للتصحيح

`POST /extract-license` — نفس الاستخراج بدون مطابقة اسم، مفيدة لاختبار جودة الـ OCR والـ parser بمعزل عن منطق التسجيل.

## الأمان

- الخدمة مصممة تتنادى من ASP.NET بس (service-to-service)، مو من الفرونت مباشرة.
- فعّل `SERVICE_API_KEY` بالإنتاج وابعته من ASP.NET بـ header `X-API-Key`.
- ما تعرّض هاد الـ endpoint مباشرة للإنترنت — خليه وراء ASP.NET أو reverse proxy مع شبكة داخلية.
- الصور ما بتنخزن على القرص، بتتعالج بالذاكرة وبس.

## ملاحظات إنتاجية

- Worker واحد لكل container (`--workers 1`) — نفس منطق مشروع البوت السابق: كل worker بيحمّل نسخته من نموذج PaddleOCR، والاستدعاءات متزامنة (serialized) عبر lock داخل `LicenseOCREngine`.
- `paddlepaddle` + `paddleocr` تبعيات ثقيلة نسبيًا (تحميل نماذج عند أول تشغيل) — خطط للـ cold start ولحجم الـ container.
- راقب `ocr_avg_confidence` وnسبة الطلبات يلي بترجع `is_readable=false` بمرور الوقت؛ إذا زادت كثير هاد مؤشر إنو نوع الصور يلي عم توصل مختلف عن العيّنة يلي اتبنى عليها الـ parser.
