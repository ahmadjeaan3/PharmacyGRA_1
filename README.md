# PharmacyProjectGRA

Backend لمشروع تخرج عبارة عن منصة دوائية تربط المستخدمين بالصيدليات والمنظمات الخيرية والإدارة. يوفر النظام البحث الجغرافي عن الصيدليات والأدوية، إدارة مخزون الصيدلية، طلبات الأدوية، الملف الطبي، التبرعات، الحملات، الإشعارات والمساعد النصي.

## التقنية والبنية

- ASP.NET Core Web API و.NET 10
- Entity Framework Core وSQL Server
- ASP.NET Core Identity وJWT
- FluentValidation وSwagger/OpenAPI
- Google Places API
- طبقات API وApplication وDomain وInfrastructure

المستودع مخصص للـBackend. واجهة الويب أو تطبيق الهاتف مستهلك مستقل للعقد المنشور عبر Swagger ولا يوجد Frontend مضمّن هنا.

## المتطلبات

- .NET SDK 10؛ يحدد [global.json](global.json) الإصدار وسياسة التوافق.
- SQL Server أو SQL Server LocalDB للتطوير على Windows.
- مفتاح Google Places عند استخدام البحث الخارجي.

## الإعداد المحلي الآمن

لا تحفظ الأسرار في `appsettings.json`. نفّذ الأوامر التالية من جذر المستودع، واستبدل القيم بأسرارك المحلية:

```powershell
dotnet user-secrets set --project PharmacyGRA_1/PharmacyGRA_1.csproj "Jwt:SecretKey" "a-random-secret-of-at-least-32-characters"
dotnet user-secrets set --project PharmacyGRA_1/PharmacyGRA_1.csproj "GooglePlaces:ApiKey" "your-google-places-key"
dotnet user-secrets set --project PharmacyGRA_1/PharmacyGRA_1.csproj "AdminAccount:Enabled" "true"
dotnet user-secrets set --project PharmacyGRA_1/PharmacyGRA_1.csproj "AdminAccount:Email" "admin@example.com"
dotnet user-secrets set --project PharmacyGRA_1/PharmacyGRA_1.csproj "AdminAccount:Password" "a-strong-local-password"
```

يمكن تغيير اتصال قاعدة البيانات كذلك:

```powershell
dotnet user-secrets set --project PharmacyGRA_1/PharmacyGRA_1.csproj "ConnectionStrings:DefaultConnection" "your-sql-server-connection"
```

ثم شغّل:

```powershell
dotnet restore PharmacyGRA_1.slnx
dotnet tool restore
dotnet run --project PharmacyGRA_1/PharmacyGRA_1.csproj
```

في بيئة Development تتوفر Swagger UI على `/swagger`. عنوان التشغيل الافتراضي هو `http://localhost:5030`.

## البناء والاختبارات

```powershell
dotnet build PharmacyGRA_1.slnx --configuration Release
dotnet test PharmacyGRA_1.slnx --configuration Release --collect:"XPlat Code Coverage"
```

مشروع الاختبارات يجمع اختبارات وحدة لدورة طلب الدواء واختبارات تكامل لإقلاع الـAPI والتحقق من الحماية. لا يحتاج اختبار التكامل إلى قاعدة بيانات خارجية.

## قاعدة البيانات

يطبق التطبيق EF Core migrations وينشئ أدوار النظام عند الإقلاع افتراضيًا، من دون إنشاء حسابات أو بيانات تجريبية. كما يستورد تلقائيًا كتالوج الأدوية السوري المعتمد المضمّن في حزمة النشر، بما فيه الأسماء التجارية العربية. يعتمد الاستيراد على بصمة الملف، لذلك يُنفذ مرة واحدة لكل إصدار من الكتالوج ولا يكرر البيانات عند إعادة التشغيل.

لتعطيل التهيئة أو استيراد الكتالوج، مثل الاختبارات أو بعض مهام الإدارة:

```text
Database__InitializeOnStartup=false
MedicineCatalog__ImportOnStartup=false
```

لا تُرفع نسخة قاعدة البيانات التشغيلية إلى GitHub؛ تُنشأ قاعدة الاستضافة من
المigrations والكتالوج المضمّن، وتبقى الحسابات والطلبات والملفات الصحية داخل
قاعدة بيانات الاستضافة فقط.

عند تشغيل الـAPI خلف reverse proxy موثوق ينهي اتصال HTTPS، اضبط:

```text
ReverseProxy__TrustForwardedHeaders=true
```

واضبط `Cors__AllowedOrigins__0` على عنوان واجهة الويب الفعلي. لا تُفعّل الثقة
بالترويسات المحولة عندما يكون الخادم مكشوفًا مباشرة دون proxy موثوق.

تفاصيل التهيئة والإطلاق والإنتاج موجودة في [دليل النشر](docs/DEPLOYMENT.md)، وفهرس المسارات في [مرجع API](docs/API.md).

## الأدوار

- `User`: الملف الطبي، البحث، الطلبات، التقييمات والتبرعات.
- `Pharmacy`: الملف والموقع وساعات العمل والمخزون والرد على الطلبات.
- `Organization`: التحقق والحملات وعروض التبرع وطلبات المساعدة.
- `Admin`: الموافقات والتحقق ولوحة الإدارة والعمليات الحساسة.

## الأمان

- يلزم Secret JWT عشوائي لا يقل عن 32 محرفًا.
- حساب المدير الافتراضي معطل، ولا يُنشأ إلا عند توفير إعداداته السرية.
- تنظيف cache محصور بدور Admin.
- الأخطاء غير المتوقعة لا تكشف تفاصيل الاستثناء في الإنتاج.
- يجب تدوير أي مفتاح أو كلمة مرور سبق نشرها في سجل Git؛ حذفها من آخر نسخة لا يلغي صلاحيتها تلقائيًا.
