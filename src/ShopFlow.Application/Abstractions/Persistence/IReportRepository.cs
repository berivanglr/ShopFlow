using ShopFlow.Application.DTOs.Reports;

namespace ShopFlow.Application.Abstractions.Persistence;

public interface IReportRepository
{
    Task<DashboardSummaryDto> GetDashboardSummaryAsync(DateTime utcNow, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SalesReportRowDto>> GetSalesReportRowsAsync(DateTime? fromDate, DateTime? toDate, CancellationToken cancellationToken = default);
}