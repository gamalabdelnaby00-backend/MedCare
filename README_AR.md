# MedCare – نظام إدارة العيادات

الحل الحالي Backend API مبني باستخدام .NET 10 وClean Architecture وEntity Framework Core وSQL Server، ويحتوي على مشاريع:

- `MedCare.Domain`: الكيانات وقواعد المجال.
- `MedCare.Application`: الخدمات والواجهات وDTOs.
- `MedCare.Infrastructure`: EF Core والمستودعات والتخزين والتكاملات.
- `MedCare.API`: REST API والمصادقة والصلاحيات.
- `Tests`: اختبارات xUnit.

## إعداد التشغيل

من مجلد الحل:

```powershell
dotnet restore .\MedCare.slnx
dotnet build .\MedCare.slnx
dotnet test .\Tests\Tests.csproj
```

يجب ضبط `ConnectionStrings:DefaultConnection` وJWT Key/Issuer/Audience من User Secrets أو Environment Variables. لا تضع كلمات المرور أو مفاتيح الدفع داخل ملفات المصدر.

## طرق الدفع

- Cash: يسجل مكتملًا عند استلامه في العيادة.
- InstaPay: يظل Pending حتى مراجعة التحويل واعتماده من موظف لديه `Payments.Confirm`.
- Bank Transfer: يظل Pending حتى المراجعة اليدوية.
- Visa وVodafone Cash: من خلال Paymob Hosted Checkout، ولا يتحول الدفع إلى Completed إلا بعد Webhook صحيح وموقّع.
- الاسترداد الإلكتروني يظل Pending حتى تنفيذ/التحقق من الاسترداد لدى المزود ثم اعتماد المرجع في MedCare.

تفاصيل إعداد Paymob وواجهات الدفع موجودة في `docs/FINAL-REPAIR-REPORT.md`.

## الحجز العام

- `GET /api/public/clinic`
- `GET /api/public/availability`
- `POST /api/public/bookings`

طلب الحجز العام محدود بخمس محاولات لكل IP في الدقيقة، ويجب نشر الـ API عبر HTTPS وضبط CORS على نطاق الواجهة الفعلي.

## قاعدة البيانات

توجد Migration جديدة لربط المرضى بالفروع، وMigration لإضافة مراجع Paymob. راجع SQL الناتج وخذ Backup واختبر على نسخة منفصلة قبل تحديث قاعدة البيانات الأساسية.

## ملاحظة التسليم

هذا أرشيف مصدر كامل للحل الموجود، وليس شهادة خلو من الأخطاء. لم يتم تشغيل Build/Tests أو تطبيق migrations أو تنفيذ معاملات Paymob sandbox في بيئة إعداد هذه النسخة لعدم توافر .NET SDK واتصال SQL Server وبيانات حساب Paymob. راجع التقرير النهائي قبل النشر.
