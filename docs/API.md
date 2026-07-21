# مرجع PharmacyProjectGRA API

المسار الأساسي هو `/api`. استخدم Swagger في `/swagger` للحصول على نماذج الطلب والاستجابة وقواعد التحقق المولدة من النسخة الحالية.

أرسل JWT بالشكل التالي للمسارات المحمية:

```http
Authorization: Bearer <token>
```

## المصادقة `/api/auth`

| Method | Route | الوصف |
|---|---|---|
| POST | `/register/user` | تسجيل مستخدم |
| POST | `/register/pharmacy` | تسجيل صيدلية بانتظار الاعتماد |
| POST | `/register/organization` | تسجيل منظمة بانتظار الاعتماد |
| POST | `/login` | تسجيل الدخول وإرجاع JWT |

## المستخدم `/api/users` — دور User

| Method | Route | الوصف |
|---|---|---|
| GET | `/me` | الملف الشخصي |
| GET/PUT | `/me/medical-profile` | قراءة أو تحديث الملف الطبي |
| GET | `/me/health-card` | البطاقة الصحية |
| GET | `/me/dashboard` | لوحة المستخدم |
| PUT | `/me/location` | تحديث الموقع |
| GET | `/me/location-context` | سياق الموقع المحفوظ أو المرسل |
| POST | `/me/search-medicines` | البحث عن دواء في الصيدليات القريبة |
| GET | `/me/nearest-pharmacies` | أقرب الصيدليات |
| GET | `/me/pharmacies/{pharmacyId}` | تفاصيل صيدلية مسجلة |
| POST | `/me/pharmacies/{pharmacyId}/medicine-requests` | طلب دواء |
| GET | `/me/medicine-requests` | قائمة طلبات المستخدم |
| GET | `/me/medicine-requests/{requestId}` | تفاصيل طلب |
| POST | `/me/medicine-requests/{requestId}/cancel` | إلغاء طلب معلق |
| POST | `/me/pharmacies/{pharmacyId}/rating` | تقييم صيدلية |
| GET | `/me/search-history` | سجل البحث |

## الصيدلية `/api/pharmacy` — دور Pharmacy

| Method | Route | الوصف |
|---|---|---|
| GET | `/me/dashboard` | لوحة الصيدلية والتنبيهات |
| GET | `/me` | ملف الصيدلية |
| PUT | `/me/profile` | تحديث الملف |
| PUT | `/me/location` | تحديث الموقع يدويًا |
| GET | `/me/location/candidates` | مرشحو Google Places |
| POST | `/me/location/link` | ربط مكان خارجي |
| GET | `/me/open-status` | حالة الفتح الحالية |
| GET/PUT | `/me/working-hours` | قراءة أو استبدال ساعات العمل |
| GET/POST | `/me/medicines` | قراءة المخزون أو إضافة عنصر |
| PUT/DELETE | `/me/medicines/{inventoryItemId}` | تعديل أو حذف عنصر مخزون |
| GET | `/me/requests` | طلبات الأدوية الواردة |
| GET | `/me/requests/{requestId}` | تفاصيل طلب وارد |
| PUT | `/me/requests/{requestId}/response` | متوفر/غير متوفر وبديل اختياري |
| GET | `/catalog/medicines` | البحث في دليل الأدوية |

## محدد الصيدليات `/api/pharmacies`

| Method | Route | الحماية/الوصف |
|---|---|---|
| GET | `/registered/nearby` | الصيدليات المسجلة القريبة |
| GET | `/registered/{pharmacyId}` | تفاصيل صيدلية مسجلة |
| GET | `/nearby` | نتائج Google أو cache |
| POST | `/search` | بحث خارجي مفصل |
| GET | `/closest` | أقرب الصيدليات المسجلة |
| GET | `/external/closest` | أقرب نتائج خارجية |
| GET | `/details/{placeId}` | تفاصيل مكان خارجي |
| POST | `/cache/clear` | Admin فقط؛ تنظيف النتائج القديمة |
| GET | `/health` | فحص صحة خدمة الـAPI |

## دليل الأدوية `/api/medicines`

| Method | Route | الوصف |
|---|---|---|
| GET | `/` | قائمة الأدوية مع الاستعلام والصفحات |
| GET | `/{id}` | دواء محدد |
| POST | `/` | إنشاء دواء؛ Admin فقط |

## التبرعات `/api/donations` — دور User

| Method | Route | الوصف |
|---|---|---|
| POST | `/offers` | تقديم عرض تبرع |
| GET | `/my/offers` | عروض المستخدم |
| POST | `/assistance-requests` | طلب مساعدة دوائية |
| GET | `/my/assistance-requests` | طلبات مساعدة المستخدم |

## المنظمة `/api/organization` — دور Organization

تشمل `/me` و`/me/dashboard` و`/me/profile`، حالة التحقق ورفع/تنزيل وثائقه، إدارة `/me/campaigns`، مراجعة `/me/donation-offers`، وإدارة `/me/assistance-requests`.

المسارات العامة `/api/organizations` تعرض المنظمات المعتمدة، تفاصيل منظمة، والحملات النشطة.

## الإدارة `/api/admin` — دور Admin

تشمل لوحة الإدارة، الصيدليات والمنظمات المعلقة، تحديث الموافقات، قراءة ومراجعة تحقق المنظمة، وتنزيل وثائق التحقق.

## المحادثة `/api/chat` — دور User

إدارة الجلسات عبر `/sessions`، قراءة جلسة، إرسال رسالة عبر `/sessions/{id}/messages` وإنهاء الجلسة عبر `/sessions/{id}/end`.

## الإشعارات `/api/notifications`

قراءة إشعارات الحساب وملخصها وعدد غير المقروء، تعليم إشعار واحد كمقروء أو تعليم الكل.

## الأخطاء

الأخطاء المركزية تستخدم `application/problem+json` وتتضمن `status` و`title` و`traceId`. لا تعرض استثناءات الخادم الداخلية في الإنتاج. أخطاء التحقق من FluentValidation تُرجع HTTP 400، وغياب/رفض المصادقة يرجع 401/403.

