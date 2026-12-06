using MedCare.Application.Common.Interfaces;
using MedCare.Application.MedicalRecords.DTOs;
using MedCare.Application.MedicalRecords.Interfaces;
using MedCare.Domain.MedicalRecords;

namespace MedCare.Application.MedicalRecords.Services;

public sealed class LabOrderService(
    ILabOrderRepository labOrderRepository,
    IMedicalRecordRepository medicalRecordRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserService? currentUser = null) : ILabOrderService
{
    public async Task<LabOrderDetailsDto> CreateAsync(CreateLabOrderDto dto, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);
        if (dto.MedicalVisitId == Guid.Empty) throw new ArgumentException("Medical visit ID is required.");
        var testName = dto.TestName?.Trim();
        if (string.IsNullOrWhiteSpace(testName)) throw new ArgumentException("Test name is required.");
        if (testName.Length > 300) throw new ArgumentException("Test name cannot exceed 300 characters.");

        var visit = await medicalRecordRepository.GetVisitByIdAsync(dto.MedicalVisitId, cancellationToken);
        if (visit is null)
            throw new KeyNotFoundException("Medical visit was not found.");
        if (currentUser?.DoctorId is Guid currentDoctorId && visit.DoctorId != currentDoctorId)
            throw new InvalidOperationException("You can only request lab tests for your own visits.");

        var order = new LabOrder
        {
            MedicalVisitId = dto.MedicalVisitId,
            TestName = testName,
            TestCode = Clean(dto.TestCode, 100),
            Instructions = Clean(dto.Instructions, 2000),
            OrderedAt = DateTime.UtcNow,
            Status = LabOrderStatus.Pending
        };

        await labOrderRepository.AddAsync(order, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Map(order);
    }

    public async Task<LabOrderDetailsDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (id == Guid.Empty) throw new ArgumentException("Lab order ID is required.");
        var order = await labOrderRepository.GetByIdAsync(id, cancellationToken);
        return order is null ? null : Map(order);
    }

    public async Task<IReadOnlyList<LabOrderDetailsDto>> GetByMedicalVisitAsync(Guid medicalVisitId, CancellationToken cancellationToken = default)
    {
        if (medicalVisitId == Guid.Empty) throw new ArgumentException("Medical visit ID is required.");
        if (await medicalRecordRepository.GetVisitByIdAsync(medicalVisitId, cancellationToken) is null)
            throw new KeyNotFoundException("Medical visit was not found.");
        var orders = await labOrderRepository.GetByMedicalVisitAsync(medicalVisitId, cancellationToken);
        return orders.Select(Map).ToList();
    }

    public async Task<LabOrderDetailsDto> AddResultAsync(Guid id, AddLabResultDto dto, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);
        var order = await GetRequiredOrderAsync(id, cancellationToken);
        if (order.Status is LabOrderStatus.Completed or LabOrderStatus.Cancelled)
            throw new InvalidOperationException("Results cannot be added to a completed or cancelled order.");

        var value = dto.ResultValue?.Trim();
        if (string.IsNullOrWhiteSpace(value)) throw new ArgumentException("Result value is required.");
        if (value.Length > 500) throw new ArgumentException("Result value cannot exceed 500 characters.");

        order.Results.Add(new LabResult
        {
            ResultValue = value,
            Unit = Clean(dto.Unit, 100),
            ReferenceRange = Clean(dto.ReferenceRange, 300),
            Notes = Clean(dto.Notes, 2000),
            ResultDate = DateTime.UtcNow
        });
        if (order.Status == LabOrderStatus.Pending) order.Status = LabOrderStatus.InProgress;

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Map(order);
    }

    public async Task<LabOrderDetailsDto> UpdateStatusAsync(Guid id, LabOrderStatus status, CancellationToken cancellationToken = default)
    {
        var order = await GetRequiredOrderAsync(id, cancellationToken);
        if (!Enum.IsDefined(status)) throw new ArgumentOutOfRangeException(nameof(status), "Invalid lab order status.");
        if (order.Status is LabOrderStatus.Completed or LabOrderStatus.Cancelled)
            throw new InvalidOperationException("A completed or cancelled order cannot be changed.");
        if (status == LabOrderStatus.Pending)
            throw new InvalidOperationException("An order cannot be moved back to pending.");
        if (status == LabOrderStatus.Completed && order.Results.Count == 0)
            throw new InvalidOperationException("An order cannot be completed before at least one result is recorded.");

        order.Status = status;
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Map(order);
    }

    private async Task<LabOrder> GetRequiredOrderAsync(Guid id, CancellationToken cancellationToken)
    {
        if (id == Guid.Empty) throw new ArgumentException("Lab order ID is required.");
        return await labOrderRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new KeyNotFoundException("Lab order was not found.");
    }

    private static LabOrderDetailsDto Map(LabOrder order) => new()
    {
        Id = order.Id,
        MedicalVisitId = order.MedicalVisitId,
        TestName = order.TestName,
        TestCode = order.TestCode,
        Instructions = order.Instructions,
        OrderedAt = order.OrderedAt,
        Status = order.Status,
        Results = order.Results.OrderBy(x => x.ResultDate).Select(x => new LabResultDetailsDto
        {
            Id = x.Id,
            ResultValue = x.ResultValue,
            Unit = x.Unit,
            ReferenceRange = x.ReferenceRange,
            Notes = x.Notes,
            ResultDate = x.ResultDate
        }).ToList()
    };

    private static string? Clean(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var cleaned = value.Trim();
        if (cleaned.Length > maxLength) throw new ArgumentException($"Text cannot exceed {maxLength} characters.");
        return cleaned;
    }
}
