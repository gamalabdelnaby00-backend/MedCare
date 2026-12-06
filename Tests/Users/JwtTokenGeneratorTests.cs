using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using MedCare.Domain.Users;
using MedCare.Infrastructure.Security;
using Microsoft.Extensions.Configuration;

namespace Tests.Users;

public class JwtTokenGeneratorTests
{
    private const string ValidKey =
        "MedCare_Test_Jwt_Key_Must_Be_At_Least_32_Bytes_Long";

    private static IConfiguration CreateConfiguration(
        string? key = null,
        string? issuer = "MedCare.Tests",
        string? audience = "MedCare.Client",
        int expirationMinutes = 30)
    {
        var settings = new Dictionary<string, string?>
        {
            ["Jwt:Key"] = key ?? ValidKey,
            ["Jwt:Issuer"] = issuer,
            ["Jwt:Audience"] = audience,
            ["Jwt:AccessTokenExpirationMinutes"] =
                expirationMinutes.ToString()
        };

        return new ConfigurationBuilder()
            .AddInMemoryCollection(settings)
            .Build();
    }

    private static User CreateUser()
    {
        return new User
        {
            Id = Guid.NewGuid(),
            UserName = "admin",
            FullName = "System Administrator"
        };
    }

    [Fact]
    public void GenerateToken_ShouldCreateValidJwt_WithExpectedClaims()
    {
        var user = CreateUser();

        var generator = new JwtTokenGenerator(CreateConfiguration());

        var result = generator.GenerateToken(
            user,
            new[] { "Admin", "Reception" },
            new[] { "Patients.View", "Appointments.View" });

        var handler = new JwtSecurityTokenHandler();
        var jwt = handler.ReadJwtToken(result.Token);

        Assert.Equal("MedCare.Tests", jwt.Issuer);
        Assert.Contains("MedCare.Client", jwt.Audiences);

        Assert.Contains(jwt.Claims, x =>
            x.Type == JwtRegisteredClaimNames.Sub &&
            x.Value == user.Id.ToString());

        Assert.Contains(jwt.Claims, x =>
            x.Type == JwtRegisteredClaimNames.UniqueName &&
            x.Value == user.UserName);

        Assert.Contains(jwt.Claims, x =>
            x.Value == user.FullName);

        Assert.Contains(jwt.Claims, x =>
            x.Value == "Admin");

        Assert.Contains(jwt.Claims, x =>
            x.Value == "Reception");

        Assert.Contains(jwt.Claims, x =>
            x.Type == "permission" &&
            x.Value == "Patients.View");

        Assert.Contains(jwt.Claims, x =>
            x.Type == "permission" &&
            x.Value == "Appointments.View");

        Assert.True(jwt.ValidTo > DateTime.UtcNow);
        Assert.InRange(Math.Abs((jwt.ValidTo - result.ExpiresAt).TotalSeconds),0,1);
    }

    [Fact]
    public void GenerateToken_ShouldThrow_WhenSigningKeyIsTooShort()
    {
        var generator = new JwtTokenGenerator(
            CreateConfiguration(key: "short-key"));

        Assert.Throws<InvalidOperationException>(() =>
            generator.GenerateToken(
                CreateUser(),
                Array.Empty<string>(),
                Array.Empty<string>()));
    }

    [Fact]
    public void GenerateToken_ShouldThrow_WhenIssuerIsMissing()
    {
        var generator = new JwtTokenGenerator(
            CreateConfiguration(issuer: null));

        Assert.Throws<InvalidOperationException>(() =>
            generator.GenerateToken(
                CreateUser(),
                Array.Empty<string>(),
                Array.Empty<string>()));
    }

    [Fact]
    public void GenerateToken_ShouldThrow_WhenAudienceIsMissing()
    {
        var generator = new JwtTokenGenerator(
            CreateConfiguration(audience: null));

        Assert.Throws<InvalidOperationException>(() =>
            generator.GenerateToken(
                CreateUser(),
                Array.Empty<string>(),
                Array.Empty<string>()));
    }

    [Fact]
    public void GenerateToken_ShouldThrow_WhenExpirationIsZeroOrNegative()
    {
        var generator = new JwtTokenGenerator(
            CreateConfiguration(expirationMinutes: 0));

        Assert.Throws<InvalidOperationException>(() =>
            generator.GenerateToken(
                CreateUser(),
                Array.Empty<string>(),
                Array.Empty<string>()));
    }
}
