using MedCare.Application.Common.Interfaces;
using MedCare.Application.Clinics.Interfaces;
using MedCare.Application.Doctors.DTOs;
using MedCare.Application.Doctors.Interfaces;
using MedCare.Application.Doctors.Services;
using MedCare.Domain.Clinics;
using MedCare.Domain.Doctors;
using Moq;

namespace Tests.Doctors;

public class DoctorServiceTests
{
    [Fact]
    public async Task CreateAsync_ShouldRejectMissingSpecialty()
    {
        var doctors = new Mock<IDoctorRepository>();
        var branches = new Mock<IBranchRepository>();
        var unitOfWork = new Mock<IUnitOfWork>();
        var service = new DoctorService(doctors.Object, branches.Object, unitOfWork.Object);

        var exception = await Assert.ThrowsAsync<ArgumentException>(() => service.CreateAsync(new CreateDoctorDto
        {
            FullName = "Test Doctor",
            SpecialtyId = Guid.Empty,
            BranchIds = [Guid.NewGuid()]
        }));

        Assert.Contains("specialty", exception.Message, StringComparison.OrdinalIgnoreCase);
        doctors.Verify(x => x.AddAsync(It.IsAny<Doctor>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_ShouldCreateDoctorWithOneSpecialtyAndMultipleBranches()
    {
        var specialtyId = Guid.NewGuid();
        var branchOneId = Guid.NewGuid();
        var branchTwoId = Guid.NewGuid();
        Doctor? savedDoctor = null;

        var doctors = new Mock<IDoctorRepository>();
        doctors.Setup(x => x.SpecialtyExistsAsync(specialtyId, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        doctors.Setup(x => x.AddAsync(It.IsAny<Doctor>(), It.IsAny<CancellationToken>()))
            .Callback<Doctor, CancellationToken>((doctor, _) => savedDoctor = doctor)
            .Returns(Task.CompletedTask);

        var branches = new Mock<IBranchRepository>();
        var specialty = new Specialty
        {
            Id = specialtyId,
            Name = "General Medicine",
            IsActive = true
        };

        branches.Setup(x => x.GetByIdAsync(branchOneId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Branch
            {
                Id = branchOneId,
                Name = "Branch 1",
                IsActive = true,
                Specialties =
                [
                    new BranchSpecialty
            {
                BranchId = branchOneId,
                SpecialtyId = specialtyId,
                IsActive = true,
                Specialty = specialty
            }
                ]
            });

        branches.Setup(x => x.GetByIdAsync(branchTwoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Branch
            {
                Id = branchTwoId,
                Name = "Branch 2",
                IsActive = true,
                Specialties =
                [
                    new BranchSpecialty
            {
                BranchId = branchTwoId,
                SpecialtyId = specialtyId,
                IsActive = true,
                Specialty = specialty
            }
                ]
            });
        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var service = new DoctorService(doctors.Object, branches.Object, unitOfWork.Object);
        var result = await service.CreateAsync(new CreateDoctorDto
        {
            FullName = " Test Doctor ",
            SpecialtyId = specialtyId,
            BranchIds = [branchOneId, branchTwoId, branchOneId]
        });

        Assert.NotNull(savedDoctor);
        Assert.Equal("Test Doctor", savedDoctor!.FullName);
        Assert.Equal(specialtyId, savedDoctor.Specialty!.SpecialtyId);
        Assert.Equal(2, savedDoctor.Branches.Count);
        Assert.Equal(specialtyId, result.SpecialtyId);
        Assert.Equal(2, result.BranchIds.Count);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
    [Fact]
    public async Task CreateAsync_ShouldRejectSpecialtyNotEnabledForBranch()
    {
        var specialtyId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var doctors = new Mock<IDoctorRepository>();
        doctors.Setup(x => x.SpecialtyExistsAsync(specialtyId, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var branches = new Mock<IBranchRepository>();
        branches.Setup(x => x.GetByIdAsync(branchId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Branch { Id = branchId, Name = "Main", IsActive = true });
        var service = new DoctorService(doctors.Object, branches.Object, Mock.Of<IUnitOfWork>());

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateAsync(new CreateDoctorDto
        {
            FullName = "Test Doctor",
            SpecialtyId = specialtyId,
            BranchIds = [branchId]
        }));

        Assert.Contains("not enabled", exception.Message, StringComparison.OrdinalIgnoreCase);
        doctors.Verify(x => x.AddAsync(It.IsAny<Doctor>(), It.IsAny<CancellationToken>()), Times.Never);
    }

}
