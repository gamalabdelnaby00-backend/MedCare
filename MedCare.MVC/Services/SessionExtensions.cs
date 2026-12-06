namespace MedCare.MVC.Services;

public static class SessionExtensions
{
    public static bool Can(this ISession session, string permission)
    {
        var rolesRaw = session.GetString("Roles");
        if (!string.IsNullOrWhiteSpace(rolesRaw))
        {
            var isAdmin = rolesRaw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                                  .Contains("Admin", StringComparer.OrdinalIgnoreCase);
            if (isAdmin) return true;
        }

        var raw = session.GetString("Permissions");
        if (string.IsNullOrWhiteSpace(raw)) return false;
        return raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                  .Contains(permission, StringComparer.OrdinalIgnoreCase);
    }
}
