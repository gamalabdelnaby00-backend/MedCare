using MedCare.Application.Common.Interfaces;
using MedCare.Application.Settings.DTOs;
using MedCare.Application.Settings.Interfaces;
using MedCare.Application.Settings.Services;
using MedCare.Domain.Settings;
using Moq;
using Xunit;

namespace Tests.Settings;

public sealed class ClinicSettingsServiceTests
{
    [Fact]
    public async Task UpdateAsync_ShouldRejectUnsupportedLanguage()
    {
        var repository = new Mock<IClinicSettingsRepository>();
        var unitOfWork = new Mock<IUnitOfWork>();
        var service = new ClinicSettingsService(repository.Object, unitOfWork.Object);

        await Assert.ThrowsAsync<ArgumentException>(() => service.UpdateAsync(Guid.NewGuid(), new UpdateClinicSettingsDto { DefaultLanguage = "fr" }));
        repository.Verify(x => x.ClinicExistsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_ShouldRejectInvalidAppointmentDuration()
    {
        var service = new ClinicSettingsService(new Mock<IClinicSettingsRepository>().Object, new Mock<IUnitOfWork>().Object);
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.UpdateAsync(Guid.NewGuid(), new UpdateClinicSettingsDto { DefaultAppointmentDurationMinutes = 0 }));
    }

    [Fact]
    public async Task UpdateAsync_ShouldRejectUnknownClinic()
    {
        var repository = new Mock<IClinicSettingsRepository>();
        repository.Setup(x => x.ClinicExistsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
        var service = new ClinicSettingsService(repository.Object, new Mock<IUnitOfWork>().Object);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.UpdateAsync(Guid.NewGuid(), new UpdateClinicSettingsDto()));
    }

    [Fact]
    public async Task UpdateAsync_ShouldCreateSettingsWhenMissing()
    {
        var clinicId = Guid.NewGuid();
        ClinicSettings? added = null;
        var repository = new Mock<IClinicSettingsRepository>();
        repository.Setup(x => x.ClinicExistsAsync(clinicId, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        repository.Setup(x => x.GetByClinicIdAsync(clinicId, It.IsAny<CancellationToken>())).ReturnsAsync((ClinicSettings?)null);
        repository.Setup(x => x.AddAsync(It.IsAny<ClinicSettings>(), It.IsAny<CancellationToken>()))
            .Callback<ClinicSettings, CancellationToken>((settings, _) => added = settings)
            .Returns(Task.CompletedTask);
        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        var service = new ClinicSettingsService(repository.Object, unitOfWork.Object);

        var result = await service.UpdateAsync(clinicId, new UpdateClinicSettingsDto { DefaultLanguage = "en", CurrencyCode = "USD", DefaultAppointmentDurationMinutes = 45, BookingAdvanceDays = 60 });

        Assert.NotNull(added);
        Assert.Equal(clinicId, result.ClinicId);
        Assert.Equal("en", result.DefaultLanguage);
        Assert.Equal("USD", result.CurrencyCode);
        Assert.Equal(45, result.DefaultAppointmentDurationMinutes);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
