using MedCare.Application.Patients.DTOs;
using MedCare.Application.Patients.Interfaces;
using MedCare.Domain.Users;
using MedCare.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;
using Moq;
using System.Net;
using System.Net.Http.Headers;
using System.Text;

namespace Tests.Integration;

public class PatientsAuthorizationIntegrationTests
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

    private static WebApplicationFactory<Program> CreateFactory(
        Mock<IPatientService> patientServiceMock)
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
                    services.RemoveAll<IPatientService>();
                    services.AddSingleton(patientServiceMock.Object);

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
        var serviceMock = new Mock<IPatientService>();

        using var factory = CreateFactory(serviceMock);
        using var client = factory.CreateClient();

        var patientId = Guid.NewGuid();

        var response = await client.GetAsync(
            $"/api/Patients/{patientId}");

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
        var serviceMock = new Mock<IPatientService>();

        using var factory = CreateFactory(serviceMock);
        using var client = factory.CreateClient();

        var patientId = Guid.NewGuid();

        var token = GenerateToken("Appointments.View");

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        var response = await client.GetAsync(
            $"/api/Patients/{patientId}");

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
        var serviceMock = new Mock<IPatientService>();

        using var factory = CreateFactory(serviceMock);
        using var client = factory.CreateClient();

        var patientId = Guid.NewGuid();

        var token = GenerateToken("Patients.View");

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        var response = await client.GetAsync(
            $"/api/Patients/{patientId}");

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);

        serviceMock.Verify(
            x => x.GetByIdAsync(
                patientId,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Create_ShouldReturnUnauthorized_WhenTokenIsMissing()
    {
        var serviceMock = new Mock<IPatientService>();

        using var factory = CreateFactory(serviceMock);
        using var client = factory.CreateClient();

        var response = await client.PostAsync(
            "/api/Patients",
            null);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task Create_ShouldReturnForbidden_WhenPermissionIsMissing()
    {
        var serviceMock = new Mock<IPatientService>();

        using var factory = CreateFactory(serviceMock);
        using var client = factory.CreateClient();

        var token = GenerateToken("Patients.View");

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        var response = await client.PostAsync(
            "/api/Patients",
            null);

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    [Fact]
    public async Task Create_ShouldPassAuthorization_WhenPermissionExists()
    {
        var serviceMock = new Mock<IPatientService>();

        var patientId = Guid.NewGuid();

        serviceMock
            .Setup(x => x.CreateAsync(
                It.IsAny<CreatePatientDto>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PatientDetailsDto
            {
                Id = patientId,
                PatientNumber = 1001,
                FullName = "Test Patient",
                PhoneNumber = "01000000000",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            });

        using var factory = CreateFactory(serviceMock);
        using var client = factory.CreateClient();

        var token = GenerateToken("Patients.Create");

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        var content = new StringContent(
            "{}",
            Encoding.UTF8,
            "application/json");

        var response = await client.PostAsync(
            "/api/Patients",
            content);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        serviceMock.Verify(
            x => x.CreateAsync(
                It.IsAny<CreatePatientDto>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
