using ShopFlow.Application.Abstractions.Persistence;
using ShopFlow.Application.Abstractions.Services;
using ShopFlow.Application.Common.Models;
using ShopFlow.Application.DTOs.Reports;

namespace ShopFlow.Application.Services;

public sealed class ReportService(
    IReportRepository reportRepository,
    IExcelExportService excelExportService,
    TimeProvider timeProvider) : IReportService
{
    public async Task<Result<DashboardSummaryDto>> GetDashboardSummaryAsync(CancellationToken cancellationToken = default)
    {
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var summary = await reportRepository.GetDashboardSummaryAsync(utcNow, cancellationToken);
        return Result.Success(summary);
    }

    public async Task<Result<byte[]>> ExportSalesReportExcelAsync(
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken = default)
    {
        var rows = await reportRepository.GetSalesReportRowsAsync(fromDate, toDate, cancellationToken);
        var excelBytes = excelExportService.ExportSalesReport(rows);
        return Result.Success(excelBytes);
    }
}