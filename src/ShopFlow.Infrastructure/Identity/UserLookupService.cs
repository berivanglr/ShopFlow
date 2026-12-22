using Microsoft.EntityFrameworkCore;
using ShopFlow.Application.Abstractions.Services;
using ShopFlow.Infrastructure.Persistence;

namespace ShopFlow.Infrastructure.Identity;

public sealed class UserLookupService(ShopFlowDbContext dbContext) : IUserLookupService
{
    public async Task<IReadOnlyDictionary<Guid, string>> GetDisplayNamesAsync(
        IEnumerable<Guid> userIds,
        CancellationToken cancellationToken = default)
    {
        var ids = userIds.Where(id => id != Guid.Empty).Distinct().ToList();
        if (ids.Count == 0)
            return new Dictionary<Guid, string>();

        return await dbContext.Users
            .AsNoTracking()
            .Where(u => ids.Contains(u.Id))
            .ToDictionaryAsync(
                u => u.Id,
                u => !string.IsNullOrWhiteSpace(u.UserName) && !u.UserName.Contains('@')
                    ? u.UserName
                    : $"{u.FirstName} {u.LastName}".Trim(),
                cancellationToken);
    }
}