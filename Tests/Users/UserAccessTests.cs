using MedCare.Application.Administration.Interfaces;
using MedCare.Application.Administration.Services;
using MedCare.Application.Common.Interfaces;
using MedCare.Application.Users.Interfaces;
using MedCare.Domain.Clinics;
using MedCare.Domain.Doctors;
using MedCare.Domain.Users;
using Moq;

namespace Tests.Users;

public class UserAccessTests
{
    private readonly Mock<IAdministrationRepository> _repository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();

    private AdministrationService CreateService()
    {
        _unitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        return new AdministrationService(_repository.Object, Mock.Of<IUserPasswordHasher>(), _unitOfWork.Object);
    }

    private User ArrangeUser()
    {
        var user = new User { Id = Guid.NewGuid(), UserName = "doctor1", FullName = "Doctor One" };
        _repository.Setup(x => x.GetUserAsync(user.Id, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        return user;
    }

    private Doctor ArrangeDoctor(bool isActive = true, bool linkedToAnother = false)
    {
        var doctor = new Doctor { Id = Guid.NewGuid(), FullName = "Dr Strange", IsActive = isActive };
        _repository.Setup(x => x.GetDoctorAsync(doctor.Id, It.IsAny<CancellationToken>())).ReturnsAsync(doctor);
        _repository.Setup(x => x.DoctorLinkedToAnotherUserAsync(doctor.Id, It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(linkedToAnother);
        return doctor;
    }

    private Branch ArrangeBranch()
    {
        return new Branch { Id = Guid.NewGuid(), Name = "Main", IsActive = true };
    }

    private void ArrangeBranches(params Branch[] branches)
    {
        _repository
            .Setup(x => x.GetActiveBranchesByIdsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(branches);
    }

    // ---------- doctor link ----------

    [Fact]
    public async Task SetUserDoctorAsync_LinksAnActiveFreeDoctor()
    {
        var user = ArrangeUser();
        var doctor = ArrangeDoctor();

        await CreateService().SetUserDoctorAsync(user.Id, doctor.Id);

        Assert.Equal(doctor.Id, user.DoctorId);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SetUserDoctorAsync_NullRemovesTheLink()
    {
        var user = ArrangeUser();
        user.DoctorId = Guid.NewGuid();

        await CreateService().SetUserDoctorAsync(user.Id, null);

        Assert.Null(user.DoctorId);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SetUserDoctorAsync_UnknownUser_Throws()
    {
        _repository.Setup(x => x.GetUserAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((User?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => CreateService().SetUserDoctorAsync(Guid.NewGuid(), Guid.NewGuid()));
    }

    [Fact]
    public async Task SetUserDoctorAsync_UnknownDoctor_Throws()
    {
        var user = ArrangeUser();
        _repository.Setup(x => x.GetDoctorAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((Doctor?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => CreateService().SetUserDoctorAsync(user.Id, Guid.NewGuid()));
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SetUserDoctorAsync_InactiveDoctor_Throws()
    {
        var user = ArrangeUser();
        var doctor = ArrangeDoctor(isActive: false);

        await Assert.ThrowsAsync<InvalidOperationException>(() => CreateService().SetUserDoctorAsync(user.Id, doctor.Id));
        Assert.Null(user.DoctorId);
    }

    [Fact]
    public async Task SetUserDoctorAsync_DoctorAlreadyLinkedToAnotherUser_ThrowsAndKeepsCurrentLink()
    {
        var user = ArrangeUser();
        var existing = Guid.NewGuid();
        user.DoctorId = existing;
        var doctor = ArrangeDoctor(linkedToAnother: true);

        await Assert.ThrowsAsync<InvalidOperationException>(() => CreateService().SetUserDoctorAsync(user.Id, doctor.Id));

        Assert.Equal(existing, user.DoctorId);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    // ---------- branch access ----------

    [Fact]
    public async Task SetUserBranchesAsync_AddsActiveAssignmentsWithOnePrimary()
    {
        var user = ArrangeUser();
        var main = ArrangeBranch();
        var second = ArrangeBranch();
        ArrangeBranches(main, second);

        await CreateService().SetUserBranchesAsync(user.Id, new[] { main.Id, second.Id }, second.Id);

        Assert.Equal(2, user.UserBranches.Count);
        Assert.All(user.UserBranches, x => Assert.True(x.IsActive));
        Assert.Equal(second.Id, Assert.Single(user.UserBranches, x => x.IsPrimary).BranchId);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SetUserBranchesAsync_PrimaryOutsideTheSelection_FallsBackToTheFirstBranch()
    {
        var user = ArrangeUser();
        var main = ArrangeBranch();
        ArrangeBranches(main);

        await CreateService().SetUserBranchesAsync(user.Id, new[] { main.Id }, Guid.NewGuid());

        Assert.True(Assert.Single(user.UserBranches).IsPrimary);
    }

    [Fact]
    public async Task SetUserBranchesAsync_DeactivatesRemovedBranchesAndReactivatesReturningOnes()
    {
        var user = ArrangeUser();
        var kept = ArrangeBranch();
        var removed = ArrangeBranch();
        var returning = ArrangeBranch();
        user.UserBranches.Add(new UserBranch { UserId = user.Id, BranchId = kept.Id, IsActive = true, IsPrimary = true });
        user.UserBranches.Add(new UserBranch { UserId = user.Id, BranchId = removed.Id, IsActive = true });
        user.UserBranches.Add(new UserBranch { UserId = user.Id, BranchId = returning.Id, IsActive = false });
        ArrangeBranches(kept, returning);

        await CreateService().SetUserBranchesAsync(user.Id, new[] { kept.Id, returning.Id }, kept.Id);

        Assert.Equal(3, user.UserBranches.Count);
        Assert.False(user.UserBranches.Single(x => x.BranchId == removed.Id).IsActive);
        Assert.False(user.UserBranches.Single(x => x.BranchId == removed.Id).IsPrimary);
        Assert.True(user.UserBranches.Single(x => x.BranchId == returning.Id).IsActive);
        Assert.True(user.UserBranches.Single(x => x.BranchId == kept.Id).IsPrimary);
    }

    [Fact]
    public async Task SetUserBranchesAsync_EmptySelection_RemovesAllAccess()
    {
        var user = ArrangeUser();
        var branch = ArrangeBranch();
        user.UserBranches.Add(new UserBranch { UserId = user.Id, BranchId = branch.Id, IsActive = true, IsPrimary = true });

        await CreateService().SetUserBranchesAsync(user.Id, Array.Empty<Guid>(), null);

        var assignment = Assert.Single(user.UserBranches);
        Assert.False(assignment.IsActive);
        Assert.False(assignment.IsPrimary);
    }

    [Fact]
    public async Task SetUserBranchesAsync_UnknownOrInactiveBranch_Throws()
    {
        var user = ArrangeUser();
        var known = ArrangeBranch();
        ArrangeBranches(known); // the repository only returns one of the two requested ids

        await Assert.ThrowsAsync<ArgumentException>(() =>
            CreateService().SetUserBranchesAsync(user.Id, new[] { known.Id, Guid.NewGuid() }, null));

        Assert.Empty(user.UserBranches);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SetUserBranchesAsync_DuplicateIds_AreCollapsed()
    {
        var user = ArrangeUser();
        var branch = ArrangeBranch();
        ArrangeBranches(branch);

        await CreateService().SetUserBranchesAsync(user.Id, new[] { branch.Id, branch.Id }, null);

        Assert.Single(user.UserBranches);
    }

    [Fact]
    public async Task SetUserBranchesAsync_UnknownUser_Throws()
    {
        _repository.Setup(x => x.GetUserAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((User?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            CreateService().SetUserBranchesAsync(Guid.NewGuid(), Array.Empty<Guid>(), null));
    }

    // ---------- user listing exposes the access data ----------

    [Fact]
    public async Task GetUsersAsync_ReturnsActiveBranchesAndDoctorName()
    {
        var branch = new Branch { Id = Guid.NewGuid(), Name = "Nasr City", IsActive = true };
        var doctor = new Doctor { Id = Guid.NewGuid(), FullName = "Dr Strange" };
        var user = new User { Id = Guid.NewGuid(), UserName = "doc", FullName = "Doc", DoctorId = doctor.Id, Doctor = doctor };
        user.UserBranches.Add(new UserBranch { UserId = user.Id, BranchId = branch.Id, Branch = branch, IsActive = true });
        user.UserBranches.Add(new UserBranch { UserId = user.Id, BranchId = Guid.NewGuid(), Branch = new Branch { Name = "Old" }, IsActive = false });
        _repository.Setup(x => x.GetUsersAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new[] { user });

        var result = Assert.Single(await CreateService().GetUsersAsync());

        Assert.Equal(doctor.Id, result.DoctorId);
        Assert.Equal("Dr Strange", result.DoctorName);
        Assert.Equal(new[] { "Nasr City" }, result.Branches);
        Assert.Equal(new[] { branch.Id }, result.BranchIds);
    }
}
