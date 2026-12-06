using MedCare.MVC.Models;
using MedCare.MVC.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace MedCare.MVC.Controllers;

/// <summary>Shared behaviour for all authenticated MVC screens: sign-in guard and uniform API error handling.</summary>
public abstract class MedCareController(MedCareApiClient client) : Controller
{
    protected MedCareApiClient Api { get; } = client;

    public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (HttpContext.Session.GetString("AccessToken") is null)
        {
            context.Result = RedirectToAction("Login", "Account");
            return;
        }
        var executed = await next();
        if (executed.Exception is null) return;
        switch (executed.Exception)
        {
            case ApiUnauthorizedException:
                HttpContext.Session.Clear();
                executed.ExceptionHandled = true;
                executed.Result = RedirectToAction("Login", "Account");
                break;
            case ApiRequestException ex:
                executed.ExceptionHandled = true;
                TempData["Error"] = ex.Message;
                executed.Result = BackOrHome();
                break;
            case HttpRequestException:
                executed.ExceptionHandled = true;
                TempData["Error"] = "تعذر الاتصال بالـ API.";
                executed.Result = BackOrHome();
                break;
        }
    }

    private IActionResult BackOrHome()
    {
        var referer = Request.Headers.Referer.ToString();
        if (Request.Method == HttpMethods.Post && Uri.TryCreate(referer, UriKind.Absolute, out var uri) && Url.IsLocalUrl(uri.PathAndQuery))
            return LocalRedirect(uri.PathAndQuery);
        return RedirectToAction("Index", "Dashboard");
    }

    protected async Task<T?> TryGetAsync<T>(string url, CancellationToken ct)
    {
        try { return await Api.GetOrThrowAsync<T>(url, ct); }
        catch (ApiRequestException) { return default; }
    }

    protected async Task<Guid> ClinicIdAsync(CancellationToken ct)
    {
        var clinics = await Api.GetAsync<List<ClinicDto>>("api/clinics", ct) ?? [];
        return clinics.FirstOrDefault()?.Id ?? Guid.Empty;
    }

    protected async Task<(List<BranchDto> Branches, Guid Selected)> LoadBranchesAsync(Guid? branchId, CancellationToken ct)
    {
        var clinicId = await ClinicIdAsync(ct);
        var branches = clinicId == Guid.Empty ? [] : await Api.GetAsync<List<BranchDto>>($"api/branches/clinic/{clinicId}", ct) ?? [];
        var selected = branchId ?? branches.FirstOrDefault(x => x.IsActive)?.Id ?? Guid.Empty;
        return (branches, selected);
    }

    protected IActionResult Done(string message, string action, object? routeValues = null, string? controller = null)
    {
        TempData["Success"] = message;
        return controller is null ? RedirectToAction(action, routeValues) : RedirectToAction(action, controller, routeValues);
    }
}
