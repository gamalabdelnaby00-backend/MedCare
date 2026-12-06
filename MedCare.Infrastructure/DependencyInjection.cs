using MedCare.Application.Appointments.Interfaces;
using MedCare.Application.Administration.Interfaces;
using MedCare.Application.AuditLogs.Interfaces;
using MedCare.Application.Clinics.BranchSpecialties.Interfaces;
using MedCare.Application.Clinics.Interfaces;
using MedCare.Application.Common.Interfaces;
using MedCare.Application.Doctors.Interfaces;
using MedCare.Application.MedicalRecords.Interfaces;
using MedCare.Application.Notifications.Interfaces;
using MedCare.Application.Payments.Interfaces;
using MedCare.Application.PublicPortal.Interfaces;
using MedCare.Application.Reports.Interfaces;
using MedCare.Application.Settings.Interfaces;
using MedCare.Application.Patients.Interfaces;
using MedCare.Application.Queues.Interfaces;
using MedCare.Application.Schedules.Interfaces;
using MedCare.Application.Services.Interfaces;
using MedCare.Application.Users.Interfaces;
using MedCare.Infrastructure.Data;
using MedCare.Infrastructure.Repositories;
using MedCare.Infrastructure.Notifications;
using MedCare.Infrastructure.PublicPortal;
using MedCare.Infrastructure.Reports;
using MedCare.Infrastructure.Storage;
using MedCare.Infrastructure.Security;
using MedCare.Infrastructure.Payments;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MedCare.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Connection string 'DefaultConnection' was not found.");
        }

        var sqlConnectionString = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(connectionString)
        {
            ConnectTimeout = 60
        }.ConnectionString;

        services.AddHttpContextAccessor();
        services.AddScoped<MedCare.Application.Common.Interfaces.ICurrentUserService, MedCare.Infrastructure.Security.CurrentUserService>();
        services.AddDbContext<MedCareDbContext>(options => options.UseSqlServer(sqlConnectionString));

        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<MedCareDbContext>());

        services.AddScoped<IClinicRepository, ClinicRepository>();
        services.AddScoped<IBranchRepository, BranchRepository>();
        services.AddScoped<IPatientRepository, PatientRepository>();
        services.AddScoped<IAppointmentRepository, AppointmentRepository>();
        services.AddScoped<IScheduleRepository, ScheduleRepository>();
        services.AddScoped<IMedicalRecordRepository, MedicalRecordRepository>();
        services.AddScoped<IQueueRepository, QueueRepository>();
        services.AddScoped<IBranchServiceRepository, BranchServiceRepository>();
        services.AddScoped<IDoctorRepository, DoctorRepository>();
        services.AddScoped<IClinicServiceRepository, ClinicServiceRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IUserPasswordHasher, UserPasswordHasher>();
        services.AddScoped<IAccessTokenGenerator, JwtTokenGenerator>();
        services.AddScoped<AdminAccountInitializer>();

        // Administration, audit, branch specialties and clinic settings.
        services.AddScoped<IAdministrationRepository, AdministrationRepository>();
        services.AddScoped<IAuditLogQueryRepository, AuditLogQueryRepository>();
        services.AddScoped<IBranchSpecialtyRepository, BranchSpecialtyRepository>();
        services.AddScoped<MedCare.Application.Clinics.Structure.Interfaces.IClinicStructureRepository, ClinicStructureRepository>();
        services.AddScoped<MedCare.Application.FollowUps.Interfaces.IFollowUpRepository, FollowUpRepository>();
        services.AddScoped<IClinicSettingsRepository, ClinicSettingsRepository>();

        // Medical records and attachments.
        services.AddScoped<IMedicalAttachmentRepository, MedicalAttachmentRepository>();
        services.AddScoped<IPrescriptionRepository, PrescriptionRepository>();
        services.AddScoped<ILabOrderRepository, LabOrderRepository>();
        services.AddScoped<IMedicalFileStorage, LocalMedicalFileStorage>();

        // Payments.
        services.AddScoped<IInvoiceRepository, InvoiceRepository>();
        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddScoped<IPaymentRefundRepository, PaymentRefundRepository>();
        services.AddScoped<IPaymentAppointmentRepository, PaymentAppointmentRepository>();
        services.AddHttpClient<IPaymobPaymentService, PaymobPaymentService>();

        // Notifications and public portal.
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<IBranchNotificationRecipientRepository, BranchNotificationRecipientRepository>();
        services.Configure<NotificationProviderOptions>(configuration.GetSection(NotificationProviderOptions.SectionName));
        services.AddHttpClient<INotificationChannelProvider, HttpNotificationChannelProvider>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(20);
        });
        services.AddHostedService<NotificationDeliveryWorker>();
        services.AddScoped<IPublicPortalService, PublicPortalService>();
        services.AddScoped<IReportService, ReportService>();

        return services;
    }
}
