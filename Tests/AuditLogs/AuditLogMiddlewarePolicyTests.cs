using MedCare.API.Middleware;
using Microsoft.AspNetCore.Http;

namespace Tests.AuditLogs;

public class AuditLogMiddlewarePolicyTests
{
    [Theory]
    [InlineData("POST", 201, true)]
    [InlineData("PUT", 200, true)]
    [InlineData("PATCH", 204, true)]
    [InlineData("DELETE", 204, true)]
    [InlineData("GET", 200, false)]
    [InlineData("POST", 400, false)]
    [InlineData("POST", 500, false)]
    public void ShouldAudit_ShouldFollowMutationAndSuccessPolicy(string method, int statusCode, bool expected)
    {
        var actual = AuditLogMiddleware.ShouldAudit(method, statusCode, new PathString("/api/Patients"));
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void ShouldAudit_ShouldExcludeAuditLogEndpoint()
    {
        var actual = AuditLogMiddleware.ShouldAudit("POST", 201, new PathString("/api/AuditLogs/export"));
        Assert.False(actual);
    }
}
