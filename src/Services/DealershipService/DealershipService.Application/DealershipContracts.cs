using BuildingBlocks.Domain;

namespace DealershipService.Application;

public sealed record ServiceTypeSnapshot(
    Guid DealershipId,
    Guid ServiceTypeId,
    string Name,
    int DurationMinutes,
    string TimeZoneId,
    IReadOnlyList<string> RequiredQualifications,
    IReadOnlyList<string> RequiredCapabilities,
    IReadOnlyList<DailyWindow> Hours);

public interface IDealershipReader
{
    Task<ServiceTypeSnapshot?> GetServiceTypeAsync(Guid dealershipId, Guid serviceTypeId, CancellationToken cancellationToken);
}

public interface IDealershipCache
{
    Task RemoveServiceTypeAsync(Guid dealershipId, Guid serviceTypeId);
}
