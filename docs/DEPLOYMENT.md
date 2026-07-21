# دليل الإعداد والتشغيل الآمن

## التطوير المحلي

لا تحفظ JWT أو مفتاح Google أو كلمة مرور المدير داخل `appsettings.json`. شغّل من جذر المستودع:

```powershell
powershell -ExecutionPolicy Bypass -File scripts/Initialize-LocalSecrets.ps1
dotnet run --project PharmacyGRA_1/PharmacyGRA_1.csproj
```

بعد نجاح التشغيل الأول وإنشاء حساب المدير، أوقف التطبيق ثم نفّذ:

```powershell
powershell -ExecutionPolicy Bypass -File scripts/Disable-LocalAdminBootstrap.ps1
```

يولّد سكربت التهيئة JWT عشوائيًا، ويقرأ مفتاح Google وكلمة المرور إدخالًا مخفيًا، ويرسل الإعدادات إلى .NET User Secrets دون وضع الأسرار في ملفات المشروع أو معاملات سطر الأوامر.

## مفتاح Google Places

أنشئ مفتاحًا جديدًا بدل أي مفتاح سبق نشره في Git، ثم طبّق عليه:

- Application restriction من نوع IP addresses لخادم الإنتاج.
- API restriction تسمح فقط بـ Places API المستخدمة.
- حصة يومية وتنبيهات للفوترة والاستخدام غير الطبيعي.
- مفتاح مستقل لكل بيئة، وعدم استعمال مفتاح الواجهة داخل Backend أو العكس.

الخادم لا يعيد المفتاح إلى Frontend. صور Google تمر عبر `/api/pharmacies/photo`، كما عُطلت سجلات HttpClient لهذا التكامل لمنع تسجيل عنوان يحوي المفتاح. مسارات Google العامة محددة افتراضيًا بـ60 طلبًا في الدقيقة لكل عنوان IP لتقليل إساءة استخدام الحصة.

## إعدادات Frontend

العنوان المحلي الافتراضي هو `http://localhost:5030/api`. يسمح CORS محليًا بالمنافذ `3000` و`5173` لكل من `localhost` و`127.0.0.1`. في الإنتاج مرّر النطاق الحقيقي فقط:

```text
Cors__AllowedOrigins__0=https://your-frontend.example
```

## إعدادات الإنتاج

استخدم Secret Manager تابعًا لمنصة الاستضافة، وليس User Secrets:

```text
ASPNETCORE_ENVIRONMENT=Production
ConnectionStrings__DefaultConnection=<sql-server-connection>
Jwt__Issuer=PharmacyProjectGRA
Jwt__Audience=<frontend-client>
Jwt__SecretKey=<random-production-secret>
GooglePlaces__ApiKey=<new-restricted-server-key>
Cors__AllowedOrigins__0=https://your-frontend.example
AdminAccount__Enabled=false
Database__InitializeOnStartup=false
```

نفّذ migrations في مهمة نشر واحدة قبل تشغيل نسخ التطبيق، ولا تترك كلمة مرور bootstrap في بيئة الإنتاج.

## التحقق

```powershell
dotnet restore PharmacyGRA_1.slnx
dotnet build PharmacyGRA_1.slnx --configuration Release
dotnet test PharmacyGRA_1.slnx --configuration Release --no-build
```

بعد النشر تحقق من `GET /api/pharmacies/health`، ومن CORS، وتسجيل الدخول، والمسارات المحمية، ثم نفّذ طلب Google Places حقيقيًا وراقب الحصة دون تسجيل المفتاح.
