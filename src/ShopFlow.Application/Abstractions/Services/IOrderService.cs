using ShopFlow.Application.Common.Models;
using ShopFlow.Application.DTOs.Orders;

namespace ShopFlow.Application.Abstractions.Services;

public interface IOrderService
{
    Task<Result<OrderDetailDto>> CreateFromCartAsync(Guid userId, CreateOrderRequest request, CancellationToken cancellationToken = default);
    Task<Result<PagedResult<OrderSummaryDto>>> GetMyOrdersAsync(Guid userId, int pageNumber = 1, int pageSize = 10, CancellationToken cancellationToken = default);
    Task<Result<OrderDetailDto>> GetByIdAsync(Guid orderId, Guid requesterUserId, bool isAdminOrManager, CancellationToken cancellationToken = default);
    Task<Result<PagedResult<OrderSummaryDto>>> GetAllForAdminAsync(OrderFilterQuery query, CancellationToken cancellationToken = default);
    Task<Result<OrderDetailDto>> CancelAsync(Guid orderId, Guid requesterUserId, bool isAdminOrManager, CancelOrderRequest request, CancellationToken cancellationToken = default);
    Task<Result<OrderDetailDto>> MarkAsPreparingAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task<Result<OrderDetailDto>> ShipAsync(Guid orderId, ShipOrderRequest request, CancellationToken cancellationToken = default);
    Task<Result<OrderDetailDto>> DeliverAsync(Guid orderId, CancellationToken cancellationToken = default);
}