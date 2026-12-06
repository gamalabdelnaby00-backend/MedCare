using MedCare.Application.Services.Interfaces;
using MedCare.Domain.Services;
using MedCare.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace MedCare.Infrastructure.Repositories;

public class ClinicServiceRepository : IClinicServiceRepository
{
    private readonly MedCareDbContext _context;

    public ClinicServiceRepository(MedCareDbContext context)
    {
        _context = context;
    }

    public async Task<ClinicService?> GetByIdAsync(Guid id,CancellationToken cancellationToken = default)
    {
        return await _context.ClinicServices.FirstOrDefaultAsync(x => x.Id == id,cancellationToken);
    }

    public async Task<IReadOnlyList<ClinicService>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _context.ClinicServices.OrderBy(x => x.Name).ToListAsync(cancellationToken);
    }

    public async Task AddAsync(ClinicService clinicService,CancellationToken cancellationToken = default)
    {
        await _context.ClinicServices.AddAsync(clinicService,cancellationToken);
    }
}