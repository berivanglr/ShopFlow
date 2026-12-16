using ClosedXML.Excel;
using ShopFlow.Application.Abstractions.Services;
using ShopFlow.Application.DTOs.Reports;

namespace ShopFlow.Infrastructure.Services;

public sealed class ClosedXmlExcelExportService : IExcelExportService
{
    public byte[] ExportSalesReport(IReadOnlyList<SalesReportRowDto> rows)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Satış Raporu");

        var headers = new[]
        {
            "Sipariş No", "Tarih (UTC)", "Müşteri", "Şehir",
            "Durum", "Ara Toplam", "İndirim", "Kargo", "Genel Toplam"
        };

        for (var col = 0; col < headers.Length; col++)
        {
            var cell = sheet.Cell(1, col + 1);
            cell.Value = headers[col];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.DarkSlateBlue;
            cell.Style.Font.FontColor = XLColor.White;
        }

        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            var r = i + 2;

            sheet.Cell(r, 1).Value = row.OrderNumber;
            sheet.Cell(r, 2).Value = row.CreatedAt;
            sheet.Cell(r, 3).Value = row.CustomerName;
            sheet.Cell(r, 4).Value = row.City;
            sheet.Cell(r, 5).Value = row.Status;
            sheet.Cell(r, 6).Value = row.SubTotal;
            sheet.Cell(r, 7).Value = row.DiscountTotal;
            sheet.Cell(r, 8).Value = row.ShippingCost;
            sheet.Cell(r, 9).Value = row.GrandTotal;

            for (var c = 6; c <= 9; c++)
                sheet.Cell(r, c).Style.NumberFormat.Format = "#,##0.00 ₺";
        }

        sheet.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }
}