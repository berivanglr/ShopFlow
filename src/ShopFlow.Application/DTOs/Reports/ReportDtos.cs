namespace ShopFlow.Application.DTOs.Reports;

public sealed record TopSellingProductDto(
    Guid ProductId,
    string ProductName,
    string ProductSku,
    int TotalQuantitySold,
    decimal TotalRevenue);

public sealed record DailySalesDto(
    DateOnly Date,
    int OrderCount,
    decimal Revenue);

public sealed record DashboardSummaryDto(
    decimal TotalRevenue,
    decimal MonthlyRevenue,
    int TotalOrders,
    int PendingOrders,
    int TotalActiveProducts,
    int LowStockProductsCount,
    IReadOnlyList<TopSellingProductDto> TopSellingProducts,
    IReadOnlyList<DailySalesDto> Last7DaysSales);

public sealed record SalesReportRowDto(
    string OrderNumber,
    DateTime CreatedAt,
    string CustomerName,
    string City,
    string Status,
    decimal SubTotal,
    decimal DiscountTotal,
    decimal ShippingCost,
    decimal GrandTotal);