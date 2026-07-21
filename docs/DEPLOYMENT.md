# دليل التشغيل والنشر

## إعدادات الإنتاج المطلوبة

استخدم متغيرات البيئة أو secret manager الخاص بمنصة الاستضافة. تتحول النقطتان في مفاتيح .NET إلى شرطتين سفليتين:

```text
ASPNETCORE_ENVIRONMENT=Production
ConnectionStrings__DefaultConnection=<sql-server-connection>
Jwt__Issuer=PharmacyProjectGRA
Jwt__Audience=<frontend-or-mobile-client>
Jwt__SecretKey=<random-secret-at-least-32-characters>
GooglePlaces__ApiKey=<restricted-google-key>
Cors__AllowedOrigins__0=https://your-frontend.example
AdminAccount__Enabled=false
```

إذا كان إنشاء المدير ضروريًا لأول تشغيل فقط، فعّل `AdminAccount__Enabled` مع الاسم والبريد وكلمة مرور قوية، شغّل التهيئة مرة واحدة، ثم عطله وأزل كلمة المرور من بيئة التشغيل.

## قاعدة البيانات والترحيلات

الإعداد الافتراضي `Database__InitializeOnStartup=true` يطبق migrations وينشئ أدوار النظام عند إقلاع التطبيق، ولا ينشئ حسابات أو بيانات تجريبية. في الإنتاج متعدد النسخ يفضل تنفيذ migrations في مهمة نشر واحدة ثم تشغيل النسخ مع:

```text
Database__InitializeOnStartup=false
```

إنشاء سكربت SQL قابل للتكرار:

```powershell
dotnet ef migrations script --idempotent `
  --project PharmacyGRA_1/Infrastructure/PharmacyProjectGRA.Infrastructure.csproj `
  --startup-project PharmacyGRA_1/PharmacyGRA_1.csproj `
  --output artifacts/migrations.sql
```

خذ نسخة احتياطية من قاعدة الإنتاج واختبر السكربت في staging قبل التطبيق.

## البناء والنشر

```powershell
dotnet restore PharmacyGRA_1.slnx
dotnet test PharmacyGRA_1.slnx --configuration Release --no-restore
dotnet publish PharmacyGRA_1/PharmacyGRA_1.csproj --configuration Release --output artifacts/publish
```

بيئة التشغيل تحتاج ASP.NET Core Runtime 10 إذا كان النشر framework-dependent. ويمكن نشر التطبيق self-contained إذا لم يتوفر Runtime على الخادم.

## فحوص ما بعد النشر

1. تحقق من `GET /api/pharmacies/health`.
2. تحقق أن `/swagger` غير متاح في Production.
3. اختبر تسجيل الدخول وتوقيع JWT ومدة صلاحيته.
4. تأكد من CORS للواجهة المعتمدة فقط.
5. تحقق من اتصال SQL Server وتطبيق آخر migration.
6. اختبر Google Places بمفتاح مقيد باسم الخدمة وعناوين الخادم.
7. راقب السجلات باستخدام `traceId` الموجود في Problem Details.

## فصل الواجهة

هذا المستودع Backend فقط. يجب أن تحفظ الواجهة عنوان API في إعداد بيئي، وأن تعتمد عقد Swagger بدل نسخ نماذج غير موثقة. لا تضف نطاق الواجهة إلى CORS إلا عند نشره فعليًا.

## تدوير الأسرار

أي مفتاح Google أو كلمة مرور أو JWT secret ظهر سابقًا في Git يعتبر مكشوفًا حتى لو حُذف من الملف الحالي. ألغ المفتاح القديم من مزوده، أنشئ بديلًا، قيّد صلاحياته، ثم خزنه في secret manager.
