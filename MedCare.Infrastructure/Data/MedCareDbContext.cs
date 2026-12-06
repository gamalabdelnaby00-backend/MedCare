using MedCare.Application.Common.Interfaces;
using MedCare.Domain.Appointments;
using MedCare.Domain.AuditLogs;
using MedCare.Domain.Clinics;
using MedCare.Domain.Common;
using MedCare.Domain.FollowUps;
using MedCare.Domain.Doctors;
using MedCare.Domain.MedicalRecords;
using MedCare.Domain.Notifications;
using MedCare.Domain.Patients;
using MedCare.Domain.Payments;
using MedCare.Domain.Queues;
using MedCare.Domain.Schedules;
using MedCare.Domain.Services;
using MedCare.Domain.Settings;
using MedCare.Domain.Users;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace MedCare.Infrastructure.Data;

public class MedCareDbContext : DbContext, IUnitOfWork
{
    public MedCareDbContext(DbContextOptions<MedCareDbContext> options) : base(options)
    {
    }
    public DbSet<Clinic> Clinics => Set<Clinic>();
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Specialty> Specialties => Set<Specialty>();
    public DbSet<Doctor> Doctors => Set<Doctor>();
    public DbSet<DoctorBranch> DoctorBranches => Set<DoctorBranch>();
    public DbSet<DoctorSpecialty> DoctorSpecialties => Set<DoctorSpecialty>();
    public DbSet<BranchSpecialty> BranchSpecialties => Set<BranchSpecialty>();
    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<PatientBranch> PatientBranches => Set<PatientBranch>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<AppointmentStatusHistory> AppointmentStatusHistories => Set<AppointmentStatusHistory>();
    public DbSet<FollowUp> FollowUps => Set<FollowUp>();
    public DbSet<FollowUpPolicy> FollowUpPolicies => Set<FollowUpPolicy>();
    public DbSet<QueueTicket> QueueTickets => Set<QueueTicket>();
    public DbSet<ScheduleDay> ScheduleDays => Set<ScheduleDay>();
    public DbSet<ScheduleBreak> ScheduleBreaks => Set<ScheduleBreak>();
    public DbSet<ScheduleException> ScheduleExceptions => Set<ScheduleException>();
    public DbSet<ClinicService> ClinicServices => Set<ClinicService>();
    public DbSet<BranchService> BranchServices => Set<BranchService>();
    public DbSet<MedicalRecord> MedicalRecords => Set<MedicalRecord>();
    public DbSet<MedicalVisit> MedicalVisits => Set<MedicalVisit>();
    public DbSet<Diagnosis> Diagnoses => Set<Diagnosis>();
    public DbSet<VitalSigns> VitalSigns => Set<VitalSigns>();
    public DbSet<Prescription> Prescriptions => Set<Prescription>();
    public DbSet<PrescriptionItem> PrescriptionItems => Set<PrescriptionItem>();
    public DbSet<MedicalAttachment> MedicalAttachments => Set<MedicalAttachment>();
    public DbSet<LabOrder> LabOrders => Set<LabOrder>();
    public DbSet<LabResult> LabResults => Set<LabResult>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<PaymentRefund> PaymentRefunds => Set<PaymentRefund>();
    public DbSet<User> Users => Set<User>();
    public DbSet<UserBranch> UserBranches => Set<UserBranch>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<NotificationDelivery> NotificationDeliveries => Set<NotificationDelivery>();
    public DbSet<NotificationTemplate> NotificationTemplates => Set<NotificationTemplate>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<ClinicSettings> ClinicSettings => Set<ClinicSettings>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        ConfigureBaseEntities(modelBuilder);

        ConfigureClinics(modelBuilder);
        ConfigureDoctors(modelBuilder);
        ConfigurePatients(modelBuilder);
        ConfigurePatientBranches(modelBuilder);
        ConfigureAppointments(modelBuilder);
        ConfigureQueues(modelBuilder);
        ConfigureSchedules(modelBuilder);
        ConfigureServices(modelBuilder);
        ConfigureMedicalRecords(modelBuilder);
        ConfigurePayments(modelBuilder);
        ConfigureUsers(modelBuilder);
        ConfigureNotifications(modelBuilder);
        ConfigureAuditLogs(modelBuilder);
        ConfigureSettings(modelBuilder);
        ConfigureUserBranches(modelBuilder);
        ConfigureFollowUps(modelBuilder);

        UseApplicationGeneratedKeys(modelBuilder);
    }

    private static void ConfigureFollowUps(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<FollowUp>(entity =>
        {
            entity.Property(x => x.Notes).HasMaxLength(1000);
            entity.Property(x => x.Result).HasMaxLength(2000);
            entity.Property(x => x.CancellationReason).HasMaxLength(1000);
            entity.Property(x => x.PriceValue).HasPrecision(18, 2);
            entity.Property(x => x.CreatedByName).HasMaxLength(200);
            entity.Property(x => x.ClosedByName).HasMaxLength(200);

            entity.HasIndex(x => new { x.PatientId, x.Status });
            entity.HasIndex(x => new { x.DoctorId, x.Status, x.DueDate });
            entity.HasIndex(x => new { x.BranchId, x.Status, x.DueDate });

            // At most one active (Open/Scheduled) follow-up per visit.
            entity.HasIndex(x => x.MedicalVisitId)
                .IsUnique()
                .HasFilter("[Status] IN (1, 2)");

            entity.HasOne(x => x.Patient).WithMany().HasForeignKey(x => x.PatientId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.MedicalVisit).WithMany().HasForeignKey(x => x.MedicalVisitId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Doctor).WithMany().HasForeignKey(x => x.DoctorId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Branch).WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<FollowUpPolicy>(entity =>
        {
            entity.Property(x => x.PriceValue).HasPrecision(18, 2);
            entity.HasIndex(x => x.ClinicId).IsUnique();
            entity.HasOne(x => x.Clinic).WithMany().HasForeignKey(x => x.ClinicId).OnDelete(DeleteBehavior.Restrict);
        });
    }

    /// <summary>
    /// BaseEntity assigns Id = Guid.NewGuid() in code. Declaring the key as application-generated makes EF treat a new
    /// child that is added to a tracked parent's collection (e.g. invoice.Payments.Add(...)) as a new row (INSERT).
    /// With the default "generated on add" convention, EF can mistake a child with a pre-set Guid for an existing row.
    /// This does not change the database schema.
    /// </summary>
    private static void UseApplicationGeneratedKeys(ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (entityType.BaseType is not null || !typeof(BaseEntity).IsAssignableFrom(entityType.ClrType))
                continue;

            var id = entityType.FindProperty(nameof(BaseEntity.Id));
            if (id is not null && id.IsPrimaryKey())
                id.ValueGenerated = Microsoft.EntityFrameworkCore.Metadata.ValueGenerated.Never;
        }
    }

    private static void ConfigureBaseEntities(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Clinic>()
            .HasKey(x => x.Id);

        modelBuilder.Entity<Branch>()
            .HasKey(x => x.Id);

        modelBuilder.Entity<Department>()
            .HasKey(x => x.Id);

        modelBuilder.Entity<Specialty>()
            .HasKey(x => x.Id);

        modelBuilder.Entity<Doctor>()
            .HasKey(x => x.Id);

        modelBuilder.Entity<Patient>()
            .HasKey(x => x.Id);

        modelBuilder.Entity<Appointment>()
            .HasKey(x => x.Id);

        modelBuilder.Entity<QueueTicket>()
            .HasKey(x => x.Id);

        modelBuilder.Entity<ScheduleDay>()
            .HasKey(x => x.Id);

        modelBuilder.Entity<ScheduleException>()
            .HasKey(x => x.Id);

        modelBuilder.Entity<ClinicService>()
            .HasKey(x => x.Id);

        modelBuilder.Entity<BranchService>()
            .HasKey(x => x.Id);

        modelBuilder.Entity<MedicalRecord>()
            .HasKey(x => x.Id);

        modelBuilder.Entity<MedicalVisit>()
            .HasKey(x => x.Id);

        modelBuilder.Entity<Diagnosis>()
            .HasKey(x => x.Id);

        modelBuilder.Entity<VitalSigns>()
            .HasKey(x => x.Id);

        modelBuilder.Entity<Prescription>()
            .HasKey(x => x.Id);

        modelBuilder.Entity<PrescriptionItem>()
            .HasKey(x => x.Id);

        modelBuilder.Entity<MedicalAttachment>()
            .HasKey(x => x.Id);

        modelBuilder.Entity<LabOrder>()
            .HasKey(x => x.Id);

        modelBuilder.Entity<LabResult>()
            .HasKey(x => x.Id);

        modelBuilder.Entity<Invoice>()
            .HasKey(x => x.Id);

        modelBuilder.Entity<Payment>()
            .HasKey(x => x.Id);

        modelBuilder.Entity<PaymentRefund>()
            .HasKey(x => x.Id);

        modelBuilder.Entity<User>()
            .HasKey(x => x.Id);

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasOne(x => x.Doctor)
                .WithMany()
                .HasForeignKey(x => x.DoctorId)
                .OnDelete(DeleteBehavior.Restrict);

            // A doctor profile can be linked to only one user account.
            entity.HasIndex(x => x.DoctorId)
                .IsUnique()
                .HasFilter("[DoctorId] IS NOT NULL");
        });

        modelBuilder.Entity<Role>()
            .HasKey(x => x.Id);

        modelBuilder.Entity<Permission>()
            .HasKey(x => x.Id);

        modelBuilder.Entity<Notification>()
            .HasKey(x => x.Id);

        modelBuilder.Entity<NotificationDelivery>()
            .HasKey(x => x.Id);

        modelBuilder.Entity<NotificationTemplate>()
            .HasKey(x => x.Id);

        modelBuilder.Entity<AuditLog>()
            .HasKey(x => x.Id);

        modelBuilder.Entity<ClinicSettings>()
            .HasKey(x => x.Id);
    }
    private static void ConfigureClinics(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Clinic>(entity =>
        {
            entity.Property(x => x.Name)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(x => x.PhoneNumber)
                .HasMaxLength(50);

            entity.Property(x => x.Email)
                .HasMaxLength(200);

            entity.HasMany(x => x.Branches)
                .WithOne(x => x.Clinic)
                .HasForeignKey(x => x.ClinicId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasMany(x => x.Departments)
                .WithOne(x => x.Clinic)
                .HasForeignKey(x => x.ClinicId)
                .OnDelete(DeleteBehavior.Restrict);
        });


        modelBuilder.Entity<Branch>(entity =>
        {
            entity.Property(x => x.Name)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(x => x.Address)
                .HasMaxLength(500);

            entity.Property(x => x.PhoneNumber)
                .HasMaxLength(50);

            entity.Property(x => x.City)
                .HasMaxLength(100);
        });


        modelBuilder.Entity<Department>(entity =>
        {
            entity.Property(x => x.Name)
                .HasMaxLength(200)
                .IsRequired();

            entity.HasMany(x => x.Specialties)
                .WithOne(x => x.Department)
                .HasForeignKey(x => x.DepartmentId)
                .OnDelete(DeleteBehavior.Restrict);
        });


        modelBuilder.Entity<Specialty>(entity =>
        {
            entity.Property(x => x.Name)
                .HasMaxLength(200)
                .IsRequired();
        });
    }
    private static void ConfigureDoctors(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Doctor>(entity =>
        {
            entity.Property(x => x.FullName)
                .HasMaxLength(250)
                .IsRequired();

            entity.Property(x => x.ProfessionalTitle)
                .HasMaxLength(250);

            entity.Property(x => x.PhoneNumber)
                .HasMaxLength(50);

            entity.Property(x => x.Email)
                .HasMaxLength(200);

            entity.Property(x => x.LicenseNumber)
                .HasMaxLength(100);

            entity.HasIndex(x => x.LicenseNumber)
                .IsUnique()
                .HasFilter("[LicenseNumber] IS NOT NULL");
        });


        modelBuilder.Entity<DoctorBranch>(entity =>
        {
            entity.HasKey(x => new
            {
                x.DoctorId,
                x.BranchId
            });

            entity.HasOne(x => x.Doctor)
                .WithMany(x => x.Branches)
                .HasForeignKey(x => x.DoctorId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Branch)
                .WithMany()
                .HasForeignKey(x => x.BranchId)
                .OnDelete(DeleteBehavior.Restrict);
        });


        modelBuilder.Entity<DoctorSpecialty>(entity =>
        {
            entity.HasKey(x => x.DoctorId);
            entity.HasIndex(x => x.SpecialtyId);
            entity.HasOne(x => x.Doctor).WithOne(x => x.Specialty)
                .HasForeignKey<DoctorSpecialty>(x => x.DoctorId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Specialty).WithMany()
                .HasForeignKey(x => x.SpecialtyId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<BranchSpecialty>(entity =>
        {
            entity.ToTable("BranchSpecialties");

            entity.HasKey(x => new
            {
                x.BranchId,
                x.SpecialtyId
            });

            entity.HasOne(x => x.Branch)
                  .WithMany(x => x.Specialties)
                  .HasForeignKey(x => x.BranchId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Specialty)
                .WithMany()
                .HasForeignKey(x => x.SpecialtyId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(x => x.IsActive)
                .IsRequired()
                .HasDefaultValue(true);

            entity.HasIndex(x => x.SpecialtyId);
        });
    }

    private static void ConfigurePatients(ModelBuilder modelBuilder)
    {
        modelBuilder.HasSequence<int>("PatientNumberSequence").StartsAt(2).IncrementsBy(1);

        modelBuilder.Entity<Patient>(entity =>
        {
            entity.Property(x => x.PatientNumber).IsRequired().ValueGeneratedOnAdd().HasDefaultValueSql("NEXT VALUE FOR dbo.PatientNumberSequence");
            entity.HasIndex(x => x.PatientNumber).IsUnique();
            entity.Property(x => x.FullName).HasMaxLength(250).IsRequired();
            entity.Property(x => x.PhoneNumber).HasMaxLength(50).IsRequired();
            entity.HasIndex(x => x.PhoneNumber);
            entity.HasMany(x => x.Branches)
                .WithOne(x => x.Patient)
                .HasForeignKey(x => x.PatientId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.Property(x => x.Email).HasMaxLength(200);
            entity.Property(x => x.Address).HasMaxLength(500);
        });
    }

    private static void ConfigurePatientBranches(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PatientBranch>(entity =>
        {
            entity.ToTable("PatientBranches");
            entity.HasKey(x => new { x.PatientId, x.BranchId });
            entity.Property(x => x.LinkedAtUtc).IsRequired();
            entity.HasOne(x => x.Patient).WithMany(x => x.Branches)
                .HasForeignKey(x => x.PatientId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Branch).WithMany()
                .HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.BranchId, x.PatientId });
        });
    }

    private static void ConfigureAppointments(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Appointment>(entity =>
        {
            entity.Property(x => x.ServicePrice)
                .HasPrecision(18, 2);

            entity.Property(x => x.VisitReason)
                .HasMaxLength(1000);

            entity.Property(x => x.CancellationReason)
                .HasMaxLength(1000);

            entity.HasIndex(x => new
            {
                x.DoctorId,
                x.StartAt
            });
            entity.HasIndex(x => new
            {
                x.PatientId,
                x.StartAt
            });

            entity.HasIndex(x => new
            {
                x.BranchId,
                x.StartAt
            });

            entity.HasOne(x => x.Patient)
                .WithMany(x => x.Appointments)
                .HasForeignKey(x => x.PatientId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Doctor)
                .WithMany()
                .HasForeignKey(x => x.DoctorId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Branch)
                .WithMany()
                .HasForeignKey(x => x.BranchId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.BranchService)
                .WithMany()
                .HasForeignKey(x => x.BranchServiceId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Invoice)
                .WithOne(x => x.Appointment)
                .HasForeignKey<Invoice>(x => x.AppointmentId)
                .OnDelete(DeleteBehavior.Restrict);

            // Sequential, human-friendly reference (MC-1001, MC-1002, ...). Existing rows stay NULL.
            entity.Property(x => x.ReferenceNumber)
                .HasDefaultValueSql("NEXT VALUE FOR [AppointmentReferenceSequence]");

            entity.HasIndex(x => x.ReferenceNumber)
                .IsUnique()
                .HasFilter("[ReferenceNumber] IS NOT NULL");
        });

        modelBuilder.HasSequence<int>("AppointmentReferenceSequence").StartsAt(1001).IncrementsBy(1);

        modelBuilder.Entity<AppointmentStatusHistory>(entity =>
        {
            entity.Property(x => x.Action).HasMaxLength(50).IsRequired();
            entity.Property(x => x.Reason).HasMaxLength(1000);
            entity.Property(x => x.ChangedByName).HasMaxLength(200);

            entity.HasIndex(x => new { x.AppointmentId, x.ChangedAt });

            entity.HasOne(x => x.Appointment)
                .WithMany(x => x.StatusHistory)
                .HasForeignKey(x => x.AppointmentId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
    private static void ConfigureQueues(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<QueueTicket>(entity =>
        {
            entity.HasIndex(x => new
            {
                x.BranchId,
                x.QueueDate,
                x.QueueNumber
            })
            .IsUnique();

            entity.HasIndex(x => x.AppointmentId)
                .IsUnique()
                .HasFilter("[AppointmentId] IS NOT NULL");

            entity.HasOne(x => x.Branch)
                .WithMany(x => x.QueueTickets)
                .HasForeignKey(x => x.BranchId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Appointment)
                .WithOne(x => x.QueueTicket)
                .HasForeignKey<QueueTicket>(x => x.AppointmentId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
    private static void ConfigureSchedules(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ScheduleDay>(entity =>
        {
            entity.HasIndex(x => new
            {
                x.DoctorId,
                x.BranchId,
                x.DayOfWeek
            }).IsUnique().HasFilter("[IsActive] = 1");

            entity.HasOne(x => x.Doctor)
                .WithMany(x => x.WorkSchedules)
                .HasForeignKey(x => x.DoctorId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Branch)
                .WithMany(x => x.WorkSchedules)
                .HasForeignKey(x => x.BranchId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasMany(x => x.Breaks)
                .WithOne(x => x.ScheduleDay)
                .HasForeignKey(x => x.ScheduleDayId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ScheduleBreak>(entity =>
        {
            entity.HasKey(x => x.Id);
        });

        modelBuilder.Entity<ScheduleException>(entity =>
        {
            entity.HasIndex(x => new
            {
                x.DoctorId,
                x.BranchId,
                x.ExceptionDate
            }).IsUnique().HasFilter("[IsActive] = 1");

            entity.HasOne(x => x.Doctor)
                .WithMany(x => x.ScheduleExceptions)
                .HasForeignKey(x => x.DoctorId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Branch)
                .WithMany(x => x.ScheduleExceptions)
                .HasForeignKey(x => x.BranchId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
    private static void ConfigureServices(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ClinicService>(entity =>
        {
            entity.Property(x => x.Name)
                .HasMaxLength(200)
                .IsRequired();

            entity.HasMany(x => x.BranchServices)
                .WithOne(x => x.ClinicService)
                .HasForeignKey(x => x.ClinicServiceId)
                .OnDelete(DeleteBehavior.Restrict);
        });


        modelBuilder.Entity<BranchService>(entity =>
        {
            entity.Property(x => x.Price)
                .HasPrecision(18, 2);

            entity.HasIndex(x => new
            {
                x.BranchId,
                x.ClinicServiceId
            })
            .IsUnique();

            entity.HasOne(x => x.Branch)
                .WithMany(x => x.Services)
                .HasForeignKey(x => x.BranchId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
    private static void ConfigureMedicalRecords(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<MedicalRecord>(entity =>
        {
            entity.HasIndex(x => x.PatientId)
                .IsUnique();

            entity.HasOne(x => x.Patient)
                .WithOne(x => x.MedicalRecord)
                .HasForeignKey<MedicalRecord>(x => x.PatientId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasMany(x => x.Visits)
                 .WithOne(x => x.MedicalRecord)
                 .HasForeignKey(x => x.MedicalRecordId)
                 .OnDelete(DeleteBehavior.Restrict);
        });


        modelBuilder.Entity<MedicalVisit>(entity =>
        {
            entity.HasIndex(x => x.AppointmentId)
                .IsUnique();

            entity.HasOne(x => x.Appointment)
                .WithOne()
                .HasForeignKey<MedicalVisit>(x => x.AppointmentId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Doctor)
                .WithMany()
                .HasForeignKey(x => x.DoctorId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasMany(x => x.Diagnoses)
                .WithOne(x => x.MedicalVisit)
                .HasForeignKey(x => x.MedicalVisitId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(x => x.VitalSigns)
                .WithOne(x => x.MedicalVisit)
                .HasForeignKey(x => x.MedicalVisitId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(x => x.Prescriptions)
                .WithOne(x => x.MedicalVisit)
                .HasForeignKey(x => x.MedicalVisitId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(x => x.Attachments)
                .WithOne(x => x.MedicalVisit)
                .HasForeignKey(x => x.MedicalVisitId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(x => x.LabOrders)
                .WithOne(x => x.MedicalVisit)
                .HasForeignKey(x => x.MedicalVisitId)
                .OnDelete(DeleteBehavior.Cascade);
        });


        modelBuilder.Entity<Diagnosis>(entity =>
        {
            entity.Property(x => x.Name)
                .HasMaxLength(300)
                .IsRequired();

            entity.Property(x => x.Code)
                .HasMaxLength(100);
        });


        modelBuilder.Entity<VitalSigns>(entity =>
        {
            entity.Property(x => x.Temperature)
                .HasPrecision(5, 2);

            entity.Property(x => x.OxygenSaturation)
                .HasPrecision(5, 2);

            entity.Property(x => x.Weight)
                .HasPrecision(8, 2);

            entity.Property(x => x.Height)
                .HasPrecision(8, 2);
        });


        modelBuilder.Entity<Prescription>(entity =>
        {
            entity.HasMany(x => x.Items)
                .WithOne(x => x.Prescription)
                .HasForeignKey(x => x.PrescriptionId)
                .OnDelete(DeleteBehavior.Cascade);
        });


        modelBuilder.Entity<PrescriptionItem>(entity =>
        {
            entity.Property(x => x.MedicationName)
                .HasMaxLength(300)
                .IsRequired();

            entity.Property(x => x.ActiveIngredient)
                .HasMaxLength(300);
        });


        modelBuilder.Entity<MedicalAttachment>(entity =>
        {
            entity.Property(x => x.FileName)
                .HasMaxLength(500)
                .IsRequired();

            entity.Property(x => x.StorageKey)
                .HasMaxLength(1000)
                .IsRequired();

            entity.Property(x => x.ContentType)
                .HasMaxLength(200)
                .IsRequired();
        });


        modelBuilder.Entity<LabOrder>(entity =>
        {
            entity.Property(x => x.TestName)
                .HasMaxLength(300)
                .IsRequired();

            entity.Property(x => x.TestCode)
                .HasMaxLength(100);

            entity.HasMany(x => x.Results)
                .WithOne(x => x.LabOrder)
                .HasForeignKey(x => x.LabOrderId)
                .OnDelete(DeleteBehavior.Cascade);
        });


        modelBuilder.Entity<LabResult>(entity =>
        {
            entity.Property(x => x.ResultValue)
                .HasMaxLength(500)
                .IsRequired();

            entity.Property(x => x.Unit)
                .HasMaxLength(100);

            entity.Property(x => x.ReferenceRange)
                .HasMaxLength(300);
        });
    }
    private static void ConfigurePayments(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Invoice>(entity =>
        {
            entity.Property(x => x.InvoiceNumber)
                .HasMaxLength(100)
                .IsRequired();

            entity.HasIndex(x => x.InvoiceNumber)
                .IsUnique();

            entity.Property(x => x.SubTotal)
                .HasPrecision(18, 2);

            entity.Property(x => x.DiscountAmount)
                .HasPrecision(18, 2);

            entity.Property(x => x.TaxAmount)
                .HasPrecision(18, 2);

            entity.Property(x => x.TotalAmount)
                .HasPrecision(18, 2);

            entity.HasMany(x => x.Payments)
                .WithOne(x => x.Invoice)
                .HasForeignKey(x => x.InvoiceId)
                .OnDelete(DeleteBehavior.Restrict);
        });


        modelBuilder.Entity<Payment>(entity =>
        {
            entity.Property(x => x.Amount)
                .HasPrecision(18, 2);

            entity.Property(x => x.TransactionReference)
                .HasMaxLength(300);

            entity.Property(x => x.PaymobOrderId).HasMaxLength(100);
            entity.Property(x => x.PaymobTransactionId).HasMaxLength(100);
            entity.Property(x => x.PaymobExpiresAtUtc);
            entity.HasIndex(x => x.PaymobOrderId).IsUnique().HasFilter("[PaymobOrderId] IS NOT NULL");
            entity.HasIndex(x => x.PaymobTransactionId).IsUnique().HasFilter("[PaymobTransactionId] IS NOT NULL");

            entity.HasIndex(x => x.TransactionReference)
                .HasFilter("[TransactionReference] IS NOT NULL");

            entity.HasMany(x => x.Refunds)
                .WithOne(x => x.Payment)
                .HasForeignKey(x => x.PaymentId)
                .OnDelete(DeleteBehavior.Restrict);
        });


        modelBuilder.Entity<PaymentRefund>(entity =>
        {
            entity.Property(x => x.Amount)
                .HasPrecision(18, 2);

            entity.Property(x => x.TransactionReference)
                .HasMaxLength(300);
        });
    }
    private static void ConfigureUsers(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.Property(x => x.UserName)
                .HasMaxLength(100)
                .IsRequired();

            entity.HasIndex(x => x.UserName)
                .IsUnique();

            entity.Property(x => x.FullName)
                .HasMaxLength(250)
                .IsRequired();

            entity.Property(x => x.Email)
                .HasMaxLength(200);

            entity.Property(x => x.PasswordHash)
                .HasMaxLength(1000)
                .IsRequired();
        });


        modelBuilder.Entity<Role>(entity =>
        {
            entity.Property(x => x.Name)
                .HasMaxLength(100)
                .IsRequired();

            entity.HasIndex(x => x.Name)
                .IsUnique();
        });


        modelBuilder.Entity<Permission>(entity =>
        {
            entity.Property(x => x.Code)
                .HasMaxLength(200)
                .IsRequired();

            entity.HasIndex(x => x.Code)
                .IsUnique();

            entity.Property(x => x.Name)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(x => x.Module)
                .HasMaxLength(100)
                .IsRequired();
        });


        modelBuilder.Entity<UserRole>(entity =>
        {
            entity.HasKey(x => new
            {
                x.UserId,
                x.RoleId
            });

            entity.HasOne(x => x.User)
                .WithMany(x => x.UserRoles)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Role)
                .WithMany(x => x.UserRoles)
                .HasForeignKey(x => x.RoleId)
                .OnDelete(DeleteBehavior.Restrict);
        });


        modelBuilder.Entity<RolePermission>(entity =>
        {
            entity.HasKey(x => new
            {
                x.RoleId,
                x.PermissionId
            });

            entity.HasOne(x => x.Role)
                .WithMany(x => x.RolePermissions)
                .HasForeignKey(x => x.RoleId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Permission)
                .WithMany(x => x.RolePermissions)
                .HasForeignKey(x => x.PermissionId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
    private static void ConfigureNotifications(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Notification>(entity =>
        {
            entity.Property(x => x.Title)
                .HasMaxLength(300)
                .IsRequired();

            entity.Property(x => x.Type)
                .HasMaxLength(100)
                .IsRequired();

            entity.HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasMany(x => x.Deliveries)
                .WithOne(x => x.Notification)
                .HasForeignKey(x => x.NotificationId)
                .OnDelete(DeleteBehavior.Cascade);
        });


        modelBuilder.Entity<NotificationDelivery>(entity =>
        {
            entity.Property(x => x.Recipient)
                .HasMaxLength(200);

            entity.Property(x => x.ProviderReference)
                .HasMaxLength(300);

            entity.Property(x => x.ErrorMessage)
                .HasMaxLength(2000);
        });


        modelBuilder.Entity<NotificationTemplate>(entity =>
        {
            entity.Property(x => x.Code).HasMaxLength(200).IsRequired();

            entity.Property(x => x.Name).HasMaxLength(200).IsRequired();
            entity.Property(x => x.LanguageCode).HasMaxLength(20).IsRequired();

            entity.HasIndex(x => new
            {
                x.Code,
                x.LanguageCode
            }).IsUnique();
        });
    }
    private static void ConfigureAuditLogs(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.Property(x => x.Action).HasMaxLength(200).IsRequired();
            entity.Property(x => x.EntityName).HasMaxLength(200).IsRequired();
            entity.Property(x => x.IpAddress).HasMaxLength(100);

            entity.HasIndex(x => x.ActionDate);

            entity.HasIndex(x => new
            {
                x.EntityName,
                x.EntityId
            });
            entity.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        });
    }
    private static void ConfigureSettings(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ClinicSettings>(entity =>
        {
            entity.Property(x => x.DefaultLanguage).HasMaxLength(20).IsRequired();
            entity.Property(x => x.CurrencyCode).HasMaxLength(10).IsRequired();
            entity.Property(x => x.TimeZone).HasMaxLength(100).IsRequired();
            entity.HasIndex(x => x.ClinicId).IsUnique();
            entity.HasOne(x => x.Clinic).WithOne().HasForeignKey<ClinicSettings>(x => x.ClinicId).OnDelete(DeleteBehavior.Restrict);
        });
    }


    public async Task<T> ExecuteInTransactionAsync<T>(Func<CancellationToken, Task<T>> operation,IsolationLevel isolationLevel,CancellationToken cancellationToken = default)
    {
        var strategy = Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await Database.BeginTransactionAsync(isolationLevel,cancellationToken);

            try
            {
                var result = await operation(cancellationToken);

                await transaction.CommitAsync(cancellationToken);

                return result;
            }
            catch
            {
                await transaction.RollbackAsync(CancellationToken.None);
                throw;
            }
        });
    }

    private static void ConfigureUserBranches(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UserBranch>(entity =>
        {
            entity.ToTable("UserBranches");

            entity.HasKey(x => new
            {
                x.UserId,
                x.BranchId
            });

            entity.HasOne(x => x.User)
                .WithMany(x => x.UserBranches)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Branch)
                .WithMany()
                .HasForeignKey(x => x.BranchId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(x => x.IsPrimary)
                .IsRequired();

            entity.Property(x => x.IsActive)
                .IsRequired();

            entity.HasIndex(x => new
            {
                x.BranchId,
                x.IsActive
            });
        });
    }


}