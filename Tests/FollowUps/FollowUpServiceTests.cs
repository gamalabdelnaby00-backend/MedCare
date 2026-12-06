using MedCare.Application.Common.Interfaces;
using MedCare.Application.FollowUps.DTOs;
using MedCare.Application.FollowUps.Interfaces;
using MedCare.Application.FollowUps.Services;
using MedCare.Domain.Clinics;
using MedCare.Domain.Doctors;
using MedCare.Domain.FollowUps;
using MedCare.Domain.MedicalRecords;
using MedCare.Domain.Patients;
using Moq;

namespace Tests.FollowUps;

public class FollowUpServiceTests
{
    private readonly Mock<IFollowUpRepository> _repository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<ICurrentUserService> _currentUser = new();

    private readonly Guid _clinicId = Guid.NewGuid();
    private readonly Guid _branchId = Guid.NewGuid();
    private readonly Guid _patientId = Guid.NewGuid();
    private readonly Guid _doctorId = Guid.NewGuid();
    private readonly Guid _visitId = Guid.NewGuid();
    private static readonly DateTime VisitDate = DateTime.Today.AddDays(-1);
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);

    private FollowUpService CreateService(Guid? signedInDoctor = null)
    {
        _unitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        _currentUser.SetupGet(x => x.UserId).Returns(Guid.Parse("22222222-2222-2222-2222-222222222222"));
        _currentUser.SetupGet(x => x.UserName).Returns("Dr Test");
        _currentUser.SetupGet(x => x.DoctorId).Returns(signedInDoctor);
        _repository.Setup(x => x.AddAsync(It.IsAny<FollowUp>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _repository.Setup(x => x.AddPolicyAsync(It.IsAny<FollowUpPolicy>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        return new FollowUpService(_repository.Object, _unitOfWork.Object, _currentUser.Object);
    }

    private void ArrangeVisit()
    {
        _repository
            .Setup(x => x.GetVisitContextAsync(_visitId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FollowUpVisitContext(_visitId, _patientId, _doctorId, _branchId, _clinicId, VisitDate));
    }

    private FollowUp MakeFollowUp(FollowUpStatus status = FollowUpStatus.Open, DateOnly? due = null)
    {
        var followUp = new FollowUp
        {
            Id = Guid.NewGuid(),
            PatientId = _patientId,
            MedicalVisitId = _visitId,
            DoctorId = _doctorId,
            BranchId = _branchId,
            DueDate = due ?? Today.AddDays(3),
            EligibleUntil = Today.AddDays(6),
            Status = status,
            Patient = new Patient { FullName = "Patient One", PatientNumber = 12 },
            Doctor = new Doctor { FullName = "Dr Strange" },
            Branch = new Branch { Name = "Main" },
            MedicalVisit = new MedicalVisit { VisitDate = VisitDate }
        };
        _repository.Setup(x => x.GetByIdAsync(followUp.Id, It.IsAny<CancellationToken>())).ReturnsAsync(followUp);
        return followUp;
    }

    // ---------- create ----------

    [Fact]
    public async Task CreateAsync_SavesAnOpenFollowUpWithPolicySnapshotAndActor()
    {
        ArrangeVisit();
        _repository.Setup(x => x.GetPolicyAsync(_clinicId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FollowUpPolicy { ClinicId = _clinicId, IsEnabled = true, ValidityDays = 10, PriceType = FollowUpPriceType.Discount, PriceValue = 25 });
        FollowUp? saved = null;
        var service = CreateService(signedInDoctor: _doctorId);
        _repository.Setup(x => x.AddAsync(It.IsAny<FollowUp>(), It.IsAny<CancellationToken>()))
            .Callback<FollowUp, CancellationToken>((f, _) => saved = f).Returns(Task.CompletedTask);

        var result = await service.CreateAsync(new CreateFollowUpDto { MedicalVisitId = _visitId, DueDate = Today.AddDays(5), Notes = "  Repeat glucose test  " });

        Assert.NotNull(saved);
        Assert.Equal(FollowUpStatus.Open, saved!.Status);
        Assert.Equal(_patientId, saved.PatientId);
        Assert.Equal(_doctorId, saved.DoctorId);
        Assert.Equal(_branchId, saved.BranchId);
        Assert.Equal(Today.AddDays(5), saved.DueDate);
        Assert.Equal(DateOnly.FromDateTime(VisitDate).AddDays(10), saved.EligibleUntil);
        Assert.Equal(FollowUpPriceType.Discount, saved.PriceType);
        Assert.Equal(25m, saved.PriceValue);
        Assert.Equal("Repeat glucose test", saved.Notes);
        Assert.Equal("Dr Test", saved.CreatedByName);
        Assert.NotNull(saved.CreatedByUserId);
        Assert.Equal(saved.Id, result.Id);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_WithoutAPolicyRow_UsesTheDefaults()
    {
        ArrangeVisit();
        _repository.Setup(x => x.GetPolicyAsync(_clinicId, It.IsAny<CancellationToken>())).ReturnsAsync((FollowUpPolicy?)null);
        FollowUp? saved = null;
        var service = CreateService();
        _repository.Setup(x => x.AddAsync(It.IsAny<FollowUp>(), It.IsAny<CancellationToken>()))
            .Callback<FollowUp, CancellationToken>((f, _) => saved = f).Returns(Task.CompletedTask);

        await service.CreateAsync(new CreateFollowUpDto { MedicalVisitId = _visitId, DueDate = Today.AddDays(7) });

        Assert.Equal(DateOnly.FromDateTime(VisitDate).AddDays(7), saved!.EligibleUntil);
        Assert.Equal(FollowUpPriceType.Free, saved.PriceType);
        Assert.Equal(0m, saved.PriceValue);
    }

    [Fact]
    public async Task CreateAsync_DueDateInThePast_Throws()
    {
        ArrangeVisit();
        await Assert.ThrowsAsync<ArgumentException>(() =>
            CreateService().CreateAsync(new CreateFollowUpDto { MedicalVisitId = _visitId, DueDate = Today.AddDays(-1) }));
    }

    [Fact]
    public async Task CreateAsync_DueDateMoreThanAYearAway_Throws()
    {
        ArrangeVisit();
        await Assert.ThrowsAsync<ArgumentException>(() =>
            CreateService().CreateAsync(new CreateFollowUpDto { MedicalVisitId = _visitId, DueDate = Today.AddDays(366) }));
    }

    [Fact]
    public async Task CreateAsync_TooLongNotes_Throws()
    {
        ArrangeVisit();
        await Assert.ThrowsAsync<ArgumentException>(() =>
            CreateService().CreateAsync(new CreateFollowUpDto { MedicalVisitId = _visitId, DueDate = Today.AddDays(2), Notes = new string('x', 1001) }));
    }

    [Fact]
    public async Task CreateAsync_EmptyVisitId_Throws()
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            CreateService().CreateAsync(new CreateFollowUpDto { MedicalVisitId = Guid.Empty, DueDate = Today.AddDays(2) }));
    }

    [Fact]
    public async Task CreateAsync_UnknownOrInaccessibleVisit_Throws()
    {
        _repository.Setup(x => x.GetVisitContextAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((FollowUpVisitContext?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            CreateService().CreateAsync(new CreateFollowUpDto { MedicalVisitId = _visitId, DueDate = Today.AddDays(2) }));
    }

    [Fact]
    public async Task CreateAsync_OtherDoctorsVisit_IsRejected()
    {
        ArrangeVisit();
        var service = CreateService(signedInDoctor: Guid.NewGuid());

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.CreateAsync(new CreateFollowUpDto { MedicalVisitId = _visitId, DueDate = Today.AddDays(2) }));

        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_AccountWithoutDoctor_IsNotRestricted()
    {
        ArrangeVisit();

        var result = await CreateService(signedInDoctor: null).CreateAsync(new CreateFollowUpDto { MedicalVisitId = _visitId, DueDate = Today.AddDays(2) });

        Assert.Equal(_doctorId, result.DoctorId);
    }

    [Fact]
    public async Task CreateAsync_WhenThePolicyIsDisabled_Throws()
    {
        ArrangeVisit();
        _repository.Setup(x => x.GetPolicyAsync(_clinicId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FollowUpPolicy { ClinicId = _clinicId, IsEnabled = false });

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            CreateService().CreateAsync(new CreateFollowUpDto { MedicalVisitId = _visitId, DueDate = Today.AddDays(2) }));
    }

    [Fact]
    public async Task CreateAsync_VisitAlreadyHasAnActiveFollowUp_ThrowsAndDoesNotSave()
    {
        ArrangeVisit();
        _repository.Setup(x => x.HasActiveForVisitAsync(_visitId, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            CreateService().CreateAsync(new CreateFollowUpDto { MedicalVisitId = _visitId, DueDate = Today.AddDays(2) }));

        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    // ---------- lists ----------

    private FollowUpQuery? _lastQuery;

    private FollowUpService ArrangeList(Guid? signedInDoctor = null, params FollowUp[] items)
    {
        var service = CreateService(signedInDoctor);
        _repository.Setup(x => x.ListAsync(It.IsAny<FollowUpQuery>(), It.IsAny<CancellationToken>()))
            .Callback<FollowUpQuery, CancellationToken>((q, _) => _lastQuery = q)
            .ReturnsAsync(items);
        return service;
    }

    [Fact]
    public async Task GetListAsync_Overdue_AsksForOpenItemsDueBeforeToday()
    {
        var service = ArrangeList();

        await service.GetListAsync("overdue", null, null);

        Assert.Equal(new[] { FollowUpStatus.Open }, _lastQuery!.Statuses!.ToArray());
        Assert.Equal(Today.AddDays(-1), _lastQuery.DueTo);
        Assert.Null(_lastQuery.DueFrom);
    }

    [Fact]
    public async Task GetListAsync_Today_AsksForActiveItemsDueToday()
    {
        var service = ArrangeList();

        await service.GetListAsync("today", null, null);

        Assert.Equal(Today, _lastQuery!.DueFrom);
        Assert.Equal(Today, _lastQuery.DueTo);
        Assert.Contains(FollowUpStatus.Scheduled, _lastQuery.Statuses!);
    }

    [Fact]
    public async Task GetListAsync_Upcoming_AsksForActiveItemsAfterToday()
    {
        var service = ArrangeList();

        await service.GetListAsync("upcoming", null, null);

        Assert.Equal(Today.AddDays(1), _lastQuery!.DueFrom);
        Assert.Null(_lastQuery.DueTo);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("OPEN")]
    public async Task GetListAsync_DefaultsToOpenItems(string? bucket)
    {
        var service = ArrangeList();

        await service.GetListAsync(bucket, null, null);

        Assert.Equal(new[] { FollowUpStatus.Open, FollowUpStatus.Scheduled }, _lastQuery!.Statuses!.ToArray());
        Assert.False(_lastQuery.NewestClosedFirst);
    }

    [Fact]
    public async Task GetListAsync_Closed_AsksForCompletedAndCancelledNewestFirst()
    {
        var service = ArrangeList();

        await service.GetListAsync("closed", null, null);

        Assert.Equal(new[] { FollowUpStatus.Completed, FollowUpStatus.Cancelled }, _lastQuery!.Statuses!.ToArray());
        Assert.True(_lastQuery.NewestClosedFirst);
    }

    [Fact]
    public async Task GetListAsync_All_HasNoStatusFilter()
    {
        var service = ArrangeList();

        await service.GetListAsync("all", null, null);

        Assert.Null(_lastQuery!.Statuses);
    }

    [Fact]
    public async Task GetListAsync_UnknownBucket_Throws()
    {
        var service = ArrangeList();

        await Assert.ThrowsAsync<ArgumentException>(() => service.GetListAsync("nonsense", null, null));
    }

    [Fact]
    public async Task GetListAsync_PassesBranchAndDoctorFilters()
    {
        var service = ArrangeList();
        var otherDoctor = Guid.NewGuid();

        await service.GetListAsync("open", _branchId, otherDoctor);

        Assert.Equal(_branchId, _lastQuery!.BranchId);
        Assert.Equal(otherDoctor, _lastQuery.DoctorId);
    }

    [Fact]
    public async Task GetListAsync_DoctorAccount_IsAlwaysLimitedToItsOwnFollowUps()
    {
        var service = ArrangeList(signedInDoctor: _doctorId);

        await service.GetListAsync("open", null, Guid.NewGuid());

        Assert.Equal(_doctorId, _lastQuery!.DoctorId);
    }

    [Fact]
    public async Task GetListAsync_MapsNamesAndFlagsOnlyOpenPastDueItemsAsOverdue()
    {
        var overdue = MakeFollowUp(FollowUpStatus.Open, Today.AddDays(-2));
        var scheduledPastDue = MakeFollowUp(FollowUpStatus.Scheduled, Today.AddDays(-2));
        var future = MakeFollowUp(FollowUpStatus.Open, Today.AddDays(4));
        var service = ArrangeList(items: new[] { overdue, scheduledPastDue, future });

        var result = await service.GetListAsync("all", null, null);

        Assert.True(result.Single(x => x.Id == overdue.Id).IsOverdue);
        Assert.False(result.Single(x => x.Id == scheduledPastDue.Id).IsOverdue);
        Assert.False(result.Single(x => x.Id == future.Id).IsOverdue);
        var first = result[0];
        Assert.Equal("Patient One", first.PatientName);
        Assert.Equal(12, first.PatientNumber);
        Assert.Equal("Dr Strange", first.DoctorName);
        Assert.Equal("Main", first.BranchName);
    }

    [Fact]
    public async Task GetByPatientAsync_FiltersByPatientAndOrdersNewestDueFirst()
    {
        var older = MakeFollowUp(FollowUpStatus.Completed, Today.AddDays(-20));
        var newer = MakeFollowUp(FollowUpStatus.Open, Today.AddDays(5));
        var service = ArrangeList(items: new[] { older, newer });

        var result = await service.GetByPatientAsync(_patientId);

        Assert.Equal(_patientId, _lastQuery!.PatientId);
        Assert.Equal(new[] { newer.Id, older.Id }, result.Select(x => x.Id).ToArray());
    }

    [Fact]
    public async Task GetByPatientAsync_EmptyId_Throws()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => CreateService().GetByPatientAsync(Guid.Empty));
    }

    [Fact]
    public async Task GetByIdAsync_UnknownId_ReturnsNull()
    {
        var service = CreateService();
        _repository.Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((FollowUp?)null);

        Assert.Null(await service.GetByIdAsync(Guid.NewGuid()));
    }

    // ---------- complete ----------

    [Fact]
    public async Task CompleteAsync_ClosesTheFollowUpWithTheResult()
    {
        var followUp = MakeFollowUp();
        var service = CreateService();

        var result = await service.CompleteAsync(followUp.Id, new CompleteFollowUpDto { Result = "  Improved  " });

        Assert.Equal(FollowUpStatus.Completed, result.Status);
        Assert.Equal("Improved", followUp.Result);
        Assert.NotNull(followUp.ClosedAt);
        Assert.Equal("Dr Test", followUp.ClosedByName);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CompleteAsync_LinksAVisitOfTheSamePatient()
    {
        var followUp = MakeFollowUp(FollowUpStatus.Scheduled);
        var newVisit = Guid.NewGuid();
        _repository.Setup(x => x.VisitBelongsToPatientAsync(newVisit, _patientId, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        await CreateService().CompleteAsync(followUp.Id, new CompleteFollowUpDto { Result = "Done", FollowUpVisitId = newVisit });

        Assert.Equal(newVisit, followUp.FollowUpVisitId);
    }

    [Fact]
    public async Task CompleteAsync_VisitOfAnotherPatient_Throws()
    {
        var followUp = MakeFollowUp();
        _repository.Setup(x => x.VisitBelongsToPatientAsync(It.IsAny<Guid>(), _patientId, It.IsAny<CancellationToken>())).ReturnsAsync(false);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            CreateService().CompleteAsync(followUp.Id, new CompleteFollowUpDto { Result = "Done", FollowUpVisitId = Guid.NewGuid() }));

        Assert.Equal(FollowUpStatus.Open, followUp.Status);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CompleteAsync_WithoutAResult_Throws(string result)
    {
        var followUp = MakeFollowUp();

        await Assert.ThrowsAsync<ArgumentException>(() => CreateService().CompleteAsync(followUp.Id, new CompleteFollowUpDto { Result = result }));
    }

    [Theory]
    [InlineData(FollowUpStatus.Completed)]
    [InlineData(FollowUpStatus.Cancelled)]
    public async Task CompleteAsync_AlreadyClosed_Throws(FollowUpStatus status)
    {
        var followUp = MakeFollowUp(status);

        await Assert.ThrowsAsync<InvalidOperationException>(() => CreateService().CompleteAsync(followUp.Id, new CompleteFollowUpDto { Result = "x" }));
    }

    [Fact]
    public async Task CompleteAsync_UnknownFollowUp_Throws()
    {
        var service = CreateService();
        _repository.Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((FollowUp?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.CompleteAsync(Guid.NewGuid(), new CompleteFollowUpDto { Result = "x" }));
    }

    [Fact]
    public async Task CompleteAsync_OtherDoctorsFollowUp_IsRejected()
    {
        var followUp = MakeFollowUp();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            CreateService(signedInDoctor: Guid.NewGuid()).CompleteAsync(followUp.Id, new CompleteFollowUpDto { Result = "x" }));

        Assert.Equal(FollowUpStatus.Open, followUp.Status);
    }

    // ---------- cancel ----------

    [Fact]
    public async Task CancelAsync_ClosesTheFollowUpWithTheReason()
    {
        var followUp = MakeFollowUp();

        var result = await CreateService().CancelAsync(followUp.Id, new CancelFollowUpDto { Reason = " Patient travelled " });

        Assert.Equal(FollowUpStatus.Cancelled, result.Status);
        Assert.Equal("Patient travelled", followUp.CancellationReason);
        Assert.NotNull(followUp.ClosedAt);
    }

    [Fact]
    public async Task CancelAsync_WithoutAReason_Throws()
    {
        var followUp = MakeFollowUp();

        await Assert.ThrowsAsync<ArgumentException>(() => CreateService().CancelAsync(followUp.Id, new CancelFollowUpDto { Reason = " " }));
        Assert.Equal(FollowUpStatus.Open, followUp.Status);
    }

    [Fact]
    public async Task CancelAsync_AlreadyClosed_Throws()
    {
        var followUp = MakeFollowUp(FollowUpStatus.Completed);

        await Assert.ThrowsAsync<InvalidOperationException>(() => CreateService().CancelAsync(followUp.Id, new CancelFollowUpDto { Reason = "x" }));
    }

    // ---------- policy ----------

    [Fact]
    public async Task GetPolicyAsync_WithoutARow_ReturnsTheDefaults()
    {
        var service = CreateService();
        _repository.Setup(x => x.GetPolicyAsync(_clinicId, It.IsAny<CancellationToken>())).ReturnsAsync((FollowUpPolicy?)null);

        var policy = await service.GetPolicyAsync(_clinicId);

        Assert.True(policy.IsEnabled);
        Assert.Equal(7, policy.ValidityDays);
        Assert.Equal(FollowUpPriceType.Free, policy.PriceType);
        Assert.Equal(_clinicId, policy.ClinicId);
    }

    [Fact]
    public async Task UpdatePolicyAsync_CreatesTheRowTheFirstTime()
    {
        var service = CreateService();
        _repository.Setup(x => x.ClinicExistsAsync(_clinicId, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _repository.Setup(x => x.GetPolicyAsync(_clinicId, It.IsAny<CancellationToken>())).ReturnsAsync((FollowUpPolicy?)null);

        var result = await service.UpdatePolicyAsync(_clinicId, new UpdateFollowUpPolicyDto { IsEnabled = true, ValidityDays = 14, PriceType = FollowUpPriceType.Fixed, PriceValue = 50.456m });

        Assert.Equal(14, result.ValidityDays);
        Assert.Equal(FollowUpPriceType.Fixed, result.PriceType);
        Assert.Equal(50.46m, result.PriceValue);
        _repository.Verify(x => x.AddPolicyAsync(It.Is<FollowUpPolicy>(p => p.ClinicId == _clinicId), It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdatePolicyAsync_UpdatesTheExistingRowWithoutAddingAnother()
    {
        var service = CreateService();
        var existing = new FollowUpPolicy { ClinicId = _clinicId, IsEnabled = true, ValidityDays = 7 };
        _repository.Setup(x => x.ClinicExistsAsync(_clinicId, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _repository.Setup(x => x.GetPolicyAsync(_clinicId, It.IsAny<CancellationToken>())).ReturnsAsync(existing);

        await service.UpdatePolicyAsync(_clinicId, new UpdateFollowUpPolicyDto { IsEnabled = false, ValidityDays = 3, PriceType = FollowUpPriceType.Discount, PriceValue = 30 });

        Assert.False(existing.IsEnabled);
        Assert.Equal(3, existing.ValidityDays);
        Assert.Equal(30m, existing.PriceValue);
        _repository.Verify(x => x.AddPolicyAsync(It.IsAny<FollowUpPolicy>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdatePolicyAsync_FreeFollowUpsIgnoreTheValue()
    {
        var service = CreateService();
        var existing = new FollowUpPolicy { ClinicId = _clinicId, PriceType = FollowUpPriceType.Fixed, PriceValue = 80 };
        _repository.Setup(x => x.ClinicExistsAsync(_clinicId, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _repository.Setup(x => x.GetPolicyAsync(_clinicId, It.IsAny<CancellationToken>())).ReturnsAsync(existing);

        await service.UpdatePolicyAsync(_clinicId, new UpdateFollowUpPolicyDto { ValidityDays = 7, PriceType = FollowUpPriceType.Free, PriceValue = 99 });

        Assert.Equal(0m, existing.PriceValue);
    }

    [Theory]
    [InlineData(0, FollowUpPriceType.Free, 0)]
    [InlineData(366, FollowUpPriceType.Free, 0)]
    [InlineData(7, FollowUpPriceType.Fixed, -1)]
    [InlineData(7, FollowUpPriceType.Discount, 101)]
    [InlineData(7, FollowUpPriceType.Discount, -5)]
    [InlineData(7, (FollowUpPriceType)99, 0)]
    public async Task UpdatePolicyAsync_InvalidValues_Throw(int days, FollowUpPriceType type, decimal value)
    {
        var service = CreateService();
        _repository.Setup(x => x.ClinicExistsAsync(_clinicId, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.UpdatePolicyAsync(_clinicId, new UpdateFollowUpPolicyDto { ValidityDays = days, PriceType = type, PriceValue = value }));

        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdatePolicyAsync_UnknownClinic_Throws()
    {
        var service = CreateService();
        _repository.Setup(x => x.ClinicExistsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            service.UpdatePolicyAsync(_clinicId, new UpdateFollowUpPolicyDto { ValidityDays = 7 }));
    }
}
