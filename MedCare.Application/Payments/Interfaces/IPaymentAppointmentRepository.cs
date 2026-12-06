using MedCare.Domain.Appointments;

namespace MedCare.Application.Payments.Interfaces;

public interface IPaymentAppointmentRepository
{
    Task<Appointment?> GetForInvoiceAsync(Guid appointmentId, CancellationToken cancellationToken = default);
}
