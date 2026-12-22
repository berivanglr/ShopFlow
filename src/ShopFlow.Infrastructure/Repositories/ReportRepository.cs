using Microsoft.EntityFrameworkCore;
using ShopFlow.Application.Abstractions.Persistence;
using ShopFlow.Application.DTOs.Reports;
using ShopFlow.Domain.Enums;
using ShopFlow.Infrastructure.Persistence;

namespace ShopFlow.Infrastructure.Repositories;

public sealed class ReportRepository(ShopFlowDbContext dbContext) : IReportRepository
{
    public async Task<DashboardSummaryDto> GetDashboardSummaryAsync(
        DateTime utcNow,
        CancellationToken cancellationToken = default)
    {
        var monthStart = new DateTime(utcNow.Year, utcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var sevenDaysAgo = DateTime.SpecifyKind(utcNow.Date.AddDays(-6), DateTimeKind.Utc);

        var validOrders = dbContext.Orders
            .AsNoTracking()
            .Where(o => o.Status != OrderStatus.Cancelled && o.Status != OrderStatus.Refunded);

        var totalRevenue = await validOrders.SumAsync(o => (decimal?)o.GrandTotal, cancellationToken) ?? 0m;
        var monthlyRevenue = await validOrders
            .Where(o => o.CreatedAt >= monthStart)
            .SumAsync(o => (decimal?)o.GrandTotal, cancellationToken) ?? 0m;

        var totalOrders = await dbContext.Orders.CountAsync(cancellationToken);
        var pendingOrders = await dbContext.Orders.CountAsync(o => o.Status == OrderStatus.Pending, cancellationToken);
        var totalActiveProducts = await dbContext.Products.CountAsync(p => p.IsActive, cancellationToken);
        var lowStockCount = await dbContext.Inventories.CountAsync(
            i => (i.QuantityOnHand - i.ReservedQuantity) <= i.CriticalThreshold,
            cancellationToken);

        var rawTopSelling = await dbContext.OrderItems
            .AsNoTracking()
            .Where(oi => oi.Order.Status != OrderStatus.Cancelled && oi.Order.Status != OrderStatus.Refunded)
            .GroupBy(oi => new { oi.ProductId, oi.ProductName, oi.ProductSku })
            .Select(g => new
            {
                g.Key.ProductId,
                g.Key.ProductName,
                g.Key.ProductSku,
                TotalQuantitySold = g.Sum(x => x.Quantity),
                TotalRevenue = g.Sum(x => x.UnitPrice * x.Quantity)
            })
            .OrderByDescending(x => x.TotalQuantitySold)
            .Take(5)
            .ToListAsync(cancellationToken);

        var topSelling = rawTopSelling
            .Select(x => new TopSellingProductDto(
                x.ProductId,
                x.ProductName,
                x.ProductSku,
                x.TotalQuantitySold,
                x.TotalRevenue))
            .ToList();

        var rawDailySales = await validOrders
            .Where(o => o.CreatedAt >= sevenDaysAgo)
            .GroupBy(o => o.CreatedAt.Date)
            .Select(g => new
            {
                Date = g.Key,
                OrderCount = g.Count(),
                Revenue = g.Sum(x => x.GrandTotal)
            })
            .OrderBy(x => x.Date)
            .ToListAsync(cancellationToken);

        var dailySales = rawDailySales
            .Select(x => new DailySalesDto(DateOnly.FromDateTime(x.Date), x.OrderCount, x.Revenue))
            .ToList();

        return new DashboardSummaryDto(
            totalRevenue,
            monthlyRevenue,
            totalOrders,
            pendingOrders,
            totalActiveProducts,
            lowStockCount,
            topSelling,
            dailySales);
    }

    public async Task<IReadOnlyList<SalesReportRowDto>> GetSalesReportRowsAsync(
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Orders.AsNoTracking();

        if (fromDate.HasValue)
            query = query.Where(o => o.CreatedAt >= DateTime.SpecifyKind(fromDate.Value, DateTimeKind.Utc));

        if (toDate.HasValue)
            query = query.Where(o => o.CreatedAt <= DateTime.SpecifyKind(toDate.Value, DateTimeKind.Utc));

        return await query
            .OrderByDescending(o => o.CreatedAt)
            .Select(o => new SalesReportRowDto(
                o.OrderNumber,
                o.CreatedAt,
                o.ShippingAddress.RecipientName,
                o.ShippingAddress.City,
                o.Status.ToString(),
                o.SubTotal,
                o.DiscountTotal,
                o.ShippingCost,
                o.GrandTotal))
            .ToListAsync(cancellationToken);
    }
}