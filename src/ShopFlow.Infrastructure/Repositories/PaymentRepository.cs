using Microsoft.EntityFrameworkCore;
using ShopFlow.Application.Abstractions.Persistence;
using ShopFlow.Domain.Entities;
using ShopFlow.Domain.Enums;
using ShopFlow.Infrastructure.Persistence;

namespace ShopFlow.Infrastructure.Repositories;

public sealed class PaymentRepository(ShopFlowDbContext dbContext) : IPaymentRepository
{
    public async Task<IReadOnlyList<Payment>> GetByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default)
        => await dbContext.Payments
            .AsNoTracking()
            .Where(p => p.OrderId == orderId)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync(cancellationToken);

    public Task<Payment?> GetSucceededByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default)
        => dbContext.Payments
            .FirstOrDefaultAsync(p => p.OrderId == orderId && p.Status == PaymentStatus.Succeeded, cancellationToken);

    public async Task AddAsync(Payment payment, CancellationToken cancellationToken = default)
        => await dbContext.Payments.AddAsync(payment, cancellationToken);
}