using MedCare.Application.Common.Interfaces;
using MedCare.Application.Patients.DTOs;
using MedCare.Application.Patients.Interfaces;
using MedCare.Domain.Patients;

namespace MedCare.Application.Patients.Services;

public class PatientService : IPatientService
{
    private readonly IPatientRepository _patientRepository;
    private readonly IUnitOfWork _unitOfWork;

    public PatientService(IPatientRepository patientRepository,IUnitOfWork unitOfWork)
    {
        _patientRepository = patientRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<PatientListDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var patients = await _patientRepository.GetAllAsync(cancellationToken);

        return patients.Select(x => new PatientListDto
        {
            Id = x.Id,
            PatientNumber = x.PatientNumber,
            FullName = x.FullName,
            PhoneNumber = x.PhoneNumber,
            Gender = x.Gender,
            CreatedAt = x.CreatedAt
        }).ToList();
    }

    public async Task<PatientDetailsDto?> GetByIdAsync(Guid id,CancellationToken cancellationToken = default)
    {
        var patient = await _patientRepository.GetByIdAsync(id,cancellationToken);
        return patient is null ? null : MapToDetailsDto(patient);
    }

    public async Task<PatientDetailsDto?> GetByPatientNumberAsync(int patientNumber,CancellationToken cancellationToken = default)
    {
        if (patientNumber < 2)
        {
            return null;
        }
        var patient = await _patientRepository.GetByPatientNumberAsync(patientNumber,cancellationToken);
        return patient is null ? null : MapToDetailsDto(patient);
    }

    public async Task<PatientDetailsDto> CreateAsync(CreatePatientDto dto,CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);

        var fullName = dto.FullName?.Trim();
        var phoneNumber = dto.PhoneNumber?.Trim();

        if (string.IsNullOrWhiteSpace(fullName))
        {
            throw new ArgumentException("اسم المريض مطلوب.");
        }

        if (fullName.Length > 250)
        {
            throw new ArgumentException("اسم المريض يجب ألا يتجاوز 250 حرفًا.");
        }

        if (string.IsNullOrWhiteSpace(phoneNumber))
        {
            throw new ArgumentException("رقم الهاتف مطلوب.");
        }

        if (phoneNumber.Length > 50)
        {
            throw new ArgumentException("رقم الهاتف يجب ألا يتجاوز 50 حرفًا.");
        }

        if (dto.Email?.Length > 200)
        {
            throw new ArgumentException("البريد الإلكتروني يجب ألا يتجاوز 200 حرف.");
        }

        if (dto.Address?.Length > 500)
        {
            throw new ArgumentException("العنوان يجب ألا يتجاوز 500 حرف.");
        }

        if (dto.DateOfBirth.HasValue && dto.DateOfBirth.Value.Date > DateTime.UtcNow.Date)
        {
            throw new ArgumentException("تاريخ الميلاد لا يمكن أن يكون في المستقبل.");
        }

        if (!Enum.IsDefined(dto.Gender))
        {
            throw new ArgumentException("نوع الجنس غير صحيح.");
        }

        var patient = new Patient
        {
            FullName = fullName,
            PhoneNumber = phoneNumber,
            Email = string.IsNullOrWhiteSpace(dto.Email) ? null : dto.Email.Trim(),
            DateOfBirth = dto.DateOfBirth,
            Gender = dto.Gender,
            Address = string.IsNullOrWhiteSpace(dto.Address) ? null : dto.Address.Trim(),
            Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim()
        };

        await _patientRepository.AddAsync(patient,cancellationToken);
        if (dto.BranchId.HasValue && dto.BranchId.Value != Guid.Empty)
            await _patientRepository.AddToBranchAsync(patient.Id, dto.BranchId.Value, cancellationToken);
        else
            await _patientRepository.AddToDefaultBranchAsync(patient.Id, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapToDetailsDto(patient);
    }

    private static PatientDetailsDto MapToDetailsDto(Patient patient)
    {
        return new PatientDetailsDto
        {
            Id = patient.Id,
            PatientNumber = patient.PatientNumber,
            FullName = patient.FullName,
            PhoneNumber = patient.PhoneNumber,
            Email = patient.Email,
            DateOfBirth = patient.DateOfBirth,
            Gender = patient.Gender,
            Address = patient.Address,
            Notes = patient.Notes,
            CreatedAt = patient.CreatedAt,
            UpdatedAt = patient.UpdatedAt,
            IsActive = patient.IsActive
        };
    }

    public async Task<PatientDetailsDto?> UpdateAsync(Guid id,UpdatePatientDto dto,CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);

        var patient = await _patientRepository.GetByIdAsync(id, cancellationToken);

        if (patient is null)
            return null;

        var fullName = dto.FullName?.Trim();
        var phoneNumber = dto.PhoneNumber?.Trim();

        if (string.IsNullOrWhiteSpace(fullName))
            throw new ArgumentException("اسم المريض مطلوب.");

        if (fullName.Length > 250)
            throw new ArgumentException("اسم المريض يجب ألا يتجاوز 250 حرفًا.");

        if (string.IsNullOrWhiteSpace(phoneNumber))
            throw new ArgumentException("رقم الهاتف مطلوب.");

        if (phoneNumber.Length > 50)
            throw new ArgumentException("رقم الهاتف يجب ألا يتجاوز 50 حرفًا.");

        if (dto.Email?.Length > 200)
            throw new ArgumentException("البريد الإلكتروني يجب ألا يتجاوز 200 حرف.");

        if (dto.Address?.Length > 500)
            throw new ArgumentException("العنوان يجب ألا يتجاوز 500 حرف.");

        if (dto.DateOfBirth.HasValue && dto.DateOfBirth.Value.Date > DateTime.UtcNow.Date)
        {
            throw new ArgumentException("تاريخ الميلاد لا يمكن أن يكون في المستقبل.");
        }

        if (!Enum.IsDefined(dto.Gender))
            throw new ArgumentException("نوع الجنس غير صحيح.");

        patient.FullName = fullName;
        patient.PhoneNumber = phoneNumber;
        patient.Email = string.IsNullOrWhiteSpace(dto.Email) ? null : dto.Email.Trim();

        patient.DateOfBirth = dto.DateOfBirth;
        patient.Gender = dto.Gender;

        patient.Address = string.IsNullOrWhiteSpace(dto.Address) ? null : dto.Address.Trim();

        patient.Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim();

        patient.UpdatedAt = DateTime.UtcNow;
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapToDetailsDto(patient);
    }

    public async Task<bool> SetActiveStatusAsync(Guid id,bool isActive,CancellationToken cancellationToken = default)
    {
        var patient = await _patientRepository.GetByIdAsync(id, cancellationToken);

        if (patient is null)
            return false;

        patient.IsActive = isActive;
        patient.UpdatedAt = DateTime.UtcNow;
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<PatientSearchResultDto> SearchAsync(PatientSearchDto searchDto,CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(searchDto);

        if (searchDto.PageNumber < 1)
            throw new ArgumentException("رقم الصفحة يجب أن يكون 1 أو أكبر.");

        if (searchDto.PageSize < 1 || searchDto.PageSize > 100)
            throw new ArgumentException("حجم الصفحة يجب أن يكون بين 1 و100.");

        searchDto.SearchTerm = searchDto.SearchTerm?.Trim();
        var (patients, totalCount) = await _patientRepository.SearchAsync(searchDto, cancellationToken);

        return new PatientSearchResultDto
        {
            Items = patients.Select(x => new PatientListDto
            {
                Id = x.Id,
                PatientNumber = x.PatientNumber,
                FullName = x.FullName,
                PhoneNumber = x.PhoneNumber,
                Gender = x.Gender,
                CreatedAt = x.CreatedAt
            }).ToList(),

            TotalCount = totalCount,
            PageNumber = searchDto.PageNumber,
            PageSize = searchDto.PageSize
        };
    }

}
