using System.Net;
using System.Net.Http.Json;
using MedCare.Application.Users.DTOs;
using MedCare.Application.Users.Interfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;

namespace Tests.Integration;

public class AuthApiIntegrationTests
{
    private static WebApplicationFactory<Program> CreateFactory(
        Mock<IAuthService> authServiceMock)
    {
        return new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration((_, configuration) =>
                {
                    configuration.AddInMemoryCollection(
                        new Dictionary<string, string?>
                        {
                            ["ConnectionStrings:DefaultConnection"] =
                                "Server=(localdb)\\MSSQLLocalDB;Database=MedCare_Test;Trusted_Connection=True;TrustServerCertificate=True;",

                            ["Jwt:Key"] =
                                "MedCare_Integration_Test_Key_Must_Be_At_Least_32_Bytes",

                            ["Jwt:Issuer"] = "MedCare.Tests",
                            ["Jwt:Audience"] = "MedCare.Client",
                            ["BootstrapAdmin:Enabled"] = "false"
                        });
                });

                builder.ConfigureTestServices(services =>
                {
                    services.RemoveAll<IAuthService>();
                    services.AddSingleton(authServiceMock.Object);
                });
            });
    }

    [Fact]
    public async Task Login_ShouldReturnUnauthorized_WhenCredentialsAreInvalid()
    {
        var authServiceMock = new Mock<IAuthService>();

        authServiceMock
            .Setup(x => x.LoginAsync(
                It.IsAny<LoginRequestDto>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((LoginResponseDto?)null);

        using var factory = CreateFactory(authServiceMock);
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/Auth/login",
            new LoginRequestDto
            {
                UserName = "admin",
                Password = "wrong-password"
            });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        authServiceMock.Verify(x => x.LoginAsync(
            It.IsAny<LoginRequestDto>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Login_ShouldReturnOk_WhenCredentialsAreValid()
    {
        var authServiceMock = new Mock<IAuthService>();

        var expectedResponse = new LoginResponseDto
        {
            UserId = Guid.NewGuid(),
            UserName = "admin",
            FullName = "System Administrator",
            AccessToken = "test-access-token",
            ExpiresAt = DateTime.UtcNow.AddMinutes(30),
            Roles = new[] { "Admin" },
            Permissions = new[] { "Patients.View", "Appointments.View" }
        };

        authServiceMock
            .Setup(x => x.LoginAsync(
                It.IsAny<LoginRequestDto>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedResponse);

        using var factory = CreateFactory(authServiceMock);
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/Auth/login",
            new LoginRequestDto
            {
                UserName = "admin",
                Password = "correct-password"
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<LoginResponseDto>();

        Assert.NotNull(result);
        Assert.Equal(expectedResponse.UserId, result.UserId);
        Assert.Equal(expectedResponse.UserName, result.UserName);
        Assert.Equal(expectedResponse.AccessToken, result.AccessToken);
        Assert.Contains("Admin", result.Roles);
        Assert.Contains("Patients.View", result.Permissions);

        authServiceMock.Verify(x => x.LoginAsync(
            It.IsAny<LoginRequestDto>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }
}
