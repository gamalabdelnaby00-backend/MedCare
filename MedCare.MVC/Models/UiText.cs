using System.Globalization;

namespace MedCare.MVC.Models;

/// <summary>Arabic display text for API enum values (the API serialises enums as numbers).</summary>
public static class UiText
{
    private static readonly CultureInfo Ar = new("ar-EG");
    public static string Date(DateTime d) => d.ToString("dd MMM yyyy", Ar);
    public static string DateTimeText(DateTime d) => d.ToString("dd MMM yyyy - hh:mm tt", Ar);
    public static string Money(decimal v) => v.ToString("N2", CultureInfo.InvariantCulture) + " ج.م";
    public static string Gender(int g) => g switch { 1 => "ذكر", 2 => "أنثى", _ => "—" };
    public static string Appointment(int s) => s switch { 1 => "بانتظار التأكيد", 2 => "مؤكد", 3 => "تم الوصول", 4 => "داخل الكشف", 5 => "مكتمل", 6 => "ملغي", 7 => "مرفوض", 8 => "لم يحضر", _ => "غير معروف" };
    public static string Invoice(int s) => s switch { 1 => "غير مدفوعة", 2 => "مدفوعة جزئياً", 3 => "مدفوعة", 4 => "ملغاة", _ => "—" };
    public static string InvoiceClass(int s) => s switch { 1 => "status-1", 2 => "status-4", 3 => "status-5", _ => "status-6" };
    public static string Method(int m) => m switch { 1 => "نقداً", 2 => "بطاقة", 3 => "تحويل بنكي", 4 => "إنستاباي", 5 => "محفظة", 6 => "أونلاين", 7 => "فيزا", 8 => "فودافون كاش", _ => "—" };
    public static string Payment(int s) => s switch { 1 => "معلّقة", 2 => "مكتملة", 3 => "فاشلة", 4 => "مستردة جزئياً", 5 => "مستردة", _ => "—" };
    public static string PaymentClass(int s) => s switch { 1 => "status-1", 2 => "status-5", 3 => "status-6", _ => "status-4" };
    public static string Refund(int s) => s switch { 1 => "قيد التنفيذ", 2 => "مكتمل", 3 => "فشل", 4 => "ملغي", _ => "—" };
    public static string Lab(int s) => s switch { 1 => "بانتظار", 2 => "قيد التنفيذ", 3 => "مكتمل", 4 => "ملغي", _ => "—" };
    public static string LabClass(int s) => s switch { 1 => "status-1", 2 => "status-4", 3 => "status-5", _ => "status-6" };
    public static string Queue(int s) => s switch { 1 => "ينتظر", 2 => "تم الاستدعاء", 3 => "داخل الكشف", 4 => "اكتمل", 5 => "تم التخطي", 6 => "ملغي", _ => "—" };
    public static string QueueClass(int s) => s switch { 1 => "status-1", 2 => "status-2", 3 => "status-4", 4 => "status-5", _ => "status-6" };
    public static string Day(int d) => d switch { 0 => "الأحد", 1 => "الاثنين", 2 => "الثلاثاء", 3 => "الأربعاء", 4 => "الخميس", 5 => "الجمعة", 6 => "السبت", _ => "—" };
    public static string ExceptionType(int t) => t switch { 1 => "إجازة", 2 => "تعديل مواعيد", _ => "—" };
    public static string Time(TimeOnly t) => t.ToString("HH:mm");
    public static string FileSize(long bytes) => bytes switch { < 1024 => $"{bytes} B", < 1024 * 1024 => $"{bytes / 1024.0:N1} KB", _ => $"{bytes / 1024.0 / 1024.0:N1} MB" };
    /// <summary>Stored reference (MC-1001). Appointments created before it existed fall back to a short id.</summary>
    public static string Ref(AppointmentDto a) => a.ReferenceNumber ?? "MC-" + Short(a.Id);
    public static string HistoryAction(string action) => action switch { "Created" => "إنشاء الحجز", "Confirmed" => "تأكيد", "Rescheduled" => "إعادة جدولة", "Rejected" => "رفض", "Cancelled" => "إلغاء", "CheckedIn" => "تسجيل الوصول", "ConsultationStarted" => "بدء الكشف", "Completed" => "إنهاء الكشف", "NoShow" => "عدم حضور", _ => action };
    public static string FollowUp(int s) => s switch { 1 => "مفتوحة", 2 => "تم الحجز", 3 => "اكتملت", 4 => "ملغاة", _ => "—" };
    public static string FollowUpClass(int s) => s switch { 1 => "status-1", 2 => "status-4", 3 => "status-5", _ => "status-6" };
    public static string PriceRule(int type, decimal value) => type switch { 1 => "مجاني", 2 => "سعر ثابت " + Money(value), 3 => "خصم " + value.ToString("0.##", CultureInfo.InvariantCulture) + "%", _ => "—" };
    public static string DateText(DateOnly d) => d.ToString("dd MMM yyyy", Ar);
    public static string Short(Guid id) => id.ToString("N")[..6].ToUpperInvariant();
}
