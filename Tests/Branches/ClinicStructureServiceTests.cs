using MedCare.Application.Clinics.Structure.DTOs;
using MedCare.Application.Clinics.Structure.Interfaces;
using MedCare.Application.Clinics.Structure.Services;
using MedCare.Application.Common.Interfaces;
using MedCare.Domain.Clinics;
using Moq;

namespace Tests.Branches;

public class ClinicStructureServiceTests
{
    private readonly Mock<IClinicStructureRepository> _repository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Guid _clinicId = Guid.NewGuid();

    private ClinicStructureService CreateService()
    {
        _unitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        _repository.Setup(x => x.AddDepartmentAsync(It.IsAny<Department>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _repository.Setup(x => x.AddSpecialtyAsync(It.IsAny<Specialty>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        return new ClinicStructureService(_repository.Object, _unitOfWork.Object);
    }

    private Department ArrangeDepartment(bool isActive = true)
    {
        var department = new Department { Id = Guid.NewGuid(), ClinicId = _clinicId, Name = "Internal Medicine", IsActive = isActive };
        _repository.Setup(x => x.GetDepartmentAsync(department.Id, It.IsAny<CancellationToken>())).ReturnsAsync(department);
        return department;
    }

    // ---------- departments ----------

    [Fact]
    public async Task CreateDepartmentAsync_SavesATrimmedActiveDepartment()
    {
        _repository.Setup(x => x.ClinicExistsAsync(_clinicId, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        Department? saved = null;
        var service = CreateService();
        _repository.Setup(x => x.AddDepartmentAsync(It.IsAny<Department>(), It.IsAny<CancellationToken>()))
            .Callback<Department, CancellationToken>((d, _) => saved = d).Returns(Task.CompletedTask);

        var result = await service.CreateDepartmentAsync(new CreateDepartmentDto { ClinicId = _clinicId, Name = "  Pediatrics  ", Description = "  Kids  " });

        Assert.NotNull(saved);
        Assert.Equal("Pediatrics", saved!.Name);
        Assert.Equal("Kids", saved.Description);
        Assert.True(saved.IsActive);
        Assert.Equal(_clinicId, result.ClinicId);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreateDepartmentAsync_BlankName_Throws(string name)
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            CreateService().CreateDepartmentAsync(new CreateDepartmentDto { ClinicId = _clinicId, Name = name }));
    }

    [Fact]
    public async Task CreateDepartmentAsync_TooLongName_Throws()
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            CreateService().CreateDepartmentAsync(new CreateDepartmentDto { ClinicId = _clinicId, Name = new string('x', 201) }));
    }

    [Fact]
    public async Task CreateDepartmentAsync_UnknownClinic_Throws()
    {
        _repository.Setup(x => x.ClinicExistsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            CreateService().CreateDepartmentAsync(new CreateDepartmentDto { ClinicId = _clinicId, Name = "Surgery" }));
    }

    [Fact]
    public async Task CreateDepartmentAsync_DuplicateName_ThrowsAndDoesNotSave()
    {
        _repository.Setup(x => x.ClinicExistsAsync(_clinicId, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _repository.Setup(x => x.DepartmentNameExistsAsync(_clinicId, "Surgery", It.IsAny<CancellationToken>())).ReturnsAsync(true);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            CreateService().CreateDepartmentAsync(new CreateDepartmentDto { ClinicId = _clinicId, Name = " Surgery " }));

        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SetDepartmentActiveAsync_DeactivatingWithActiveDoctors_Throws()
    {
        var department = ArrangeDepartment();
        _repository.Setup(x => x.DepartmentHasActiveDoctorsAsync(department.Id, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        await Assert.ThrowsAsync<InvalidOperationException>(() => CreateService().SetDepartmentActiveAsync(department.Id, false));

        Assert.True(department.IsActive);
    }

    [Fact]
    public async Task SetDepartmentActiveAsync_ReactivatingNeedsNoDoctorCheck()
    {
        var department = ArrangeDepartment(isActive: false);

        var result = await CreateService().SetDepartmentActiveAsync(department.Id, true);

        Assert.True(result.IsActive);
        _repository.Verify(x => x.DepartmentHasActiveDoctorsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SetDepartmentActiveAsync_UnknownDepartment_Throws()
    {
        _repository.Setup(x => x.GetDepartmentAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((Department?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => CreateService().SetDepartmentActiveAsync(Guid.NewGuid(), false));
    }

    // ---------- specialties ----------

    [Fact]
    public async Task CreateSpecialtyAsync_AddsAnActiveSpecialtyToTheDepartment()
    {
        var department = ArrangeDepartment();
        Specialty? saved = null;
        var service = CreateService();
        _repository.Setup(x => x.AddSpecialtyAsync(It.IsAny<Specialty>(), It.IsAny<CancellationToken>()))
            .Callback<Specialty, CancellationToken>((s, _) => saved = s).Returns(Task.CompletedTask);

        var result = await service.CreateSpecialtyAsync(new CreateSpecialtyDto { DepartmentId = department.Id, Name = " Cardiology " });

        Assert.Equal("Cardiology", saved!.Name);
        Assert.Equal(department.Id, saved.DepartmentId);
        Assert.True(saved.IsActive);
        Assert.Equal("Cardiology", result.Name);
        Assert.Equal("Internal Medicine", result.DepartmentName);
    }

    [Fact]
    public async Task CreateSpecialtyAsync_InactiveDepartment_Throws()
    {
        var department = ArrangeDepartment(isActive: false);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            CreateService().CreateSpecialtyAsync(new CreateSpecialtyDto { DepartmentId = department.Id, Name = "Cardiology" }));
    }

    [Fact]
    public async Task CreateSpecialtyAsync_DuplicateNameInTheClinic_Throws()
    {
        var department = ArrangeDepartment();
        _repository.Setup(x => x.SpecialtyNameExistsAsync(_clinicId, "Cardiology", It.IsAny<CancellationToken>())).ReturnsAsync(true);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            CreateService().CreateSpecialtyAsync(new CreateSpecialtyDto { DepartmentId = department.Id, Name = "Cardiology" }));

        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateSpecialtyAsync_UnknownDepartment_Throws()
    {
        _repository.Setup(x => x.GetDepartmentAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((Department?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            CreateService().CreateSpecialtyAsync(new CreateSpecialtyDto { DepartmentId = Guid.NewGuid(), Name = "Cardiology" }));
    }

    [Fact]
    public async Task CreateSpecialtyAsync_BlankName_Throws()
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            CreateService().CreateSpecialtyAsync(new CreateSpecialtyDto { DepartmentId = Guid.NewGuid(), Name = "  " }));
    }

    [Fact]
    public async Task SetSpecialtyActiveAsync_DeactivatingWithActiveDoctors_Throws()
    {
        var specialty = new Specialty { Id = Guid.NewGuid(), Name = "Cardiology", IsActive = true, Department = new Department { Name = "Medicine" } };
        _repository.Setup(x => x.GetSpecialtyAsync(specialty.Id, It.IsAny<CancellationToken>())).ReturnsAsync(specialty);
        _repository.Setup(x => x.SpecialtyHasActiveDoctorsAsync(specialty.Id, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        await Assert.ThrowsAsync<InvalidOperationException>(() => CreateService().SetSpecialtyActiveAsync(specialty.Id, false));

        Assert.True(specialty.IsActive);
    }

    [Fact]
    public async Task SetSpecialtyActiveAsync_WithoutDoctors_Deactivates()
    {
        var specialty = new Specialty { Id = Guid.NewGuid(), Name = "Cardiology", IsActive = true, Department = new Department { Name = "Medicine" } };
        _repository.Setup(x => x.GetSpecialtyAsync(specialty.Id, It.IsAny<CancellationToken>())).ReturnsAsync(specialty);
        _repository.Setup(x => x.SpecialtyHasActiveDoctorsAsync(specialty.Id, It.IsAny<CancellationToken>())).ReturnsAsync(false);

        var result = await CreateService().SetSpecialtyActiveAsync(specialty.Id, false);

        Assert.False(result.IsActive);
        Assert.NotNull(specialty.UpdatedAt);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetSpecialtiesAsync_MapsDepartmentNames()
    {
        var department = new Department { Id = Guid.NewGuid(), ClinicId = _clinicId, Name = "Medicine" };
        _repository.Setup(x => x.GetSpecialtiesAsync(_clinicId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new Specialty { Name = "Cardiology", DepartmentId = department.Id, Department = department } });

        var result = Assert.Single(await CreateService().GetSpecialtiesAsync(_clinicId));

        Assert.Equal("Medicine", result.DepartmentName);
        Assert.Equal("Cardiology", result.Name);
    }

    [Fact]
    public async Task GetDepartmentsAsync_EmptyClinicId_Throws()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => CreateService().GetDepartmentsAsync(Guid.Empty));
    }
    // ---------- starter list ----------

    private const int DefaultDepartments = 10;
    private const int DefaultSpecialties = 23;

    private (List<Department> Departments, List<Specialty> Specialties) CaptureAdds(ClinicStructureService service)
    {
        var departments = new List<Department>();
        var specialties = new List<Specialty>();
        _repository.Setup(x => x.AddDepartmentAsync(It.IsAny<Department>(), It.IsAny<CancellationToken>()))
            .Callback<Department, CancellationToken>((d, _) => departments.Add(d)).Returns(Task.CompletedTask);
        _repository.Setup(x => x.AddSpecialtyAsync(It.IsAny<Specialty>(), It.IsAny<CancellationToken>()))
            .Callback<Specialty, CancellationToken>((sp, _) => specialties.Add(sp)).Returns(Task.CompletedTask);
        return (departments, specialties);
    }

    [Fact]
    public async Task SeedDefaultsAsync_OnAnEmptyClinic_AddsTheWholeStarterList()
    {
        _repository.Setup(x => x.ClinicExistsAsync(_clinicId, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _repository.Setup(x => x.GetDepartmentsAsync(_clinicId, It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<Department>());
        _repository.Setup(x => x.GetSpecialtiesAsync(_clinicId, It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<Specialty>());
        var service = CreateService();
        var (departments, specialties) = CaptureAdds(service);

        var result = await service.SeedDefaultsAsync(_clinicId);

        Assert.Equal(DefaultDepartments, result.DepartmentsAdded);
        Assert.Equal(DefaultSpecialties, result.SpecialtiesAdded);
        Assert.Equal(0, result.SpecialtiesSkipped);
        Assert.Equal(DefaultDepartments, departments.Count);
        Assert.Equal(DefaultSpecialties, specialties.Count);
        Assert.All(specialties, x => Assert.Contains(departments, d => d.Id == x.DepartmentId));
        Assert.All(departments, x => Assert.Equal(_clinicId, x.ClinicId));
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SeedDefaultsAsync_SecondRun_AddsNothingAndDoesNotSave()
    {
        _repository.Setup(x => x.ClinicExistsAsync(_clinicId, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _repository.Setup(x => x.GetDepartmentsAsync(_clinicId, It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<Department>());
        _repository.Setup(x => x.GetSpecialtiesAsync(_clinicId, It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<Specialty>());
        var service = CreateService();
        var (departments, specialties) = CaptureAdds(service);
        await service.SeedDefaultsAsync(_clinicId);
        foreach (var specialty in specialties) specialty.Department = departments.Single(d => d.Id == specialty.DepartmentId);

        // The same data is now "in the database".
        _repository.Setup(x => x.GetDepartmentsAsync(_clinicId, It.IsAny<CancellationToken>())).ReturnsAsync(departments);
        _repository.Setup(x => x.GetSpecialtiesAsync(_clinicId, It.IsAny<CancellationToken>())).ReturnsAsync(specialties);
        _unitOfWork.Invocations.Clear();

        var result = await service.SeedDefaultsAsync(_clinicId);

        Assert.Equal(0, result.DepartmentsAdded);
        Assert.Equal(0, result.SpecialtiesAdded);
        Assert.Equal(DefaultSpecialties, result.SpecialtiesSkipped);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SeedDefaultsAsync_DoesNotDuplicateASpecialtyThatAlreadyExistsUnderAnotherDepartment()
    {
        var custom = new Department { Id = Guid.NewGuid(), ClinicId = _clinicId, Name = "My department", IsActive = true };
        _repository.Setup(x => x.ClinicExistsAsync(_clinicId, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _repository.Setup(x => x.GetDepartmentsAsync(_clinicId, It.IsAny<CancellationToken>())).ReturnsAsync(new[] { custom });
        _repository.Setup(x => x.GetSpecialtiesAsync(_clinicId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new Specialty { Name = "طب الأطفال", DepartmentId = custom.Id, Department = custom } });
        var service = CreateService();
        var (_, specialties) = CaptureAdds(service);

        var result = await service.SeedDefaultsAsync(_clinicId);

        Assert.Equal(DefaultSpecialties - 1, result.SpecialtiesAdded);
        Assert.Equal(1, result.SpecialtiesSkipped);
        Assert.DoesNotContain(specialties, x => x.Name == "طب الأطفال");
    }

    [Fact]
    public async Task SeedDefaultsAsync_DoesNotAddUnderADepartmentThatWasDeactivated()
    {
        var internalMedicine = new Department { Id = Guid.NewGuid(), ClinicId = _clinicId, Name = "الباطنة", IsActive = false };
        _repository.Setup(x => x.ClinicExistsAsync(_clinicId, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _repository.Setup(x => x.GetDepartmentsAsync(_clinicId, It.IsAny<CancellationToken>())).ReturnsAsync(new[] { internalMedicine });
        _repository.Setup(x => x.GetSpecialtiesAsync(_clinicId, It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<Specialty>());
        var service = CreateService();
        var (departments, specialties) = CaptureAdds(service);

        var result = await service.SeedDefaultsAsync(_clinicId);

        Assert.Equal(DefaultDepartments - 1, result.DepartmentsAdded);
        Assert.Equal(7, result.SpecialtiesSkipped);
        Assert.DoesNotContain(specialties, x => x.DepartmentId == internalMedicine.Id);
        Assert.DoesNotContain(departments, x => x.Name == "الباطنة");
    }

    [Fact]
    public async Task SeedDefaultsAsync_UnknownClinic_Throws()
    {
        _repository.Setup(x => x.ClinicExistsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => CreateService().SeedDefaultsAsync(_clinicId));
    }

    [Fact]
    public async Task SeedDefaultsAsync_EmptyClinicId_Throws()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => CreateService().SeedDefaultsAsync(Guid.Empty));
    }
}
