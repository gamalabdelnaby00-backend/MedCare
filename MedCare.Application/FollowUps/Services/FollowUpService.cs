using MedCare.Application.Common.Interfaces;
using MedCare.Application.FollowUps.DTOs;
using MedCare.Application.FollowUps.Interfaces;
using MedCare.Domain.FollowUps;

namespace MedCare.Application.FollowUps.Services;

public class FollowUpService : IFollowUpService
{
    private const int MaxNotesLength = 1000;
    private const int MaxResultLength = 2000;
    private const int MaxDaysAhead = 365;
    private const int MaxValidityDays = 365;

    private readonly IFollowUpRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService _currentUser;

    public FollowUpService(IFollowUpRepository repository, IUnitOfWork unitOfWork, ICurrentUserService currentUser)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task<FollowUpDto> CreateAsync(CreateFollowUpDto dto, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);
        if (dto.MedicalVisitId == Guid.Empty) throw new ArgumentException("Medical visit id is required.");

        var today = Today();
        if (dto.DueDate < today) throw new ArgumentException("The follow-up date cannot be in the past.");
        if (dto.DueDate > today.AddDays(MaxDaysAhead)) throw new ArgumentException($"The follow-up date cannot be more than {MaxDaysAhead} days ahead.");
        var notes = CleanText(dto.Notes, MaxNotesLength, "Notes");

        var visit = await _repository.GetVisitContextAsync(dto.MedicalVisitId, cancellationToken)
            ?? throw new KeyNotFoundException("Medical visit was not found.");

        EnsureDoctorOwns(visit.DoctorId, "request a follow-up for");

        var policy = await ResolvePolicyAsync(visit.ClinicId, cancellationToken);
        if (!policy.IsEnabled)
            throw new InvalidOperationException("Follow-ups are disabled for this clinic.");

        if (await _repository.HasActiveForVisitAsync(visit.VisitId, cancellationToken))
            throw new InvalidOperationException("This visit already has an active follow-up.");

        var followUp = new FollowUp
        {
            PatientId = visit.PatientId,
            MedicalVisitId = visit.VisitId,
            DoctorId = visit.DoctorId,
            BranchId = visit.BranchId,
            DueDate = dto.DueDate,
            EligibleUntil = DateOnly.FromDateTime(visit.VisitDate).AddDays(policy.ValidityDays),
            Status = FollowUpStatus.Open,
            Notes = notes,
            PriceType = policy.PriceType,
            PriceValue = policy.PriceValue,
            CreatedByUserId = _currentUser.UserId,
            CreatedByName = _currentUser.UserName
        };

        // Explicit Add (not through a parent collection) so EF always INSERTs the new row.
        await _repository.AddAsync(followUp, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Reload so names (patient/doctor/branch) are populated for the response.
        var saved = await _repository.GetByIdAsync(followUp.Id, cancellationToken) ?? followUp;
        return Map(saved, today);
    }

    public async Task<IReadOnlyList<FollowUpDto>> GetListAsync(string? bucket, Guid? branchId, Guid? doctorId, CancellationToken cancellationToken = default)
    {
        var today = Today();
        var active = new[] { FollowUpStatus.Open, FollowUpStatus.Scheduled };

        // A doctor-linked account always sees its own follow-ups, whatever the request asks for.
        doctorId = _currentUser.DoctorId ?? doctorId;

        var normalized = string.IsNullOrWhiteSpace(bucket) ? "open" : bucket.Trim().ToLowerInvariant();
        var query = normalized switch
        {
            "overdue" => Build(branchId, doctorId, new[] { FollowUpStatus.Open }, null, today.AddDays(-1), false),
            "today" => Build(branchId, doctorId, active, today, today, false),
            "upcoming" => Build(branchId, doctorId, active, today.AddDays(1), null, false),
            "open" => Build(branchId, doctorId, active, null, null, false),
            "closed" => Build(branchId, doctorId, new[] { FollowUpStatus.Completed, FollowUpStatus.Cancelled }, null, null, true),
            "all" => Build(branchId, doctorId, null, null, null, false),
            _ => throw new ArgumentException("Unknown follow-up filter.")
        };

        var items = await _repository.ListAsync(query, cancellationToken);
        return items.Select(x => Map(x, today)).ToList();
    }

    public async Task<IReadOnlyList<FollowUpDto>> GetByPatientAsync(Guid patientId, CancellationToken cancellationToken = default)
    {
        if (patientId == Guid.Empty) throw new ArgumentException("Patient id is required.");
        var today = Today();
        var items = await _repository.ListAsync(new FollowUpQuery { PatientId = patientId }, cancellationToken);
        return items.OrderByDescending(x => x.DueDate).Select(x => Map(x, today)).ToList();
    }

    public async Task<FollowUpDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var followUp = await _repository.GetByIdAsync(id, cancellationToken);
        return followUp is null ? null : Map(followUp, Today());
    }

    public async Task<FollowUpDto> CompleteAsync(Guid id, CompleteFollowUpDto dto, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);
        var result = CleanText(dto.Result, MaxResultLength, "Result") ?? throw new ArgumentException("The follow-up result is required.");

        var followUp = await LoadActiveAsync(id, cancellationToken);
        EnsureDoctorOwns(followUp.DoctorId, "close");

        if (dto.FollowUpVisitId is Guid visitId)
        {
            if (!await _repository.VisitBelongsToPatientAsync(visitId, followUp.PatientId, cancellationToken))
                throw new ArgumentException("The linked visit does not belong to this patient.");
            followUp.FollowUpVisitId = visitId;
        }

        followUp.Status = FollowUpStatus.Completed;
        followUp.Result = result;
        Close(followUp);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Map(followUp, Today());
    }

    public async Task<FollowUpDto> CancelAsync(Guid id, CancelFollowUpDto dto, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);
        var reason = CleanText(dto.Reason, MaxNotesLength, "Reason") ?? throw new ArgumentException("A cancellation reason is required.");

        var followUp = await LoadActiveAsync(id, cancellationToken);
        EnsureDoctorOwns(followUp.DoctorId, "close");

        followUp.Status = FollowUpStatus.Cancelled;
        followUp.CancellationReason = reason;
        Close(followUp);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Map(followUp, Today());
    }

    public async Task<FollowUpPolicyDto> GetPolicyAsync(Guid clinicId, CancellationToken cancellationToken = default)
    {
        if (clinicId == Guid.Empty) throw new ArgumentException("Clinic id is required.");
        return MapPolicy(clinicId, await ResolvePolicyAsync(clinicId, cancellationToken));
    }

    public async Task<FollowUpPolicyDto> UpdatePolicyAsync(Guid clinicId, UpdateFollowUpPolicyDto dto, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);
        if (clinicId == Guid.Empty) throw new ArgumentException("Clinic id is required.");
        if (dto.ValidityDays is < 1 or > MaxValidityDays) throw new ArgumentException($"Validity must be between 1 and {MaxValidityDays} days.");
        if (!Enum.IsDefined(dto.PriceType)) throw new ArgumentException("Price type is invalid.");
        if (dto.PriceType == FollowUpPriceType.Free)
        {
            // The value is irrelevant for a free follow-up; keep it clean.
        }
        else if (dto.PriceType == FollowUpPriceType.Fixed && dto.PriceValue < 0)
            throw new ArgumentException("The fixed follow-up price cannot be negative.");
        else if (dto.PriceType == FollowUpPriceType.Discount && dto.PriceValue is < 0 or > 100)
            throw new ArgumentException("The discount percentage must be between 0 and 100.");

        if (!await _repository.ClinicExistsAsync(clinicId, cancellationToken))
            throw new KeyNotFoundException("Clinic was not found.");

        var policy = await _repository.GetPolicyAsync(clinicId, cancellationToken);
        if (policy is null)
        {
            policy = new FollowUpPolicy { ClinicId = clinicId };
            await _repository.AddPolicyAsync(policy, cancellationToken);
        }

        policy.IsEnabled = dto.IsEnabled;
        policy.ValidityDays = dto.ValidityDays;
        policy.PriceType = dto.PriceType;
        policy.PriceValue = dto.PriceType == FollowUpPriceType.Free ? 0 : Math.Round(dto.PriceValue, 2);
        policy.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapPolicy(clinicId, policy);
    }

    // ---------------- helpers

    private static FollowUpQuery Build(Guid? branchId, Guid? doctorId, IReadOnlyCollection<FollowUpStatus>? statuses, DateOnly? from, DateOnly? to, bool newestClosedFirst)
        => new() { BranchId = branchId, DoctorId = doctorId, Statuses = statuses, DueFrom = from, DueTo = to, NewestClosedFirst = newestClosedFirst };

    private async Task<FollowUp> LoadActiveAsync(Guid id, CancellationToken cancellationToken)
    {
        var followUp = await _repository.GetByIdAsync(id, cancellationToken)
            ?? throw new KeyNotFoundException("Follow-up was not found.");
        if (followUp.Status is not (FollowUpStatus.Open or FollowUpStatus.Scheduled))
            throw new InvalidOperationException("This follow-up is already closed.");
        return followUp;
    }

    private void Close(FollowUp followUp)
    {
        followUp.ClosedAt = DateTime.UtcNow;
        followUp.ClosedByUserId = _currentUser.UserId;
        followUp.ClosedByName = _currentUser.UserName;
        followUp.UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>A doctor-linked account may only act on its own patients' follow-ups.</summary>
    private void EnsureDoctorOwns(Guid ownerDoctorId, string verb)
    {
        if (_currentUser.DoctorId is Guid currentDoctorId && currentDoctorId != ownerDoctorId)
            throw new InvalidOperationException($"You can only {verb} your own follow-ups.");
    }

    private async Task<FollowUpPolicy> ResolvePolicyAsync(Guid clinicId, CancellationToken cancellationToken)
        => await _repository.GetPolicyAsync(clinicId, cancellationToken)
           ?? new FollowUpPolicy { ClinicId = clinicId }; // defaults: enabled, 7 days, free

    private static DateOnly Today() => DateOnly.FromDateTime(DateTime.Today);

    private static string? CleanText(string? value, int maxLength, string label)
    {
        var text = value?.Trim();
        if (string.IsNullOrEmpty(text)) return null;
        if (text.Length > maxLength) throw new ArgumentException($"{label} cannot exceed {maxLength} characters.");
        return text;
    }

    private static FollowUpPolicyDto MapPolicy(Guid clinicId, FollowUpPolicy policy) => new()
    {
        ClinicId = clinicId,
        IsEnabled = policy.IsEnabled,
        ValidityDays = policy.ValidityDays,
        PriceType = policy.PriceType,
        PriceValue = policy.PriceValue
    };

    private static FollowUpDto Map(FollowUp x, DateOnly today) => new()
    {
        Id = x.Id,
        PatientId = x.PatientId,
        PatientName = x.Patient?.FullName ?? string.Empty,
        PatientNumber = x.Patient?.PatientNumber,
        MedicalVisitId = x.MedicalVisitId,
        VisitDate = x.MedicalVisit?.VisitDate ?? default,
        DoctorId = x.DoctorId,
        DoctorName = x.Doctor?.FullName ?? string.Empty,
        BranchId = x.BranchId,
        BranchName = x.Branch?.Name,
        DueDate = x.DueDate,
        EligibleUntil = x.EligibleUntil,
        Status = x.Status,
        IsOverdue = x.Status == FollowUpStatus.Open && x.DueDate < today,
        Notes = x.Notes,
        Result = x.Result,
        CancellationReason = x.CancellationReason,
        PriceType = x.PriceType,
        PriceValue = x.PriceValue,
        FollowUpAppointmentId = x.FollowUpAppointmentId,
        FollowUpVisitId = x.FollowUpVisitId,
        CreatedAt = x.CreatedAt,
        CreatedByName = x.CreatedByName,
        ClosedAt = x.ClosedAt,
        ClosedByName = x.ClosedByName
    };
}
