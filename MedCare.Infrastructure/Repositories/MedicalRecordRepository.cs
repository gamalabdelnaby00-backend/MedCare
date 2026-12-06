using MedCare.Application.MedicalRecords.Interfaces;
using MedCare.Domain.MedicalRecords;
using MedCare.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace MedCare.Infrastructure.Repositories;

public class MedicalRecordRepository : IMedicalRecordRepository
{
    private readonly MedCareDbContext _context;
    private readonly IHttpContextAccessor _accessor;

    public MedicalRecordRepository(MedCareDbContext context, IHttpContextAccessor accessor)
    {
        _context = context;
        _accessor = accessor;
    }

    private bool IsAdmin => _accessor.HttpContext?.User?.IsInRole("Admin") == true;
    private Guid? CurrentUserId => Guid.TryParse(_accessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    public async Task<MedicalRecord?> GetByPatientIdAsync(Guid patientId, CancellationToken cancellationToken = default)
    {
        var query = _context.MedicalRecords.AsQueryable();
        if (_accessor.HttpContext?.User?.Identity?.IsAuthenticated == true && !IsAdmin)
        {
            var userId = CurrentUserId;
            if (!userId.HasValue) return null;
            query = query.Where(x => _context.PatientBranches.Any(pb => pb.PatientId == x.PatientId &&
                _context.UserBranches.Any(ub => ub.UserId == userId && ub.BranchId == pb.BranchId && ub.IsActive && ub.Branch.IsActive)));
        }
        return await query
            .Include(x => x.Patient)
            .Include(x => x.Visits)
                .ThenInclude(x => x.Doctor)
            .Include(x => x.Visits)
                .ThenInclude(x => x.Diagnoses)
            .Include(x => x.Visits)
                .ThenInclude(x => x.VitalSigns)
            .FirstOrDefaultAsync(x => x.PatientId == patientId, cancellationToken);
    }

    public async Task<MedicalVisit?> GetVisitByIdAsync(Guid visitId, CancellationToken cancellationToken = default)
    {
        var query = _context.MedicalVisits.AsQueryable();
        if (_accessor.HttpContext?.User?.Identity?.IsAuthenticated == true && !IsAdmin)
        {
            var userId = CurrentUserId;
            if (!userId.HasValue) return null;
            query = query.Where(x => _context.UserBranches.Any(ub => ub.UserId == userId && ub.BranchId == x.Appointment.BranchId && ub.IsActive && ub.Branch.IsActive));
        }
        return await query
            .Include(x => x.Appointment)
            .Include(x => x.Doctor)
            .Include(x => x.Diagnoses)
            .Include(x => x.VitalSigns)
            .Include(x => x.Prescriptions)
                .ThenInclude(x => x.Items)
            .Include(x => x.Attachments)
            .Include(x => x.LabOrders)
                .ThenInclude(x => x.Results)
            .FirstOrDefaultAsync(x => x.Id == visitId, cancellationToken);
    }

    public Task<bool> HasVisitForAppointmentAsync(Guid appointmentId, CancellationToken cancellationToken = default)
    {
        var query = _context.MedicalVisits.AsQueryable();
        if (_accessor.HttpContext?.User?.Identity?.IsAuthenticated == true && !IsAdmin)
        {
            var userId = CurrentUserId;
            if (!userId.HasValue) return Task.FromResult(false);
            query = query.Where(x => _context.UserBranches.Any(ub => ub.UserId == userId && ub.BranchId == x.Appointment.BranchId && ub.IsActive && ub.Branch.IsActive));
        }
        return query.AnyAsync(x => x.AppointmentId == appointmentId, cancellationToken);
    }

    public async Task<IReadOnlyList<MedicalVisit>> GetVisitsByPatientAsync(Guid patientId, CancellationToken cancellationToken = default)
    {
        var query = _context.MedicalVisits.AsQueryable();
        if (_accessor.HttpContext?.User?.Identity?.IsAuthenticated == true && !IsAdmin)
        {
            var userId = CurrentUserId;
            if (!userId.HasValue) return [];
            query = query.Where(x => _context.UserBranches.Any(ub => ub.UserId == userId && ub.BranchId == x.Appointment.BranchId && ub.IsActive && ub.Branch.IsActive));
        }
        return await query
            .Include(x => x.Appointment)
            .Include(x => x.Doctor)
            .Where(x => x.Appointment.PatientId == patientId)
            .OrderByDescending(x => x.VisitDate)
            .ToListAsync(cancellationToken);
    }

    public async Task AddMedicalRecordAsync(MedicalRecord medicalRecord, CancellationToken cancellationToken = default)
    {
        await _context.MedicalRecords.AddAsync(medicalRecord, cancellationToken);
    }

    public async Task AddMedicalVisitAsync(MedicalVisit medicalVisit, CancellationToken cancellationToken = default)
    {
        await _context.MedicalVisits.AddAsync(medicalVisit, cancellationToken);
    }
}