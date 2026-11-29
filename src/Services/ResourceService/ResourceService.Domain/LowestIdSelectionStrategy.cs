using BuildingBlocks.Domain;

namespace ResourceService.Domain;

public sealed class LowestIdSelectionStrategy : IResourceSelectionStrategy
{
    public (Guid TechnicianId, Guid ServiceBayId)? Select(IReadOnlyList<Guid> technicianIds, IReadOnlyList<Guid> serviceBayIds)
    {
        if (technicianIds.Count == 0 || serviceBayIds.Count == 0)
        {
            return null;
        }

        return (technicianIds.OrderBy(id => id).First(), serviceBayIds.OrderBy(id => id).First());
    }
}
