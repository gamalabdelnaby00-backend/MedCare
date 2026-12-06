# المجموعة 1: دورة الحجز (Appointment Lifecycle)

> **خطوة إلزامية قبل التشغيل: إنشاء Migration.** غيّرتُ الـ Model ولم أستطع تشغيل أدوات EF هنا، فلم أكتب الـ Migration بيدي (تجنباً لخطأ في الـ Snapshot). نفّذ:
>
> ```
> dotnet ef migrations add AppointmentLifecycle --project MedCare.Infrastructure --startup-project MedCare.API
> dotnet ef database update --project MedCare.Infrastructure --startup-project MedCare.API
> ```
> راجع الملف المُولَّد: يجب أن يحتوي على (1) جدول `AppointmentStatusHistories`، (2) عمود `ReferenceNumber` (nullable) في `Appointments` مع Index فريد مُرشَّح، (3) Sequence باسم `AppointmentReferenceSequence` يبدأ من 1001. إن ظهر شيء آخر فأرسله لي.

## ما أُضيف
| الميزة | التفاصيل |
|---|---|
| **سجل حالات الحجز** | كيان `AppointmentStatusHistory`: الإجراء، الحالة السابقة/الجديدة، الموعد السابق/الجديد، السبب، **من** (الاسم والمعرّف) و**متى**. يُسجَّل تلقائياً عند: الإنشاء، التأكيد، الوصول، بدء الكشف، الإنهاء، الإلغاء، الرفض، عدم الحضور، إعادة الجدولة. |
| **إعادة الجدولة** | `PUT api/appointments/{id}/reschedule` (صلاحية جديدة `Appointments.Reschedule`). للحجوزات Pending/Confirmed فقط. السبب إلزامي. تُعاد نفس قواعد الجدول (يوم العمل، الإجازات، الساعات، الاستراحات، شبكة المواعيد) عبر دالة `ValidateSlotAsync` المستخرجة من `CreateAsync` بدون تغيير سلوكها، مع فحص التعارض **مع استثناء الحجز نفسه** داخل Transaction وبنفس الأقفال. |
| **رفض بسبب** | `PUT api/appointments/{id}/reject` يقبل Body اختيارياً `{ "reason": "..." }`. بدون Body يعمل كالسابق (توافق مع الاختبارات). الواجهة تُلزم السبب. |
| **بدء الكشف (InProgress)** | `PUT api/appointments/{id}/start` (صلاحية جديدة `Appointments.Start`): CheckedIn ← InProgress، وتذكرة الـ Queue تنتقل لـ InProgress في نفس الحفظ. كانت الحالة معرّفة ولا يضبطها أي كود. |
| **إنهاء الكشف** | `Complete` يقبل CheckedIn أو InProgress. إنهاء تذكرة الـ Queue (من شاشة الانتظار) صار يُنهي الحجز ويقفل التذكرة معاً (عبر `IAppointmentService`). إنشاء الزيارة الطبية صار يقبل InProgress أيضاً. |
| **رقم مرجعي** | `ReferenceNumber` من Sequence (MC-1001...). الحجوزات القديمة بلا رقم وتعرض رمزاً مختصراً بديلاً. |
| **سجل الحجز** | `GET api/appointments/{id}/history` (صلاحية `Appointments.View`) مع نفس عزل الفروع. |
| **MVC** | شاشة الحجوزات: أزرار بدء الكشف، لم يحضر (بعد انتهاء الموعد)، رفض/إلغاء بسبب (صفحة سبب)، إعادة جدولة، وسجل الحجز. الأرقام المرجعية تظهر في الحجوزات والمرضى والفواتير. |

## ملفات جديدة
`Domain/Appointments/AppointmentStatusHistory.cs`، `Application/Common/Interfaces/ICurrentUserService.cs`، `Infrastructure/Security/CurrentUserService.cs`، 3 DTOs (`RescheduleAppointmentDto`, `RejectAppointmentDto`, `AppointmentStatusHistoryDto`)، `Tests/Appointments/AppointmentRescheduleAndHistoryTests.cs`، وفي MVC: `_Op/Reason/Reschedule/History.cshtml`.

## ملفات معدّلة
`Appointment.cs`، `MedCareDbContext.cs`، `AppointmentService.cs` + واجهته، `IAppointmentRepository` + `AppointmentRepository` (3 دوال جديدة بأسماء جديدة حتى لا تنكسر إعدادات Moq الحالية)، `AppointmentsController`، `MedicalRecordService` (حارس الزيارة)، `QueueService` (يعتمد الآن على `IAppointmentService`)، `AdminAccountInitializer` (صلاحيتان)، `DependencyInjection` (CurrentUserService)، `AppointmentResponseDto`، واختبار `QueueServiceTests` (كان فارغاً).

## اختبارات
- أُضيف 34 اختباراً (حوالي 48 حالة بعد توسيع [Theory]) لإعادة الجدولة والرفض والسجل وInProgress والـ Queue.
- **أصلحتُ اختبارين قديمين كانا سينهاران بمرور الزمن**: كانا يستخدمان `2026-12-01` ثابتاً، وقاعدة «الموعد في المستقبل» جعلتهما يفشلان بعد ذلك التاريخ. استبدلتُه بتاريخ نسبي (`اليوم + 14`). لم أغيّر ما يُختبر.
- **لم أشغّل أي اختبار** (لا يوجد .NET SDK هنا).

## ملاحظات تحتاج انتباهك
1. **احتمال خطأ توقيت في عدم الحضور:** `MarkNoShowAsync` يقارن `EndAt` (توقيت محلي مخزَّن) مع `DateTime.UtcNow`. بتوقيت مصر (UTC+2) لا يُسمح بتسجيل عدم الحضور إلا بعد ساعتين من انتهاء الموعد. لم أغيّره لأن اختبارات الدورة الحالية تعتمد عليه، وأقترح معالجته مع قرار موحّد للتوقيت.
2. السبب عند الرفض يُحفظ أيضاً في `CancellationReason` ليظهر في الشاشات الحالية، والمصدر الرسمي هو سجل الحالات.
3. لا إشعار للمريض بعد (الإشعارات داخلية للموظفين فقط). هذا في المجموعة 5.
4. لم تُنفَّذ بعد: المواعيد المتأخرة تلقائياً، وقائمة الانتظار للمرضى بدون موعد (Waitlist)، ورسالة تأكيد المرجع في الحجز العام (حقل `ReferenceNumber` متاح الآن في استجابة الحجز العادي، ويحتاج إضافته لاستجابة الـ Public Portal).
