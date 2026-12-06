using MedCare.Application.Appointments.Interfaces;
using MedCare.Application.Common.Interfaces;
using MedCare.Application.DoctorWorkspace.Services;
using MedCare.Application.MedicalRecords.Interfaces;
using MedCare.Domain.Appointments;
using MedCare.Domain.Clinics;
using MedCare.Domain.Patients;
using MedCare.Domain.Queues;
using Moq;

namespace Tests.Doctors;

public class DoctorWorkspaceServiceTests
{
    private readonly Mock<IAppointmentRepository> _appointments = new();
    private readonly Mock<IMedicalRecordRepository> _records = new();
    private readonly Mock<ICurrentUserService> _currentUser = new();
    private readonly Guid _doctorId = Guid.NewGuid();
    private static readonly DateOnly Day = DateOnly.FromDateTime(DateTime.Today.AddDays(1));

    private DoctorWorkspaceService CreateService(bool linked = true)
    {
        _currentUser.SetupGet(x => x.DoctorId).Returns(linked ? _doctorId : null);
        return new DoctorWorkspaceService(_appointments.Object, _records.Object, _currentUser.Object);
    }

    private static Appointment Make(AppointmentStatus status, int hour, bool isActive = true)
    {
        var start = Day.ToDateTime(new TimeOnly(hour, 0));
        return new Appointment
        {
            Id = Guid.NewGuid(),
            PatientId = Guid.NewGuid(),
            BranchId = Guid.NewGuid(),
            StartAt = start,
            EndAt = start.AddMinutes(30),
            Status = status,
            IsActive = isActive,
            Patient = new Patient { FullName = $"Patient {hour}", PatientNumber = 100 + hour },
            Branch = new Branch { Name = "Main" }
        };
    }

    private void ArrangeToday(params Appointment[] today)
    {
        var from = Day.ToDateTime(TimeOnly.MinValue);
        _appointments
            .Setup(x => x.GetByDoctorAsync(_doctorId, from, from.AddDays(1), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(today);
        _appointments
            .Setup(x => x.GetByDoctorAsync(_doctorId, from.AddDays(1), from.AddDays(8), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Appointment>());
    }

    [Fact]
    public async Task GetAsync_AccountWithoutDoctor_Throws()
    {
        var service = CreateService(linked: false);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.GetAsync(Day, null));
        _appointments.Verify(x => x.GetByDoctorAsync(It.IsAny<Guid>(), It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetAsync_CountsEachStatusAndIgnoresCancelledAndRejected()
    {
        ArrangeToday(
            Make(AppointmentStatus.Pending, 9),
            Make(AppointmentStatus.Confirmed, 10),
            Make(AppointmentStatus.CheckedIn, 11),
            Make(AppointmentStatus.InProgress, 12),
            Make(AppointmentStatus.Completed, 13),
            Make(AppointmentStatus.NoShow, 14),
            Make(AppointmentStatus.Cancelled, 15),
            Make(AppointmentStatus.Rejected, 16),
            Make(AppointmentStatus.Confirmed, 17, isActive: false));
        var service = CreateService();

        var result = await service.GetAsync(Day, null);

        Assert.Equal(6, result.Total);
        Assert.Equal(2, result.Scheduled);
        Assert.Equal(1, result.Waiting);
        Assert.Equal(1, result.InProgress);
        Assert.Equal(1, result.Completed);
        Assert.Equal(1, result.NoShow);
        Assert.Equal(6, result.Today.Count);
    }

    [Fact]
    public async Task GetAsync_UsesTheDoctorOfTheSignedInAccountOnly()
    {
        ArrangeToday();
        var service = CreateService();

        var result = await service.GetAsync(Day, null);

        Assert.Equal(_doctorId, result.DoctorId);
        _appointments.Verify(x => x.GetByDoctorAsync(It.Is<Guid>(id => id != _doctorId), It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetAsync_OrdersTodayByStartTime_AndMapsPatientQueueAndReference()
    {
        var late = Make(AppointmentStatus.CheckedIn, 15);
        var early = Make(AppointmentStatus.CheckedIn, 9);
        early.ReferenceNumber = 1007;
        early.QueueTicket = new QueueTicket { QueueNumber = 3, Status = QueueStatus.Waiting };
        ArrangeToday(late, early);
        var service = CreateService();

        var result = await service.GetAsync(Day, null);

        Assert.Equal(new[] { early.Id, late.Id }, result.Today.Select(x => x.AppointmentId).ToArray());
        var first = result.Today[0];
        Assert.Equal("Patient 9", first.PatientName);
        Assert.Equal(109, first.PatientNumber);
        Assert.Equal("Main", first.BranchName);
        Assert.Equal("MC-1007", first.ReferenceNumber);
        Assert.Equal(3, first.QueueNumber);
        Assert.Equal(QueueStatus.Waiting, first.QueueStatus);
        Assert.Null(result.Today[1].ReferenceNumber);
        Assert.Null(result.Today[1].QueueNumber);
    }

    [Fact]
    public async Task GetAsync_ChecksForARecordedVisitOnlyWhereItMatters()
    {
        var waiting = Make(AppointmentStatus.CheckedIn, 9);
        var inProgress = Make(AppointmentStatus.InProgress, 10);
        var confirmed = Make(AppointmentStatus.Confirmed, 11);
        ArrangeToday(waiting, inProgress, confirmed);
        _records.Setup(x => x.HasVisitForAppointmentAsync(inProgress.Id, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _records.Setup(x => x.HasVisitForAppointmentAsync(waiting.Id, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        var service = CreateService();

        var result = await service.GetAsync(Day, null);

        Assert.True(result.Today.Single(x => x.AppointmentId == inProgress.Id).HasVisit);
        Assert.False(result.Today.Single(x => x.AppointmentId == waiting.Id).HasVisit);
        _records.Verify(x => x.HasVisitForAppointmentAsync(confirmed.Id, It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetAsync_ReturnsTheFollowingSevenDaysAsUpcoming()
    {
        var from = Day.ToDateTime(TimeOnly.MinValue);
        var upcoming = Make(AppointmentStatus.Confirmed, 10);
        _appointments
            .Setup(x => x.GetByDoctorAsync(_doctorId, from, from.AddDays(1), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Appointment>());
        _appointments
            .Setup(x => x.GetByDoctorAsync(_doctorId, from.AddDays(1), from.AddDays(8), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { upcoming, Make(AppointmentStatus.Cancelled, 11) });
        var service = CreateService();

        var result = await service.GetAsync(Day, null);

        Assert.Equal(upcoming.Id, Assert.Single(result.Upcoming).AppointmentId);
    }

    [Fact]
    public async Task GetAsync_PassesTheBranchFilterToTheRepository()
    {
        var branchId = Guid.NewGuid();
        ArrangeToday();
        var service = CreateService();

        await service.GetAsync(Day, branchId);

        var from = Day.ToDateTime(TimeOnly.MinValue);
        _appointments.Verify(x => x.GetByDoctorAsync(_doctorId, from, from.AddDays(1), branchId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetAsync_WithoutDate_DefaultsToToday()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var from = today.ToDateTime(TimeOnly.MinValue);
        _appointments
            .Setup(x => x.GetByDoctorAsync(_doctorId, from, from.AddDays(1), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Appointment>());
        _appointments
            .Setup(x => x.GetByDoctorAsync(_doctorId, from.AddDays(1), from.AddDays(8), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Appointment>());
        var service = CreateService();

        var result = await service.GetAsync(null, null);

        Assert.Equal(today, result.Date);
    }
}
