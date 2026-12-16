using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShopFlow.Application.Abstractions.Services;
using ShopFlow.Domain.Common;

namespace ShopFlow.Api.Controllers;

[Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Manager}")]
public sealed class ReportsController(IReportService reportService) : ApiControllerBase
{
    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboard(CancellationToken cancellationToken)
        => HandleResult(await reportService.GetDashboardSummaryAsync(cancellationToken));

    [HttpGet("sales/excel")]
    public async Task<IActionResult> ExportSalesExcel(
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        CancellationToken cancellationToken = default)
    {
        var result = await reportService.ExportSalesReportExcelAsync(fromDate, toDate, cancellationToken);
        if (result.IsFailure)
            return HandleResult(result);

        var fileName = $"ShopFlow-Satis-Raporu-{DateTime.UtcNow:yyyyMMdd}.xlsx";
        return File(
            result.Value,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            fileName);
    }
}