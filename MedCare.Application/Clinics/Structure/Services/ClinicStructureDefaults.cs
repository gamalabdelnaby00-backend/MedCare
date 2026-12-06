namespace MedCare.Application.Clinics.Structure.Services;

/// <summary>
/// Optional starter list of common departments and specialties. It is only used when an administrator asks to
/// add them (the screen button); nothing is created automatically and existing names are never duplicated.
/// </summary>
internal static class ClinicStructureDefaults
{
    public static readonly IReadOnlyList<(string Department, string[] Specialties)> Items =
    [
        ("الباطنة", ["الباطنة العامة", "القلب والأوعية الدموية", "الجهاز الهضمي والكبد", "الصدر", "الغدد الصماء والسكر", "الكلى", "الأمراض الروماتيزمية"]),
        ("الجراحة", ["الجراحة العامة", "جراحة العظام", "جراحة المسالك البولية", "جراحة التجميل", "جراحة المخ والأعصاب"]),
        ("النساء والتوليد", ["النساء والتوليد"]),
        ("الأطفال", ["طب الأطفال", "حديثي الولادة"]),
        ("العيون", ["طب وجراحة العيون"]),
        ("الأنف والأذن والحنجرة", ["الأنف والأذن والحنجرة"]),
        ("الجلدية", ["الأمراض الجلدية والتناسلية"]),
        ("الأسنان", ["طب الأسنان"]),
        ("الأعصاب والنفسية", ["المخ والأعصاب", "الطب النفسي"]),
        ("العلاج الطبيعي والتغذية", ["العلاج الطبيعي والتأهيل", "التغذية العلاجية"])
    ];
}
