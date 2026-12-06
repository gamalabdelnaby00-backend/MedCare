# MedCare.MVC

مشروع ASP.NET Core MVC مستقل يتصل بمشروع MedCare.API عبر HttpClient فقط. لا توجد Project References إلى Domain أو Application أو Infrastructure، ولا يوجد اتصال مباشر بقاعدة البيانات.

## التشغيل

1. افتح `MedCare.slnx` في Visual Studio 2026 / إصدار يدعم .NET 10.
2. اجعل `MedCare.API` و`MedCare.MVC` مشروعي Startup عند التشغيل المتعدد.
3. تأكد أن API تعمل على `https://localhost:7226/`. إذا كان المنفذ مختلفاً، عدّل `Api:BaseUrl` في `appsettings.json` الخاص بـ MVC.
4. شغّل API أولاً ثم MVC.
5. افتح MVC وسجّل الدخول ببيانات مستخدم موجودة في API.

## ما تم ربطه

- تسجيل الدخول عبر `POST api/auth/login`.
- حفظ JWT في ASP.NET Core Session على السيرفر، وليس في JavaScript أو LocalStorage.
- Dashboard عبر `GET api/reports/dashboard` و`GET api/appointments/branch/{branchId}`.
- الحجوزات عبر `GET api/appointments/branch/{branchId}`, `POST api/appointments`، وعمليات confirm/check-in/complete/cancel.
- المرضى للعرض عبر `GET api/patients`.
- التقارير عبر `GET api/reports/dashboard`.
- إعدادات العيادة عبر `GET/PUT api/clinics/{clinicId}/settings`.
- قائمة الفروع والأطباء والخدمات عبر الـ endpoints الموجودة في API.

## التصميم

تم بناء الواجهة باستخدام HTML وCSS وRazor، مع RTL والألوان والتخطيط الظاهر في الصور الأصلية المرفقة. لم تتم إضافة صور Stock أو صور مولدة أو صور بديلة. ملفات الصور الأصلية ليست مطلوبة لتشغيل الواجهة، ويمكن الاحتفاظ بها كمرجع تصميم خارجي.

## ملاحظات تكامل مهمة قبل اعتماد النسخة

1. لا يوجد في API الحالية Controller/Endpoint لإدارة Queue رغم وجود Repository في Application؛ لذلك شاشة قائمة الانتظار تعرض تنبيهاً صريحاً ولا تستخدم بيانات افتراضية.
2. الـ API الحالية لا توفر تحديث بيانات ملف العيادة (الاسم/اسم الطبيب/عنوان الفرع/الهاتف) كما يظهر في جزء من صورة الإعدادات؛ المتاح حالياً هو `ClinicSettings` فقط. لذلك هذه الحقول لم تُعرض كحقول حفظ وهمية.
3. الـ API لا تعرض Endpoint مستقل لإدارة المرضى في MVC؛ الشاشة الحالية تعرض القائمة فقط، أما الإضافة والتعديل فتحتاجان استكمال واجهات MVC على DTOs الموجودة.
4. DTO `AppointmentResponseDto` لا يحتوي اسم المريض أو هاتفه، لذلك صفحة الحجوزات تجلب قائمة المرضى الموجودة ثم تطابق PatientId. إذا كان حجم البيانات كبيراً، يفضّل إضافة DTO قراءة للحجوزات يتضمن ملخص المريض أو Endpoint بحث مناسب.
5. صلاحيات API ما زالت هي مصدر القرار النهائي. إخفاء عناصر الواجهة حسب الصلاحية لم يكتمل في هذه النسخة الأولية؛ ستظل API ترفض أي عملية غير مصرح بها.
6. يجب استخدام HTTPS في MVC وAPI. لا تنشر `appsettings` المحتوي على أسرار (لا توجد أسرار API في هذا المشروع). غيّر `Api:BaseUrl` إلى عنوان Staging عند النشر.

## ملاحظة بناء

بيئة إنشاء الملفات الحالية لا تحتوي على .NET SDK، لذلك لم أتمكن من تنفيذ `dotnet build` أو تشغيل اختبارات فعلية. افتح الحل في Visual Studio ونفّذ Build قبل اعتماد النسخة؛ أي أخطاء بناء تظهر أرسلها وسأعالجها على نفس الملفات.
