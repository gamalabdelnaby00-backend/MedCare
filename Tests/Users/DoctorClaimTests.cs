using System.IdentityModel.Tokens.Jwt;
using MedCare.Domain.Users;
using MedCare.Infrastructure.Security;
using Microsoft.Extensions.Configuration;

namespace Tests.Users;

public class DoctorClaimTests
{
    private static JwtTokenGenerator CreateGenerator()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "MedCare_Test_Jwt_Key_Must_Be_At_Least_32_Bytes_Long",
                ["Jwt:Issuer"] = "MedCare.Tests",
                ["Jwt:Audience"] = "MedCare.Client",
                ["Jwt:AccessTokenExpirationMinutes"] = "30"
            })
            .Build();

        return new JwtTokenGenerator(configuration);
    }

    [Fact]
    public void GenerateToken_ForDoctorAccount_IncludesTheDoctorIdClaim()
    {
        var doctorId = Guid.NewGuid();
        var user = new User { Id = Guid.NewGuid(), UserName = "doc", FullName = "Doc", DoctorId = doctorId };

        var result = CreateGenerator().GenerateToken(user, new[] { "Doctor" }, new[] { "DoctorWorkspace.View" });

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(result.Token);
        Assert.Contains(jwt.Claims, x => x.Type == "doctor_id" && x.Value == doctorId.ToString());
    }

    [Fact]
    public void GenerateToken_ForNonDoctorAccount_HasNoDoctorIdClaim()
    {
        var user = new User { Id = Guid.NewGuid(), UserName = "reception", FullName = "Reception" };

        var result = CreateGenerator().GenerateToken(user, new[] { "Reception" }, new[] { "Appointments.View" });

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(result.Token);
        Assert.DoesNotContain(jwt.Claims, x => x.Type == "doctor_id");
    }
}
