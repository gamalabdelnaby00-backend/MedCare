using MedCare.Application.Appointments.Interfaces;
using MedCare.Application.Appointments.Services;
using MedCare.Application.Clinics.Interfaces;
using MedCare.Application.Clinics.Services;
using MedCare.Application.Doctors.Interfaces;
using MedCare.Application.Doctors.Services;
using MedCare.Application.Patients.Interfaces;
using MedCare.Application.Patients.Services;
using MedCare.Application.MedicalRecords.Interfaces;
using MedCare.Application.MedicalRecords.Services;
using MedCare.Application.Schedules.Interfaces;
using MedCare.Application.Schedules.Services;
using MedCare.Application.Services;
using MedCare.Application.Services.Interfaces;
using MedCare.Application.Users.Interfaces;
using MedCare.Application.Users.Services;
using MedCare.Application.Administration.Interfaces;
using MedCare.Application.Administration.Services;
using MedCare.Application.AuditLogs.Interfaces;
using MedCare.Application.AuditLogs.Services;
using MedCare.Application.Clinics.BranchSpecialties.Interfaces;
using MedCare.Application.Clinics.BranchSpecialties.Services;
using MedCare.Application.Notifications.Interfaces;
using MedCare.Application.Notifications.Services;
using MedCare.Application.Payments.Interfaces;
using MedCare.Application.Payments.Services;
using MedCare.Application.Settings.Interfaces;
using MedCare.Application.Settings.Services;
using Microsoft.Extensions.DependencyInjection;

namespace MedCare.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IPatientService, PatientService>();
        services.AddScoped<IMedicalRecordService, MedicalRecordService>();
        services.AddScoped<IAppointmentService, AppointmentService>();
        services.AddScoped<MedCare.Application.Queues.Interfaces.IQueueService, MedCare.Application.Queues.Services.QueueService>();
        services.AddScoped<MedCare.Application.DoctorWorkspace.Interfaces.IDoctorWorkspaceService, MedCare.Application.DoctorWorkspace.Services.DoctorWorkspaceService>();
        services.AddScoped<MedCare.Application.Clinics.Structure.Interfaces.IClinicStructureService, MedCare.Application.Clinics.Structure.Services.ClinicStructureService>();
        services.AddScoped<MedCare.Application.FollowUps.Interfaces.IFollowUpService, MedCare.Application.FollowUps.Services.FollowUpService>();
        services.AddScoped<IBranchService, BranchService>();
        services.AddScoped<IClinicService, ClinicService>();
        services.AddScoped<IDoctorService, DoctorService>();
        services.AddScoped<IClinicCatalogService, ClinicCatalogService>();
        services.AddScoped<IBranchServiceCatalog, BranchServiceCatalog>();
        services.AddScoped<IScheduleDayService, ScheduleDayService>();
        services.AddScoped<IScheduleBreakService, ScheduleBreakService>();
        services.AddScoped<IScheduleExceptionService, ScheduleExceptionService>();
        services.AddScoped<IScheduleAvailabilityService, ScheduleAvailabilityService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IAdministrationService, AdministrationService>();
        services.AddScoped<IAuditLogQueryService, AuditLogQueryService>();
        services.AddScoped<IBranchSpecialtyService, BranchSpecialtyService>();
        services.AddScoped<ILabOrderService, LabOrderService>();
        services.AddScoped<IMedicalAttachmentService, MedicalAttachmentService>();
        services.AddScoped<IPrescriptionService, PrescriptionService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IPaymentManagementService, PaymentManagementService>();
        services.AddScoped<IClinicSettingsService, ClinicSettingsService>();

        return services;
    }
}
