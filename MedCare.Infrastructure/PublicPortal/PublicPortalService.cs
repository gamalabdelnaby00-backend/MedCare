using MedCare.Application.Appointments.DTOs;
using MedCare.Application.Appointments.Interfaces;
using MedCare.Application.Patients.DTOs;
using MedCare.Application.Patients.Interfaces;
using MedCare.Application.PublicPortal.DTOs;
using MedCare.Application.PublicPortal.Interfaces;
using MedCare.Domain.Appointments;
using MedCare.Domain.Schedules;
using MedCare.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace MedCare.Infrastructure.PublicPortal;

public sealed class PublicPortalService(
    MedCareDbContext dbContext,
    IPatientRepository patientRepository,
    IPatientService patientService,
    IAppointmentService appointmentService) : IPublicPortalService
{
    public async Task<PublicClinicProfileDto?> GetClinicProfileAsync(CancellationToken cancellationToken = default)
    {
        var clinic = await dbContext.Clinics
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.CreatedAt)
            .Select(x => new PublicClinicProfileDto
            {
                ClinicId = x.Id,
                Name = x.Name,
                Description = x.Description,
                PhoneNumber = x.PhoneNumber,
                Email = x.Email,
                Branches = x.Branches.Where(b => b.IsActive).Select(b => new PublicBranchDto
                {
                    Id = b.Id,
                    Name = b.Name,
                    Address = b.Address,
                    City = b.City,
                    PhoneNumber = b.PhoneNumber,
                    Services = b.Services.Where(s => s.IsActive && s.ClinicService.IsActive)
                        .Select(s => new PublicServiceDto
                        {
                            BranchServiceId = s.Id,
                            ClinicServiceId = s.ClinicServiceId,
                            Name = s.ClinicService.Name,
                            Description = s.ClinicService.Description,
                            Price = s.Price,
                            DurationMinutes = s.DurationMinutes
                        }).ToList()
                }).ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (clinic is null)
            return null;

        clinic.Doctors = await dbContext.Doctors
            .AsNoTracking()
            .Where(d => d.IsActive && d.Specialty != null && d.Specialty.Specialty.IsActive &&
                d.Branches.Any(db =>
                    db.Branch.IsActive &&
                    db.Branch.ClinicId == clinic.ClinicId &&
                    db.Branch.Specialties.Any(bs =>
                        bs.IsActive && bs.SpecialtyId == d.Specialty.SpecialtyId &&
                        bs.Specialty.IsActive)))
            .Select(d => new PublicDoctorDto
            {
                Id = d.Id,
                FullName = d.FullName,
                ProfessionalTitle = d.ProfessionalTitle,
                Biography = d.Biography,
                ProfileImageKey = d.ProfileImageKey,

                BranchIds = d.Branches.Where(db => db.Branch.IsActive && db.Branch.ClinicId == clinic.ClinicId &&
                    d.Specialty != null && db.Branch.Specialties.Any(bs =>
                        bs.IsActive && bs.SpecialtyId == d.Specialty.SpecialtyId && bs.Specialty.IsActive))
                    .Select(db => db.BranchId).ToList(),
                Specialties = d.Specialty != null && d.Specialty.Specialty.IsActive
                    ? new List<string> { d.Specialty.Specialty.Name } : new List<string>()
            })
            .ToListAsync(cancellationToken);

        return clinic;
    }

    public async Task<IReadOnlyList<PublicTimeSlotDto>> GetAvailableSlotsAsync(
        Guid branchId, Guid doctorId, Guid branchServiceId, DateOnly date,
        CancellationToken cancellationToken = default)
    {
        if (date < DateOnly.FromDateTime(DateTime.Today))
            return [];

        var clinicId = await dbContext.Branches.AsNoTracking()
            .Where(x => x.Id == branchId && x.IsActive && x.Clinic.IsActive)
            .Select(x => (Guid?)x.ClinicId)
            .FirstOrDefaultAsync(cancellationToken);
        if (clinicId is null)
            throw new KeyNotFoundException("الفرع غير موجود أو غير مفعل.");

        var bookingSettings = await GetBookingSettingsAsync(clinicId.Value, cancellationToken);
        if (!bookingSettings.AllowOnlineBooking)
            throw new InvalidOperationException("الحجز الإلكتروني غير متاح حاليًا.");
        if (date > DateOnly.FromDateTime(DateTime.Today).AddDays(bookingSettings.BookingAdvanceDays))
            return [];

        var doctorWorksAtBranch = await dbContext.DoctorBranches.AsNoTracking()
            .AnyAsync(x => x.DoctorId == doctorId && x.BranchId == branchId
                && x.Doctor.IsActive && x.Branch.IsActive, cancellationToken);
        if (!doctorWorksAtBranch)
            throw new InvalidOperationException("الطبيب غير متاح في الفرع المحدد.");

        var doctorSpecialtyIsActiveAtBranch = await dbContext.DoctorSpecialties.AsNoTracking()
            .Where(x => x.DoctorId == doctorId && x.Doctor.IsActive && x.Specialty.IsActive)
            .AnyAsync(x => dbContext.BranchSpecialties.Any(bs =>
                bs.BranchId == branchId &&
                bs.SpecialtyId == x.SpecialtyId &&
                bs.IsActive), cancellationToken);
        if (!doctorSpecialtyIsActiveAtBranch)
            throw new InvalidOperationException("تخصص الطبيب غير مفعل في الفرع المحدد.");

        var service = await dbContext.BranchServices.AsNoTracking()
            .Where(x => x.Id == branchServiceId && x.BranchId == branchId
                && x.IsActive && x.ClinicService.IsActive)
            .Select(x => new { x.DurationMinutes })
            .FirstOrDefaultAsync(cancellationToken);
        if (service is null || service.DurationMinutes <= 0)
            throw new KeyNotFoundException("الخدمة غير متاحة في هذا الفرع.");

        var day = await dbContext.ScheduleDays.AsNoTracking()
            .Include(x => x.Breaks)
            .FirstOrDefaultAsync(x => x.DoctorId == doctorId && x.BranchId == branchId
                && x.DayOfWeek == date.DayOfWeek && x.IsActive, cancellationToken);
        if (day is null || day.SlotDurationMinutes <= 0 || day.StartTime >= day.EndTime)
            return [];

        var exception = await dbContext.ScheduleExceptions.AsNoTracking()
            .Where(x => x.DoctorId == doctorId && x.BranchId == branchId
                && x.ExceptionDate == date && x.IsActive)
            .OrderByDescending(x => x.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (exception?.Type == ScheduleExceptionType.Holiday)
            return [];

        var start = exception?.Type == ScheduleExceptionType.ModifiedWorkingHours
            ? exception.StartTime ?? day.StartTime : day.StartTime;
        var end = exception?.Type == ScheduleExceptionType.ModifiedWorkingHours
            ? exception.EndTime ?? day.EndTime : day.EndTime;
        var slotMinutes = exception?.Type == ScheduleExceptionType.ModifiedWorkingHours
            ? exception.SlotDurationMinutes ?? day.SlotDurationMinutes : day.SlotDurationMinutes;

        if (slotMinutes <= 0 || start >= end)
            return [];

        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayEnd = dayStart.AddDays(1);
        var booked = await dbContext.Appointments.AsNoTracking()
            .Where(x => x.DoctorId == doctorId
                && x.StartAt < dayEnd && x.EndAt > dayStart
                && (x.Status == AppointmentStatus.Pending || x.Status == AppointmentStatus.Confirmed
                    || x.Status == AppointmentStatus.CheckedIn || x.Status == AppointmentStatus.InProgress))
            .Select(x => new { x.StartAt, x.EndAt })
            .ToListAsync(cancellationToken);

        var result = new List<PublicTimeSlotDto>();
        for (var cursor = start; cursor.AddMinutes(service.DurationMinutes) <= end; cursor = cursor.AddMinutes(slotMinutes))
        {
            var slotEnd = cursor.AddMinutes(service.DurationMinutes);
            if (day.Breaks.Any(b => cursor < b.EndTime && slotEnd > b.StartTime))
                continue;

            var startAt = date.ToDateTime(cursor);
            var endAt = date.ToDateTime(slotEnd);
            if (startAt <= DateTime.Now || booked.Any(b => startAt < b.EndAt && endAt > b.StartAt))
                continue;

            result.Add(new PublicTimeSlotDto { StartAt = startAt, EndAt = endAt });
        }

        return result;
    }

    public async Task<PublicBookingResponseDto> CreateBookingAsync(
        PublicBookingRequestDto request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.BranchId == Guid.Empty || request.DoctorId == Guid.Empty || request.BranchServiceId == Guid.Empty)
            throw new ArgumentException("الفرع والطبيب والخدمة بيانات مطلوبة.");
        if (string.IsNullOrWhiteSpace(request.PatientName) || request.PatientName.Trim().Length > 250)
            throw new ArgumentException("اسم المريض مطلوب وبحد أقصى 250 حرفًا.");

        var phone = NormalizePhone(request.PhoneNumber ?? string.Empty);
        if (phone.Length < 8)
            throw new ArgumentException("رقم الهاتف غير صحيح.");

        // Enforce the clinic's booking settings before any patient record is created.
        var clinicId = await dbContext.Branches.AsNoTracking()
            .Where(x => x.Id == request.BranchId && x.IsActive && x.Clinic.IsActive)
            .Select(x => (Guid?)x.ClinicId)
            .FirstOrDefaultAsync(cancellationToken);
        if (clinicId is null)
            throw new KeyNotFoundException("الفرع غير موجود أو غير مفعل.");

        var bookingSettings = await GetBookingSettingsAsync(clinicId.Value, cancellationToken);
        if (!bookingSettings.AllowOnlineBooking)
            throw new InvalidOperationException("الحجز الإلكتروني غير متاح حاليًا.");
        if (DateOnly.FromDateTime(request.StartAt) > DateOnly.FromDateTime(DateTime.Today).AddDays(bookingSettings.BookingAdvanceDays))
            throw new InvalidOperationException("الموعد المطلوب خارج المدة المسموح بالحجز خلالها.");

        var patient = await patientRepository.GetByPhoneNumberAsync(phone, cancellationToken);
        PatientDetailsDto patientDetails;
        if (patient is null)
        {
            patientDetails = await patientService.CreateAsync(new CreatePatientDto
            {
                FullName = request.PatientName.Trim(),
                PhoneNumber = phone,
                Email = request.Email?.Trim(),
                DateOfBirth = request.DateOfBirth,
                Gender = request.Gender
            }, cancellationToken);
        }
        else
        {
            if (!patient.IsActive)
                throw new InvalidOperationException("لا يمكن الحجز باستخدام رقم هاتف مرتبط بملف مريض غير مفعل.");
            patientDetails = new PatientDetailsDto
            {
                Id = patient.Id,
                PatientNumber = patient.PatientNumber,
                FullName = patient.FullName,
                PhoneNumber = patient.PhoneNumber,
                Email = patient.Email,
                Gender = patient.Gender,
                DateOfBirth = patient.DateOfBirth,
                IsActive = patient.IsActive
            };
        }

        var appointment = await appointmentService.CreateAsync(new CreateAppointmentDto
        {
            PatientId = patientDetails.Id,
            BranchId = request.BranchId,
            DoctorId = request.DoctorId,
            BranchServiceId = request.BranchServiceId,
            StartAt = request.StartAt,
            Source = AppointmentSource.Website,
            VisitReason = request.VisitReason?.Trim()
        }, cancellationToken);

        var status = appointment.Status;
        var autoConfirmed = false;
        if (!bookingSettings.RequireReceptionConfirmation)
        {
            try
            {
                status = (await appointmentService.ConfirmAsync(appointment.Id, cancellationToken)).Status;
                autoConfirmed = status == AppointmentStatus.Confirmed;
            }
            catch (Exception ex) when (ex is InvalidOperationException or KeyNotFoundException)
            {
                // The booking exists; if auto-confirmation fails, reception confirms it manually.
            }
        }

        var response = new PublicBookingResponseDto
        {
            AppointmentId = appointment.Id,
            PatientNumber = patientDetails.PatientNumber,
            StartAt = appointment.StartAt,
            ServicePrice = appointment.ServicePrice,
            Status = status.ToString()
        };
        if (autoConfirmed)
            response.Message = "تم تأكيد حجزك.";
        return response;
    }

    private sealed record BookingSettings(bool AllowOnlineBooking, int BookingAdvanceDays, bool RequireReceptionConfirmation);

    private async Task<BookingSettings> GetBookingSettingsAsync(Guid clinicId, CancellationToken cancellationToken)
    {
        var settings = await dbContext.ClinicSettings.AsNoTracking()
            .Where(x => x.ClinicId == clinicId && x.IsActive)
            .Select(x => new BookingSettings(x.AllowOnlineBooking, x.BookingAdvanceDays, x.RequireReceptionConfirmation))
            .FirstOrDefaultAsync(cancellationToken);

        // No settings row yet: fall back to the same defaults as the ClinicSettings entity.
        return settings ?? new BookingSettings(true, 30, true);
    }

    private static string NormalizePhone(string phone) =>
        new(phone.Where(char.IsDigit).ToArray());
}
