using ShopFlow.Application.Common.Models;
using ShopFlow.Application.DTOs.Reports;

namespace ShopFlow.Application.Abstractions.Services;

public interface IReportService
{
    Task<Result<DashboardSummaryDto>> GetDashboardSummaryAsync(CancellationToken cancellationToken = default);
    Task<Result<byte[]>> ExportSalesReportExcelAsync(DateTime? fromDate, DateTime? toDate, CancellationToken cancellationToken = default);
}