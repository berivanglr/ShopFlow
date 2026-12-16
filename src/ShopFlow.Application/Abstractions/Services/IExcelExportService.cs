using ShopFlow.Application.DTOs.Reports;

namespace ShopFlow.Application.Abstractions.Services;

public interface IExcelExportService
{
    byte[] ExportSalesReport(IReadOnlyList<SalesReportRowDto> rows);
}