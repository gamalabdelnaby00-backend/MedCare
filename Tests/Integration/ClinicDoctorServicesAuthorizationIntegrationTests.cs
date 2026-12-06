using MedCare.Application.Clinics.DTOs;
using MedCare.Application.Clinics.Interfaces;
using MedCare.Application.Doctors.DTOs;
using MedCare.Application.Doctors.Interfaces;
using MedCare.Application.Services.DTOs;
using MedCare.Application.Services.Interfaces;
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

public class ClinicDoctorServicesAuthorizationIntegrationTests
{
    private const string JwtKey =
        "MedCare_Integration_Test_Key_Must_Be_At_Least_32_Bytes";

    public static IEnumerable<object[]> CreateEndpoints =>
        new[]
        {
            new object[] { "/api/Clinics", "Clinics.Create" },
            new object[] { "/api/Doctors", "Doctors.Create" },
            new object[] { "/api/ClinicServices", "Services.Manage" },
            new object[] { "/api/BranchServices", "Services.Manage" }
        };

    public static IEnumerable<object[]> PublicGetEndpoints =>
        new[]
        {
            new object[] { "/api/Clinics" },
            new object[] { "/api/Doctors" },
            new object[] { "/api/ClinicServices" },
            new object[] { $"/api/BranchServices/branch/{Guid.NewGuid()}" }
        };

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
        Mock<IClinicService> clinicMock,
        Mock<IDoctorService> doctorMock,
        Mock<IClinicCatalogService> clinicCatalogMock,
        Mock<IBranchServiceCatalog> branchCatalogMock)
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
                    services.RemoveAll<IClinicService>();
                    services.RemoveAll<IDoctorService>();
                    services.RemoveAll<IClinicCatalogService>();
                    services.RemoveAll<IBranchServiceCatalog>();

                    services.AddSingleton(clinicMock.Object);
                    services.AddSingleton(doctorMock.Object);
                    services.AddSingleton(clinicCatalogMock.Object);
                    services.AddSingleton(branchCatalogMock.Object);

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
                                    IssuerSigningKey =
                                        new SymmetricSecurityKey(
                                            Encoding.UTF8.GetBytes(JwtKey)),

                                    ClockSkew = TimeSpan.FromSeconds(30)
                                };
                        });
                });
            });
    }

    private static string GenerateToken(params string[] permissions)
    {
        var generator = new JwtTokenGenerator(CreateConfiguration());

        var user = new User
        {
            Id = Guid.NewGuid(),
            UserName = "integration-test",
            FullName = "Integration Test"
        };

        return generator.GenerateToken(
            user,
            Array.Empty<string>(),
            permissions).Token;
    }

    private static (
        Mock<IClinicService> Clinic,
        Mock<IDoctorService> Doctor,
        Mock<IClinicCatalogService> ClinicCatalog,
        Mock<IBranchServiceCatalog> BranchCatalog) CreateMocks()
    {
        var clinic = new Mock<IClinicService>();
        var doctor = new Mock<IDoctorService>();
        var clinicCatalog = new Mock<IClinicCatalogService>();
        var branchCatalog = new Mock<IBranchServiceCatalog>();

        clinic
            .Setup(x => x.CreateAsync(
                It.IsAny<CreateClinicDto>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ClinicListDto
            {
                Id = Guid.NewGuid(),
                Name = "Test Clinic",
                IsActive = true
            });

        doctor
            .Setup(x => x.CreateAsync(
                It.IsAny<CreateDoctorDto>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DoctorListDto
            {
                Id = Guid.NewGuid(),
                FullName = "Test Doctor",
                IsActive = true
            });

        clinicCatalog
            .Setup(x => x.CreateAsync(
                It.IsAny<CreateClinicServiceDto>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ClinicServiceListDto
            {
                Id = Guid.NewGuid(),
                Name = "Test Service",
                DefaultDurationMinutes = 30,
                IsActive = true
            });

        branchCatalog
            .Setup(x => x.CreateAsync(
                It.IsAny<CreateBranchServiceDto>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new BranchServiceListDto
            {
                Id = Guid.NewGuid(),
                BranchId = Guid.NewGuid(),
                BranchName = "Test Branch",
                ClinicServiceId = Guid.NewGuid(),
                ServiceName = "Test Service",
                Price = 100,
                DurationMinutes = 30,
                IsActive = true
            });

        return (clinic, doctor, clinicCatalog, branchCatalog);
    }

    [Theory]
    [MemberData(nameof(CreateEndpoints))]
    public async Task Create_ShouldReturnUnauthorized_WhenTokenIsMissing(
        string endpoint,
        string permission)
    {
        var mocks = CreateMocks();

        using var factory = CreateFactory(
            mocks.Clinic,
            mocks.Doctor,
            mocks.ClinicCatalog,
            mocks.BranchCatalog);

        using var client = factory.CreateClient();

        var response = await client.PostAsync(
            endpoint,
            new StringContent("{}", Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(CreateEndpoints))]
    public async Task Create_ShouldReturnForbidden_WhenPermissionIsMissing(
        string endpoint,
        string permission)
    {
        var mocks = CreateMocks();

        using var factory = CreateFactory(
            mocks.Clinic,
            mocks.Doctor,
            mocks.ClinicCatalog,
            mocks.BranchCatalog);

        using var client = factory.CreateClient();

        var token = GenerateToken("Patients.View");

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        var response = await client.PostAsync(
            endpoint,
            new StringContent("{}", Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(CreateEndpoints))]
    public async Task Create_ShouldReturnCreated_WhenPermissionExists(
        string endpoint,
        string permission)
    {
        var mocks = CreateMocks();

        using var factory = CreateFactory(
            mocks.Clinic,
            mocks.Doctor,
            mocks.ClinicCatalog,
            mocks.BranchCatalog);

        using var client = factory.CreateClient();

        var token = GenerateToken(permission);

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        var response = await client.PostAsync(
            endpoint,
            new StringContent("{}", Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }
    [Theory]
    [MemberData(nameof(PublicGetEndpoints))]
    public async Task Get_ShouldAllowAnonymousAccess(string endpoint)
    {
        var mocks = CreateMocks();

        using var factory = CreateFactory(
            mocks.Clinic,
            mocks.Doctor,
            mocks.ClinicCatalog,
            mocks.BranchCatalog);

        using var client = factory.CreateClient();

        var response = await client.GetAsync(endpoint);

        Assert.True(
            response.StatusCode == HttpStatusCode.OK ||
            response.StatusCode == HttpStatusCode.NoContent,
            $"Expected 200 OK or 204 NoContent, but received {(int)response.StatusCode}.");
    }
}
