using System.Security.Claims;
using MedCare.API.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace Tests.Authorization;

public class PermissionAuthorizationTests
{
    private const string PermissionClaimType = "permission";

    private readonly PermissionPolicyProvider _provider;

    public PermissionAuthorizationTests()
    {
        _provider = new PermissionPolicyProvider(
            Options.Create(new AuthorizationOptions()));
    }

    // Policy configuration tests

    [Fact]
    public async Task GetPolicyAsync_ShouldRequireAuthenticatedUser()
    {
        var policy = await _provider.GetPolicyAsync("Patients.View");

        Assert.NotNull(policy);

        Assert.Contains(
            policy.Requirements,
            requirement => requirement is DenyAnonymousAuthorizationRequirement);
    }

    [Fact]
    public async Task GetPolicyAsync_ShouldRequirePermissionOrAdminRole()
    {
        var policy = await _provider.GetPolicyAsync("Patients.View");

        Assert.NotNull(policy);
        Assert.Contains(policy.Requirements, requirement => requirement is AssertionRequirement);
    }

    [Fact]
    public async Task GetPolicyAsync_ShouldUseRequestedPermission()
    {
        var normalUser = CreateUser("Patients.Create");

        var result = await AuthorizeAsync(normalUser, "Patients.Create");
        Assert.True(result.Succeeded);

        var missingPermissionResult = await AuthorizeAsync(normalUser, "Patients.View");
        Assert.False(missingPermissionResult.Succeeded);
    }

    [Fact]
    public async Task GetDefaultPolicyAsync_ShouldRequireAuthenticatedUser()
    {
        var policy = await _provider.GetDefaultPolicyAsync();

        Assert.Contains(
            policy.Requirements,
            requirement => requirement is DenyAnonymousAuthorizationRequirement);
    }

    // Actual authorization tests

    [Fact]
    public async Task AuthorizeAsync_ShouldSucceed_WhenUserHasRequiredPermission()
    {
        var user = CreateUser(
            "Patients.View");

        var result = await AuthorizeAsync(user, "Patients.View");

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task AuthorizeAsync_ShouldFail_WhenUserDoesNotHaveRequiredPermission()
    {
        var user = CreateUser(
            "Patients.Create");

        var result = await AuthorizeAsync(user, "Patients.View");

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task AuthorizeAsync_ShouldSucceedForAdmin_WhenPermissionIsNewOrNotAssigned()
    {
        var user = new ClaimsPrincipal(
            new ClaimsIdentity(
                new[] { new Claim(ClaimTypes.Role, "Admin") },
                authenticationType: "TestAuthentication"));

        var result = await AuthorizeAsync(user, "NewModule.NewPermission");

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task AuthorizeAsync_ShouldFail_WhenUserHasSimilarButDifferentPermission()
    {
        var user = CreateUser(
            "Patients.ViewAll");

        var result = await AuthorizeAsync(user, "Patients.View");

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task AuthorizeAsync_ShouldFail_WhenUserIsNotAuthenticated()
    {
        var user = new ClaimsPrincipal(
            new ClaimsIdentity(new[]
            {
                new Claim(PermissionClaimType, "Patients.View")
            }));

        var result = await AuthorizeAsync(user, "Patients.View");

        Assert.False(result.Succeeded);
    }

    // Test helpers

    private static ClaimsPrincipal CreateUser(params string[] permissions)
    {
        var claims = permissions.Select(permission =>
            new Claim(PermissionClaimType, permission));

        var identity = new ClaimsIdentity(
            claims,
            authenticationType: "TestAuthentication");

        return new ClaimsPrincipal(identity);
    }

    private static async Task<AuthorizationResult> AuthorizeAsync(
        ClaimsPrincipal user,
        string permission)
    {
        var services = new ServiceCollection();

        services.AddLogging();

        services.AddSingleton<IAuthorizationPolicyProvider>(
            new PermissionPolicyProvider(
                Options.Create(new AuthorizationOptions())));

        services.AddAuthorization();

        using var serviceProvider = services.BuildServiceProvider();

        var authorizationService =
            serviceProvider.GetRequiredService<IAuthorizationService>();

        return await authorizationService.AuthorizeAsync(
            user,
            resource: null,
            policyName: permission);
    }
}
