using MedCare.MVC.Models;
using MedCare.MVC.Services;
using Microsoft.AspNetCore.Mvc;

namespace MedCare.MVC.Controllers;
public sealed class AccountController(MedCareApiClient api) : Controller
{
    [HttpGet] public IActionResult Login() => HttpContext.Session.GetString("AccessToken") is null ? View() : RedirectToAction("Index", "Dashboard");
    [HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> Login(LoginRequest model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(model);
        try
        {
            var result = await api.LoginAsync(model, ct);
            if (result is null) { ModelState.AddModelError(string.Empty, "اسم المستخدم أو كلمة المرور غير صحيحة."); return View(model); }
            HttpContext.Session.SetString("AccessToken", result.AccessToken);
            HttpContext.Session.SetString("FullName", result.FullName);
            HttpContext.Session.SetString("UserName", result.UserName);
            HttpContext.Session.SetString("Roles", string.Join(',', result.Roles));
            HttpContext.Session.SetString("Permissions", string.Join(',', result.Permissions));
            HttpContext.Session.SetString("TokenExpiresAt", result.ExpiresAt.ToString("O"));
            HttpContext.Session.SetString("DoctorId", result.DoctorId?.ToString() ?? "");
            // Doctor accounts land on their own workspace instead of the reception dashboard.
            if (result.DoctorId is not null && result.Permissions.Contains("DoctorWorkspace.View"))
                return RedirectToAction("Index", "Doctor");
            return RedirectToAction("Index", "Dashboard");
        }
        catch (HttpRequestException) { ModelState.AddModelError(string.Empty, "تعذر الاتصال بخدمة MedCare API. تأكد من تشغيلها."); return View(model); }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            ModelState.AddModelError(string.Empty, "استغرق تسجيل الدخول وقتًا أطول من المتوقع. تحقق من اتصال قاعدة البيانات وحاول مرة أخرى.");
            return View(model);
        }
    }
    [HttpPost, ValidateAntiForgeryToken] public IActionResult Logout() { HttpContext.Session.Clear(); return RedirectToAction(nameof(Login)); }
}
