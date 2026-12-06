
using MedCare.Infrastructure.Data;
using MedCare.Infrastructure.Repositories;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Tests.Integration;

public class AppointmentIntegrationTests
{
    private static string GetTestConnectionString()
    {
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets("3fdb9e59-4ba9-4b36-8f80-2ee2d923e93a")
            .Build();

        var connectionString =
    configuration["ConnectionStrings:TestConnection"];

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Test database connection string was not found in User Secrets.");
        }

        var builder = new SqlConnectionStringBuilder(connectionString);

        if (!string.Equals(
                builder.InitialCatalog,
                "DB_MedCare",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "Integration tests must use the DB_MedCare database.");
        }

        return builder.ConnectionString;
    }

    private static MedCareDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<MedCareDbContext>()
            .UseSqlServer(
                GetTestConnectionString(),
                sqlOptions => sqlOptions.CommandTimeout(60))
            .EnableDetailedErrors()
            .Options;

        return new MedCareDbContext(options);
    }

    [Fact]
    public async Task AcquireBookingLocksAsync_ShouldAcquireLocks_WhenTransactionExists()
    {
        await using var context = CreateDbContext();

        await using var transaction =
            await context.Database.BeginTransactionAsync();

        var repository = new AppointmentRepository(context);

        var doctorId = Guid.NewGuid();
        var patientId = Guid.NewGuid();

        await repository.AcquireBookingLocksAsync(
            doctorId,
            patientId);

        Assert.NotNull(context.Database.CurrentTransaction);

        await transaction.CommitAsync();
    }

    [Fact]
    public async Task AcquireBookingLocksAsync_ShouldThrow_WhenTransactionDoesNotExist()
    {
        await using var context = CreateDbContext();

        var repository = new AppointmentRepository(context);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => repository.AcquireBookingLocksAsync(
                Guid.NewGuid(),
                Guid.NewGuid()));
    }
}
