using MedCare.Application.Common.Interfaces;
using MedCare.Application.Clinics.Interfaces;
using MedCare.Application.Clinics.Services;
using MedCare.Domain.Clinics;
using Moq;

namespace Tests.Branches;

public class BranchSpecialtyServiceTests
{
    [Fact]
    public async Task AddSpecialtyAsync_ShouldAddSpecialtyToActiveBranch()
    {
        var branchId = Guid.NewGuid();
        var specialtyId = Guid.NewGuid();
        var clinicId = Guid.NewGuid();
        var branch = new Branch { Id = branchId, ClinicId = clinicId, Name = "Main", IsActive = true };
        var specialty = new Specialty
        {
            Id = specialtyId,
            Name = "Cardiology",
            IsActive = true,
            Department = new Department { ClinicId = clinicId, IsActive = true }
        };
        BranchSpecialty? saved = null;

        var branches = new Mock<IBranchRepository>();
        branches.Setup(x => x.GetByIdAsync(branchId, It.IsAny<CancellationToken>())).ReturnsAsync(branch);
        branches.Setup(x => x.GetSpecialtyByIdAsync(specialtyId, It.IsAny<CancellationToken>())).ReturnsAsync(specialty);
        branches.Setup(x => x.GetBranchSpecialtyAsync(branchId, specialtyId, It.IsAny<CancellationToken>())).ReturnsAsync((BranchSpecialty?)null);
        branches.Setup(x => x.AddSpecialtyAsync(It.IsAny<BranchSpecialty>(), It.IsAny<CancellationToken>()))
            .Callback<BranchSpecialty, CancellationToken>((item, _) => saved = item)
            .Returns(Task.CompletedTask);

        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        var service = new BranchService(branches.Object, Mock.Of<IClinicRepository>(), unitOfWork.Object);

        var result = await service.AddSpecialtyAsync(branchId, specialtyId);

        Assert.NotNull(saved);
        Assert.Equal(branchId, saved!.BranchId);
        Assert.Equal(specialtyId, saved.SpecialtyId);
        Assert.True(saved.IsActive);
        Assert.Equal("Cardiology", result.SpecialtyName);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AddSpecialtyAsync_ShouldReactivateExistingInactiveSpecialty()
    {
        var branchId = Guid.NewGuid();
        var specialtyId = Guid.NewGuid();
        var existing = new BranchSpecialty
        {
            BranchId = branchId,
            SpecialtyId = specialtyId,
            IsActive = false,
            Specialty = new Specialty { Id = specialtyId, Name = "Dermatology" }
        };

        var branches = new Mock<IBranchRepository>();
        var clinicId = Guid.NewGuid();
        var branchForSpecialty = new Branch { Id = branchId, ClinicId = clinicId, Name = "Main", IsActive = true };
        branches.Setup(x => x.GetByIdAsync(branchId, It.IsAny<CancellationToken>())).ReturnsAsync(branchForSpecialty);
        branches.Setup(x => x.GetSpecialtyByIdAsync(specialtyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Specialty { Id = specialtyId, Name = "Dermatology", IsActive = true, Department = new Department { ClinicId = clinicId, IsActive = true } });
        branches.Setup(x => x.GetBranchSpecialtyAsync(branchId, specialtyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);

        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        var service = new BranchService(branches.Object, Mock.Of<IClinicRepository>(), unitOfWork.Object);

        var result = await service.AddSpecialtyAsync(branchId, specialtyId);

        Assert.True(existing.IsActive);
        Assert.True(result.IsActive);
        branches.Verify(x => x.AddSpecialtyAsync(It.IsAny<BranchSpecialty>(), It.IsAny<CancellationToken>()), Times.Never);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AddSpecialtyAsync_ShouldRejectInactiveBranch()
    {
        var branchId = Guid.NewGuid();
        var branches = new Mock<IBranchRepository>();
        branches.Setup(x => x.GetByIdAsync(branchId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Branch { Id = branchId, Name = "Closed", IsActive = false });
        var service = new BranchService(branches.Object, Mock.Of<IClinicRepository>(), Mock.Of<IUnitOfWork>());

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.AddSpecialtyAsync(branchId, Guid.NewGuid()));
    }

    [Fact]
    public async Task SetSpecialtyActiveAsync_ShouldUpdateStatus()
    {
        var branchId = Guid.NewGuid();
        var specialtyId = Guid.NewGuid();
        var existing = new BranchSpecialty
        {
            BranchId = branchId,
            SpecialtyId = specialtyId,
            IsActive = true,
            Specialty = new Specialty { Id = specialtyId, Name = "Pediatrics" }
        };
        var branches = new Mock<IBranchRepository>();
        branches.Setup(x => x.GetBranchSpecialtyAsync(branchId, specialtyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);
        branches.Setup(x => x.HasDoctorsWithSpecialtyAsync(branchId, specialtyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        var service = new BranchService(branches.Object, Mock.Of<IClinicRepository>(), unitOfWork.Object);

        var result = await service.SetSpecialtyActiveAsync(branchId, specialtyId, false);

        Assert.False(existing.IsActive);
        Assert.False(result.IsActive);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
    [Fact]
    public async Task SetSpecialtyActiveAsync_ShouldPreventDisablingSpecialtyUsedByDoctor()
    {
        var branchId = Guid.NewGuid();
        var specialtyId = Guid.NewGuid();
        var existing = new BranchSpecialty
        {
            BranchId = branchId,
            SpecialtyId = specialtyId,
            IsActive = true,
            Specialty = new Specialty { Id = specialtyId, Name = "Cardiology" }
        };
        var branches = new Mock<IBranchRepository>();
        branches.Setup(x => x.GetBranchSpecialtyAsync(branchId, specialtyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);
        branches.Setup(x => x.HasDoctorsWithSpecialtyAsync(branchId, specialtyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        var unitOfWork = new Mock<IUnitOfWork>();
        var service = new BranchService(branches.Object, Mock.Of<IClinicRepository>(), unitOfWork.Object);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.SetSpecialtyActiveAsync(branchId, specialtyId, false));

        Assert.True(existing.IsActive);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

}
