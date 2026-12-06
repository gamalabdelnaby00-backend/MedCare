namespace MedCare.Application.Reports.DTOs;

public sealed record RevenueReportDto(
    decimal GrossRevenue,
    decimal Refunds,
    decimal NetRevenue,
    IReadOnlyList<RevenueByMethodDto> ByPaymentMethod);

public sealed record RevenueByMethodDto(
    int Method,
    string MethodName,
    decimal Amount,
    int Transactions);
