using MedCare.Application.Appointments.Interfaces;
using MedCare.Domain.Users;
using MedCare.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Moq;
using System.Net;
using System.Net.Http.Headers;
using System.Text;

namespace Tests.Integration;

public class AppointmentAuthorizationIntegrationTests
{
    private const string JwtKey =
        "MedCare_Integration_Test_Key_Must_Be_At_Least_32_Bytes";

    private static IConfiguration CreateConfiguration()
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] =
                    "Server=(localdb)\\MSSQLLocalDB;Database=MedCare_Test;Trusted_Connection=True;TrustServerCertificate=True;",

                ["Jwt:Key"] = JwtKey,
                ["Jwt:Issuer"] = "MedCare.Tests",
                ["Jwt:Audience"] = "MedCare.Client",
                ["Jwt:AccessTokenExpirationMinutes"] = "30",

                ["BootstrapAdmin:Enabled"] = "false"
            })
            .Build();
    }

    private static WebApplicationFactory<Program> CreateFactory(Mock<IAppointmentService> appointmentServiceMock)
    {
        return new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration((_, configuration) =>
                {
                    configuration.AddConfiguration(CreateConfiguration());
                });

                builder.ConfigureTestServices(services =>
                {
                    services.RemoveAll<IAppointmentService>();
                    services.AddSingleton(appointmentServiceMock.Object);
                    services.PostConfigure<JwtBearerOptions>(
    JwtBearerDefaults.AuthenticationScheme,
    options =>
    {
        options.TokenValidationParameters =
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = "MedCare.Tests",

                ValidateAudience = true,
                ValidAudience = "MedCare.Client",

                ValidateLifetime = true,

                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes(JwtKey)),

                ClockSkew = TimeSpan.FromSeconds(30)
            };
    });
                });
            });
    }

    private static string GenerateToken(
        params string[] permissions)
    {
        var configuration = CreateConfiguration();

        var generator = new JwtTokenGenerator(configuration);

        var user = new User
        {
            Id = Guid.NewGuid(),
            UserName = "test-user",
            FullName = "Test User"
        };

        return generator.GenerateToken(
            user,
            Array.Empty<string>(),
            permissions).Token;
    }

    [Fact]
    public async Task GetById_ShouldReturnUnauthorized_WhenTokenIsMissing()
    {
        var serviceMock = new Mock<IAppointmentService>();

        using var factory = CreateFactory(serviceMock);
        using var client = factory.CreateClient();

        var response = await client.GetAsync(
            $"/api/Appointments/{Guid.NewGuid()}");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);

        serviceMock.Verify(
            x => x.GetByIdAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task GetById_ShouldReturnForbidden_WhenPermissionIsMissing()
    {
        var serviceMock = new Mock<IAppointmentService>();

        using var factory = CreateFactory(serviceMock);
        using var client = factory.CreateClient();

        var token = GenerateToken("Patients.View");

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        var response = await client.GetAsync(
            $"/api/Appointments/{Guid.NewGuid()}");

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);

        serviceMock.Verify(
            x => x.GetByIdAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task GetById_ShouldAllowAccess_WhenPermissionExists()
    {
        var serviceMock = new Mock<IAppointmentService>();

        using var factory = CreateFactory(serviceMock);
        using var client = factory.CreateClient();

        var appointmentId = Guid.NewGuid();

        var token = GenerateToken("Appointments.View");

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        var response = await client.GetAsync(
            $"/api/Appointments/{appointmentId}");

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);

        serviceMock.Verify(
            x => x.GetByIdAsync(
                appointmentId,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
