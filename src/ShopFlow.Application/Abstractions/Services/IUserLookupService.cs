namespace ShopFlow.Application.Abstractions.Services;

public interface IUserLookupService
{
    Task<IReadOnlyDictionary<Guid, string>> GetDisplayNamesAsync(
        IEnumerable<Guid> userIds,
        CancellationToken cancellationToken = default);
}