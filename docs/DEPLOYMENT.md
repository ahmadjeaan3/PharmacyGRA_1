# نشر PharmacyGRA Backend

## ما الذي يُنشر؟

تتضمن حزمة النشر API وقاعدة SQL Server ذات تخزين دائم وخدمات الذكاء الثلاث
وRedis. تُطبق EF Core migrations تلقائياً، ثم يُستورد كتالوج الأدوية السوري
المضمّن مع الأسماء العربية مرة واحدة اعتماداً على بصمة الملف.

لا تُرفع قاعدة البيانات التشغيلية أو كلمات المرور إلى GitHub. تبقى بيانات
المستخدمين والطلبات والوثائق داخل volume قاعدة بيانات الاستضافة.

## متطلبات الخادم

- Linux VPS يدعم Docker وDocker Compose v2.
- 4 أنوية وذاكرة 8 GB على الأقل عند تشغيل خدمات الذكاء الثلاث معاً.
- مساحة 25 GB على الأقل للنماذج وSQL Server والصور.
- نطاق HTTPS خلف reverse proxy مثل Nginx أو Caddy.

## أول نشر

```bash
git clone https://github.com/ahmadjeaan3/PharmacyGRA_1.git
cd PharmacyGRA_1
cp deploy/env.production.example deploy/.env
# عدّل deploy/.env وضع أسراراً حقيقية وعنوان واجهة الويب.
docker compose --env-file deploy/.env -f docker-compose.production.yml up --build -d
docker compose --env-file deploy/.env -f docker-compose.production.yml ps
```

تحقق بعد جاهزية الحاويات:

```bash
curl http://127.0.0.1:8080/api/health/live
curl http://127.0.0.1:8080/api/health/ready
```

قد يستغرق أول تشغيل للمساعد وفاحص الترخيص عدة دقائق لتنزيل النماذج وبناء
الفهارس. لا يُكشف أي منفذ لخدمات Python أو SQL Server خارج شبكة Docker؛ المنفذ
العام الوحيد افتراضياً هو API على `8080`.

## التحديث

```bash
git pull --ff-only
docker compose --env-file deploy/.env -f docker-compose.production.yml up --build -d
```

التحديث لا يحذف volume قاعدة البيانات. يطبق API migrations الجديدة ويستورد
إصدار الكتالوج الجديد فقط إذا تغيرت بصمته.

## النسخ الاحتياطي

يجب أخذ نسخة SQL Server دورية وتخزينها خارج الخادم. لا تستخدم GitHub كنسخة
احتياطية لقاعدة البيانات، ولا تضع ملفات `.bak` داخل المستودع.
