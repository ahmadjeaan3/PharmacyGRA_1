# مرجع ربط Frontend

المسار الأساسي المحلي هو:

```text
http://localhost:5030/api
```

Swagger في بيئة Development هو المصدر الدقيق لنماذج الطلب والاستجابة:

```text
http://localhost:5030/swagger
```

بعد تسجيل الدخول خزّن `accessToken` و`expiresAtUtc` وبيانات `user`، وأرسل التوكن إلى المسارات المحمية:

```http
Authorization: Bearer <accessToken>
```

لا ترسل مفتاح Google Places إلى Frontend. الحقل `photoUrl` القادم من نتائج Google يشير إلى Backend proxy، ولذلك استخدمه نسبةً إلى أصل الـAPI إذا كان رابطًا يبدأ بـ `/`.

الأدوار هي `User` و`Pharmacy` و`Organization` و`Admin`. الصيدلية والمنظمة تحتاجان اعتماد المدير قبل استخدام الوظائف المقيدة. تعامل الواجهة مع `401` بتسجيل الخروج، ومع `403` كرفض صلاحية، ومع Problem Details لإظهار رسالة آمنة وربط الخطأ بواسطة `traceId`.

المجموعات الأساسية:

- `/api/auth`: التسجيل وتسجيل الدخول.
- `/api/users`: ملف المستخدم والبحث والطلبات والتقييمات.
- `/api/pharmacy`: ملف الصيدلية والمخزون وساعات العمل والطلبات.
- `/api/organization`: التحقق والحملات والتبرعات والمساعدة.
- `/api/admin`: الاعتمادات ولوحة الإدارة.
- `/api/pharmacies`: البحث المحلي والخارجي والتفاصيل والصور.
- `/api/medicines`: كتالوج الأدوية.
- `/api/notifications`: الإشعارات.
- `/api/chat`: جلسات المساعد النصي.

استخدم ملف Swagger لتوليد عميل TypeScript بدل نسخ DTOs يدويًا.
