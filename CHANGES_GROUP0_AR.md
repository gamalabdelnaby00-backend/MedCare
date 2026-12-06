# المجموعة 0: ربط الموجود فعلاً

## ما تغيّر
1. **تسجيل الخدمات الخلفية** (كانت غير مسجّلة أصلاً):
   - `AppointmentReminderBackgroundService` في `MedCare.API/Program.cs`. يمنع التكرار عبر قاعدة البيانات (مفتاح = المستخدم + الحجز)، وليس في الذاكرة فقط. يُنشئ تذكيراً داخلياً لـ Admin/Reception.
   - `NotificationDeliveryWorker` + `INotificationChannelProvider` + ربط `NotificationProviders` في `MedCare.Infrastructure/DependencyInjection.cs`.
2. **حذف مكررات غير مستخدمة** (لم يكن أي كود أو اختبار يشير إليها):
   - `Infrastructure/Options/NotificationProviderOptions.cs`
   - `Infrastructure/Notifications/HttpNotificationChannelSender.cs`
   - `Application/Notifications/Interfaces/INotificationChannelSender.cs`
   - `INTEGRATION_SNIPPET.cs.txt` (أصبح مطبقاً بصيغة أخرى).
3. **تطبيق إعدادات الحجز** في `PublicPortalService` (كانت تُحفظ ولا يقرأها أحد):
   - `AllowOnlineBooking = false`: الـ availability والـ booking يرفضان برسالة واضحة.
   - `BookingAdvanceDays`: لا مواعيد متاحة بعد المدة، والحجز خارجها مرفوض. يتم التحقق قبل إنشاء أي ملف مريض.
   - `RequireReceptionConfirmation = false`: الحجز العام يُؤكَّد تلقائياً (إن فشل التأكيد يبقى Pending).
   - لو لا يوجد صف إعدادات: نفس قيم الـ Entity الافتراضية (مسموح، 30 يوماً، يحتاج تأكيد).
4. **appsettings.json (API):** أقسام `AppointmentReminders` و`NotificationProviders` (القنوات معطّلة).
5. اختباران جديدان لقراءة إعدادات الإشعارات: `Tests/Notifications/NotificationProviderOptionsTests.cs`.

## ما لم يتغيّر / ما لا يعمل بعد
- **لا إرسال SMS/WhatsApp فعلي:** لا شيء حالياً يُنشئ سجلات إرسال لهذه القنوات (النظام ينشئ إشعارات داخلية فقط). هذا في المجموعة 5.
- لتفعيل قناة لاحقاً: ضع `Endpoint` و`ApiKey` و`Sender` في User Secrets (ليس في الملف) و`Enabled=true`.
- لم تُكتب اختبارات لـ `PublicPortalService` لأن مشروع الاختبارات لا يحوي مزوّد قاعدة بيانات بالذاكرة.

## ما يجب أن تتحقق منه عندك
1. `dotnet build` ثم `dotnet test`. راقب اختبارات الـ Integration: الخدمتان الخلفيتان ستبدآن داخل بيئة الاختبار وقد تسجلان أخطاء اتصال بقاعدة بيانات غير موجودة (غير مُفسدة للاختبارات). إن سببت بطئاً أو فشلاً، اضبط `AppointmentReminders:Enabled=false` في إعدادات الاختبار.
2. شغّل الـ API وراقب الـ Console: يجب ألا تظهر أخطاء DI عند الإقلاع.
3. غيّر `AllowOnlineBooking` من شاشة الإعدادات ثم جرّب `GET api/public/availability` (يجب أن يرد 400 برسالة).
