using MedCare.Application.Common.Interfaces;
using MedCare.Application.Users.DTOs;
using MedCare.Application.Users.Interfaces;
using MedCare.Application.Users.Services;
using MedCare.Domain.Users;
using Moq;

namespace Tests.Users;

public class AuthServiceTests
{
    private readonly Mock<IUserRepository> _userRepositoryMock;
    private readonly Mock<IUserPasswordHasher> _passwordHasherMock;
    private readonly Mock<IAccessTokenGenerator> _tokenGeneratorMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;

    private readonly AuthService _authService;

    public AuthServiceTests()
    {
        _userRepositoryMock = new Mock<IUserRepository>();
        _passwordHasherMock = new Mock<IUserPasswordHasher>();
        _tokenGeneratorMock = new Mock<IAccessTokenGenerator>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();

        _unitOfWorkMock
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        _authService = new AuthService(
            _userRepositoryMock.Object,
            _passwordHasherMock.Object,
            _tokenGeneratorMock.Object,
            _unitOfWorkMock.Object);
    }

    [Fact]
    public async Task LoginAsync_ShouldReturnNull_WhenCredentialsAreEmpty()
    {
        var dto = new LoginRequestDto
        {
            UserName = " ",
            Password = "password"
        };

        var result = await _authService.LoginAsync(dto);

        Assert.Null(result);

        _userRepositoryMock.Verify(
            x => x.GetByUserNameAsync(
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _tokenGeneratorMock.Verify(
            x => x.GenerateToken(
                It.IsAny<User>(),
                It.IsAny<IReadOnlyCollection<string>>(),
                It.IsAny<IReadOnlyCollection<string>>()),
            Times.Never);
    }

    [Fact]
    public async Task LoginAsync_ShouldReturnNull_WhenUserDoesNotExist()
    {
        _userRepositoryMock
            .Setup(x => x.GetByUserNameAsync(
                "admin",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        var result = await _authService.LoginAsync(
            new LoginRequestDto
            {
                UserName = "admin",
                Password = "password"
            });

        Assert.Null(result);

        _passwordHasherMock.Verify(
            x => x.VerifyPassword(
                It.IsAny<User>(),
                It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task LoginAsync_ShouldReturnNull_WhenUserIsInactive()
    {
        var user = CreateUser();
        user.IsActive = false;

        _userRepositoryMock
            .Setup(x => x.GetByUserNameAsync(
                "admin",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        var result = await _authService.LoginAsync(
            new LoginRequestDto
            {
                UserName = "admin",
                Password = "password"
            });

        Assert.Null(result);

        _passwordHasherMock.Verify(
            x => x.VerifyPassword(
                It.IsAny<User>(),
                It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task LoginAsync_ShouldReturnNull_WhenUserIsLocked()
    {
        var user = CreateUser();
        user.IsLocked = true;

        _userRepositoryMock
            .Setup(x => x.GetByUserNameAsync(
                "admin",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        var result = await _authService.LoginAsync(
            new LoginRequestDto
            {
                UserName = "admin",
                Password = "password"
            });

        Assert.Null(result);

        _passwordHasherMock.Verify(
            x => x.VerifyPassword(
                It.IsAny<User>(),
                It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task LoginAsync_ShouldReturnNull_WhenPasswordIsIncorrect()
    {
        var user = CreateUser();

        _userRepositoryMock
            .Setup(x => x.GetByUserNameAsync(
                "admin",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _passwordHasherMock
            .Setup(x => x.VerifyPassword(user, "wrong-password"))
            .Returns(false);

        var result = await _authService.LoginAsync(
            new LoginRequestDto
            {
                UserName = "admin",
                Password = "wrong-password"
            });

        Assert.Null(result);

        _tokenGeneratorMock.Verify(
            x => x.GenerateToken(
                It.IsAny<User>(),
                It.IsAny<IReadOnlyCollection<string>>(),
                It.IsAny<IReadOnlyCollection<string>>()),
            Times.Never);

        _unitOfWorkMock.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task LoginAsync_ShouldReturnTokenAndActivePermissions_WhenCredentialsAreValid()
    {
        var user = CreateUser();

        var activeAdminRole = new Role
        {
            Name = "Admin",
            IsActive = true
        };

        var activeReceptionRole = new Role
        {
            Name = "Reception",
            IsActive = true
        };

        var inactiveRole = new Role
        {
            Name = "InactiveRole",
            IsActive = false
        };

        var patientsView = new Permission
        {
            Code = "Patients.View",
            IsActive = true
        };

        var patientsEdit = new Permission
        {
            Code = "Patients.Edit",
            IsActive = false
        };

        var appointmentsView = new Permission
        {
            Code = "Appointments.View",
            IsActive = true
        };

        var inactiveRolePermission = new Permission
        {
            Code = "InactiveRole.Permission",
            IsActive = true
        };

        activeAdminRole.RolePermissions.Add(new RolePermission
        {
            Permission = patientsView
        });

        activeAdminRole.RolePermissions.Add(new RolePermission
        {
            Permission = patientsEdit
        });

        activeReceptionRole.RolePermissions.Add(new RolePermission
        {
            Permission = patientsView
        });

        activeReceptionRole.RolePermissions.Add(new RolePermission
        {
            Permission = appointmentsView
        });

        inactiveRole.RolePermissions.Add(new RolePermission
        {
            Permission = inactiveRolePermission
        });

        user.UserRoles.Add(new UserRole { Role = activeAdminRole });
        user.UserRoles.Add(new UserRole { Role = activeReceptionRole });
        user.UserRoles.Add(new UserRole { Role = inactiveRole });

        var tokenResult = new AccessTokenResult
        {
            Token = "test-access-token",
            ExpiresAt = DateTime.UtcNow.AddMinutes(30)
        };

        _userRepositoryMock
            .Setup(x => x.GetByUserNameAsync(
                "admin",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _passwordHasherMock
            .Setup(x => x.VerifyPassword(user, "password"))
            .Returns(true);

        _tokenGeneratorMock
            .Setup(x => x.GenerateToken(
                user,
                It.IsAny<IReadOnlyCollection<string>>(),
                It.IsAny<IReadOnlyCollection<string>>()))
            .Returns(tokenResult);

        var result = await _authService.LoginAsync(
            new LoginRequestDto
            {
                UserName = " admin ",
                Password = "password"
            });

        Assert.NotNull(result);

        Assert.Equal(user.Id, result.UserId);
        Assert.Equal("admin", result.UserName);
        Assert.Equal(user.FullName, result.FullName);
        Assert.Equal("test-access-token", result.AccessToken);

        Assert.Equal(
            new[] { "Admin", "Reception" },
            result.Roles);

        Assert.Equal(
            new[] { "Patients.View", "Appointments.View" },
            result.Permissions);

        Assert.NotNull(user.LastLoginAt);

        _tokenGeneratorMock.Verify(
            x => x.GenerateToken(
                user,
                It.Is<IReadOnlyCollection<string>>(
                    roles => roles.SequenceEqual(
                        new[] { "Admin", "Reception" })),
                It.Is<IReadOnlyCollection<string>>(
                    permissions => permissions.SequenceEqual(
                        new[] { "Patients.View", "Appointments.View" }))),
            Times.Once);

        _unitOfWorkMock.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private static User CreateUser()
    {
        return new User
        {
            UserName = "admin",
            FullName = "System Administrator",
            PasswordHash = "hashed-password",
            IsActive = true,
            IsLocked = false
        };
    }
}
