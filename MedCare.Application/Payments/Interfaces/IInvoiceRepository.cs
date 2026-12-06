using MedCare.Domain.Payments;
namespace MedCare.Application.Payments.Interfaces;
public interface IInvoiceRepository
{
    Task<Invoice?> GetByIdAsync(Guid id,CancellationToken cancellationToken = default);
    Task<Invoice?> GetByAppointmentIdAsync(Guid appointmentId,CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Invoice>> GetByPatientAsync(Guid patientId,CancellationToken cancellationToken = default);
    Task AddAsync(Invoice invoice,CancellationToken cancellationToken = default);
}
