using MedCare.Application.Clinics.DTOs;
using MedCare.Application.Clinics.Interfaces;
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

public class BranchAuthorizationIntegrationTests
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
        Mock<IBranchService> branchServiceMock)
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
                    services.RemoveAll<IBranchService>();
                    services.AddSingleton(branchServiceMock.Object);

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

    private static string GenerateToken(params string[] permissions)
    {
        var generator = new JwtTokenGenerator(CreateConfiguration());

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
    public async Task Create_ShouldReturnUnauthorized_WhenTokenIsMissing()
    {
        var serviceMock = new Mock<IBranchService>();

        using var factory = CreateFactory(serviceMock);
        using var client = factory.CreateClient();

        var response = await client.PostAsync(
            "/api/Branches",
            null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        serviceMock.Verify(
            x => x.CreateAsync(
                It.IsAny<CreateBranchDto>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Create_ShouldReturnForbidden_WhenPermissionIsMissing()
    {
        var serviceMock = new Mock<IBranchService>();

        using var factory = CreateFactory(serviceMock);
        using var client = factory.CreateClient();

        var token = GenerateToken("Branches.View");

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        var response = await client.PostAsync(
            "/api/Branches",
            new StringContent("{}", Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        serviceMock.Verify(
            x => x.CreateAsync(
                It.IsAny<CreateBranchDto>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Create_ShouldAllowAccess_WhenPermissionExists()
    {
        var serviceMock = new Mock<IBranchService>();

        var branchId = Guid.NewGuid();

        serviceMock
            .Setup(x => x.CreateAsync(
                It.IsAny<CreateBranchDto>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new BranchListDto
            {
                Id = branchId,
                ClinicId = Guid.NewGuid(),
                Name = "Test Branch",
                IsActive = true
            });

        using var factory = CreateFactory(serviceMock);
        using var client = factory.CreateClient();

        var token = GenerateToken("Branches.Create");

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        var response = await client.PostAsync(
            "/api/Branches",
            new StringContent("{}", Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        serviceMock.Verify(
            x => x.CreateAsync(
                It.IsAny<CreateBranchDto>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task GetById_ShouldAllowAnonymousAccess()
    {
        var serviceMock = new Mock<IBranchService>();

        var branchId = Guid.NewGuid();

        serviceMock
            .Setup(x => x.GetByIdAsync(
                branchId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((BranchListDto?)null);

        using var factory = CreateFactory(serviceMock);
        using var client = factory.CreateClient();

        var response = await client.GetAsync(
            $"/api/Branches/{branchId}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        serviceMock.Verify(
            x => x.GetByIdAsync(
                branchId,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
