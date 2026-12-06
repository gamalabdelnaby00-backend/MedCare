using MedCare.Application.Users.Interfaces;
using MedCare.Domain.Users;
using MedCare.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace MedCare.Infrastructure.Security;

public class AdminAccountInitializer
{
    private readonly MedCareDbContext _context;
    private readonly IUserPasswordHasher _passwordHasher;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AdminAccountInitializer> _logger;
    public AdminAccountInitializer(MedCareDbContext context,IUserPasswordHasher passwordHasher,IConfiguration configuration,ILogger<AdminAccountInitializer> logger)
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        if (!_configuration.GetValue<bool>("BootstrapAdmin:Enabled"))
            return;

        var userName = _configuration["BootstrapAdmin:UserName"]?.Trim();
        var fullName = _configuration["BootstrapAdmin:FullName"]?.Trim();
        var password = _configuration["BootstrapAdmin:Password"];

        if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(password) || password.Length < 3 || password == "REPLACE_WITH_A_STRONG_UNIQUE_PASSWORD")
        {
            throw new InvalidOperationException("Bootstrap Admin settings are missing or invalid. Check User Secrets configuration.");
        }

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        var adminRole = await _context.Roles.FirstOrDefaultAsync(x => x.Name == "Admin", cancellationToken);

        if (adminRole is null)
        {
            adminRole = new Role
            {
                Name = "Admin",
                Description = "System Administrator"
            };

            await _context.Roles.AddAsync(adminRole, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
        }
        else if (!adminRole.IsActive)
        {
            throw new InvalidOperationException("The Admin role exists but is inactive.");
        }

        var adminUser = await _context.Users.FirstOrDefaultAsync(x => x.UserName == userName, cancellationToken);

        var userCreated = false;

        if (adminUser is null)
        {
            adminUser = new User
            {
                UserName = userName,
                FullName = fullName,
                PasswordHash = _passwordHasher.HashPassword(
                    new User
                    {
                        UserName = userName,
                        FullName = fullName
                    },
                    password),
                IsLocked = false,
                IsActive = true
            };

            await _context.Users.AddAsync(adminUser, cancellationToken);
            userCreated = true;

            await _context.SaveChangesAsync(cancellationToken);
        }
        else if (!adminUser.IsActive)
        {
            throw new InvalidOperationException("The Bootstrap Admin user exists but is inactive.");
        }

        var hasAdminRole = await _context.UserRoles.AnyAsync(x => x.UserId == adminUser.Id && x.RoleId == adminRole.Id,cancellationToken);

        if (!hasAdminRole)
        {
            await _context.UserRoles.AddAsync(
                new UserRole
                {
                    UserId = adminUser.Id,
                    RoleId = adminRole.Id
                },cancellationToken);
        }

        var (newPermissionCount, newGrantCount) = await EnsurePermissionCatalogAsync(adminRole, cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        _logger.LogInformation("Admin initialization completed. UserCreated: {UserCreated}, NewPermissions: {PermissionCount}, NewRolePermissions: {RolePermissionCount}",
            userCreated,
            newPermissionCount,
            newGrantCount);
    }

    /// <summary>
    /// Keeps the permission catalogue and the Admin role's grants in step with the code. Safe to run at every start-up:
    /// it only adds what is missing and never creates users or changes passwords, so it works even when the
    /// one-time admin bootstrap is switched off. Without it, permissions added in a new version would never reach the
    /// database (the Roles screen could not offer them and the Admin role would not hold them).
    /// </summary>
    public async Task SyncPermissionsAsync(CancellationToken cancellationToken = default)
    {
        var adminRole = await _context.Roles.FirstOrDefaultAsync(x => x.Name == "Admin" && x.IsActive, cancellationToken);
        if (adminRole is null)
            return; // First run: the bootstrap creates the role and grants everything.

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        var (newPermissionCount, newGrantCount) = await EnsurePermissionCatalogAsync(adminRole, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        if (newPermissionCount > 0 || newGrantCount > 0)
            _logger.LogInformation("Permission catalogue synced. NewPermissions: {PermissionCount}, NewRolePermissions: {RolePermissionCount}", newPermissionCount, newGrantCount);
    }

    private async Task<(int NewPermissions, int NewGrants)> EnsurePermissionCatalogAsync(Role adminRole, CancellationToken cancellationToken)
    {
        var permissions = new List<Permission>
        {
            new() { Code = "Clinics.View", Name = "View Clinics", Module = "Clinics" },
            new() { Code = "Clinics.Create", Name = "Create Clinics", Module = "Clinics" },
            new() { Code = "Clinics.Update", Name = "Update Clinics", Module = "Clinics" },

            new() { Code = "Branches.View", Name = "View Branches", Module = "Branches" },
            new() { Code = "Branches.Create", Name = "Create Branches", Module = "Branches" },
            new() { Code = "Branches.Update", Name = "Update Branches", Module = "Branches" },

            new() { Code = "Doctors.View", Name = "View Doctors", Module = "Doctors" },
            new() { Code = "Doctors.Create", Name = "Create Doctors", Module = "Doctors" },
            new() { Code = "Specialties.Manage", Name = "Manage Departments and Specialties", Module = "Clinics" },
            new() { Code = "Doctors.Update", Name = "Update Doctors", Module = "Doctors" },

            new() { Code = "Patients.View", Name = "View Patients", Module = "Patients" },
            new() { Code = "Patients.Create", Name = "Create Patients", Module = "Patients" },
            new() { Code = "Patients.Update", Name = "Update Patients", Module = "Patients" },

            new() { Code = "Appointments.View", Name = "View Appointments", Module = "Appointments" },
            new() { Code = "Appointments.Create", Name = "Create Appointments", Module = "Appointments" },
            new() { Code = "Appointments.Confirm", Name = "Confirm Appointments", Module = "Appointments" },
            new() { Code = "Appointments.Reject", Name = "Reject Appointments", Module = "Appointments" },
            new() { Code = "Appointments.Cancel", Name = "Cancel Appointments", Module = "Appointments" },
            new() { Code = "Appointments.CheckIn", Name = "Check In Appointments", Module = "Appointments" },
            new() { Code = "Appointments.Complete", Name = "Complete Appointments", Module = "Appointments" },
            new() { Code = "Appointments.NoShow", Name = "Mark Appointments as No-Show", Module = "Appointments" },
            new() { Code = "Appointments.Reschedule", Name = "Reschedule Appointments", Module = "Appointments" },
            new() { Code = "Appointments.Start", Name = "Start Consultation", Module = "Appointments" },
            new() { Code = "DoctorWorkspace.View", Name = "View Doctor Workspace", Module = "Doctors" },
            new() { Code = "FollowUps.View", Name = "View Follow-ups", Module = "FollowUps" },
            new() { Code = "FollowUps.Create", Name = "Request Follow-ups", Module = "FollowUps" },
            new() { Code = "FollowUps.Manage", Name = "Close and Cancel Follow-ups", Module = "FollowUps" },

            new() { Code = "Schedules.View", Name = "View Schedules", Module = "Schedules" },
            new() { Code = "Schedules.Manage", Name = "Manage Schedules", Module = "Schedules" },

            new() { Code = "Services.View", Name = "View Services", Module = "Services" },
            new() { Code = "Services.Manage", Name = "Manage Services", Module = "Services" },

            new() { Code = "Queues.View", Name = "View Queues", Module = "Queues" },
            new() { Code = "Queues.Manage", Name = "Manage Queues", Module = "Queues" },

            new() { Code = "MedicalRecords.View", Name = "View Medical Records", Module = "MedicalRecords" },
            new() { Code = "MedicalRecords.Manage", Name = "Manage Medical Records", Module = "MedicalRecords" },
            new() { Code = "MedicalVisits.Create", Name = "Create Medical Visits", Module = "MedicalRecords" },
            new() { Code = "MedicalRecords.Prescriptions.Manage", Name = "Manage Prescriptions", Module = "MedicalRecords" },
            new() { Code = "MedicalRecords.LabOrders.Manage", Name = "Manage Lab Orders", Module = "MedicalRecords" },
            new() { Code = "MedicalRecords.Attachments.View", Name = "View Medical Attachments", Module = "MedicalRecords" },
            new() { Code = "MedicalRecords.Attachments.Manage", Name = "Manage Medical Attachments", Module = "MedicalRecords" },

            new() { Code = "Payments.View", Name = "View Payments", Module = "Payments" },
            new() { Code = "Payments.Manage", Name = "Manage Payments", Module = "Payments" },
            new() { Code = "Payments.Confirm", Name = "Confirm Manual Payments", Module = "Payments" },
            new() { Code = "Payments.Refund", Name = "Refund Payments", Module = "Payments" },

            new() { Code = "Notifications.View", Name = "View Notifications", Module = "Notifications" },
            new() { Code = "Notifications.Manage", Name = "Manage Notifications", Module = "Notifications" },

            new() { Code = "Users.View", Name = "View Users", Module = "Users" },
            new() { Code = "Users.Manage", Name = "Manage Users", Module = "Users" },

            new() { Code = "Roles.View", Name = "View Roles", Module = "Roles" },
            new() { Code = "Roles.Manage", Name = "Manage Roles", Module = "Roles" },

            new() { Code = "Permissions.View", Name = "View Permissions", Module = "Permissions" },
            new() { Code = "Permissions.Manage", Name = "Manage Permissions", Module = "Permissions" },

            new() { Code = "AuditLogs.View", Name = "View Audit Logs", Module = "AuditLogs" },
            new() { Code = "Settings.Manage", Name = "Manage Settings", Module = "Settings" }
        };

        var permissionCodes = permissions.Select(x => x.Code).ToList();

        var existingPermissions = await _context.Permissions.Where(x => permissionCodes.Contains(x.Code)).ToListAsync(cancellationToken);

        var existingCodes = existingPermissions.Select(x => x.Code).ToHashSet();

        var missingPermissions = permissions.Where(x => !existingCodes.Contains(x.Code)).ToList();

        if (missingPermissions.Count > 0)
        {
            await _context.Permissions.AddRangeAsync(missingPermissions,cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
        }

        var allPermissions = await _context.Permissions.Where(x => permissionCodes.Contains(x.Code)).ToListAsync(cancellationToken);

        var assignedPermissionIds = await _context.RolePermissions
            .Where(x => x.RoleId == adminRole.Id)
            .Select(x => x.PermissionId)
            .ToListAsync(cancellationToken);

        var missingRolePermissions = allPermissions
            .Where(x => !assignedPermissionIds.Contains(x.Id))
            .Select(x => new RolePermission
            {
                RoleId = adminRole.Id,
                PermissionId = x.Id
            })
            .ToList();

        if (missingRolePermissions.Count > 0)
        {
            await _context.RolePermissions.AddRangeAsync(
                missingRolePermissions,
                cancellationToken);
        }

        return (missingPermissions.Count, missingRolePermissions.Count);
    }
}
