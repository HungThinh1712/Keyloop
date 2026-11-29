using BuildingBlocks.Domain;

namespace ResourceService.Domain;

public sealed class Technician : AggregateRoot
{
    private readonly List<string> _qualifications = [];
    private readonly List<DailyWindow> _windows = [];

    public Guid DealershipId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public IReadOnlyCollection<string> Qualifications => _qualifications;
    public IReadOnlyCollection<DailyWindow> Windows => _windows;

    private Technician()
    {
    }

    public Technician(Guid id, Guid dealershipId, string name, IEnumerable<string> qualifications, IEnumerable<DailyWindow> windows) : base(id)
    {
        DealershipId = dealershipId;
        Name = name.Trim();
        _qualifications.AddRange(qualifications.Select(code => code.Trim().ToUpperInvariant()));
        _windows.AddRange(windows);
    }
}

public sealed class ServiceBay : AggregateRoot
{
    private readonly List<string> _capabilities = [];
    private readonly List<DailyWindow> _windows = [];

    public Guid DealershipId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public IReadOnlyCollection<string> Capabilities => _capabilities;
    public IReadOnlyCollection<DailyWindow> Windows => _windows;

    private ServiceBay()
    {
    }

    public ServiceBay(Guid id, Guid dealershipId, string name, IEnumerable<string> capabilities, IEnumerable<DailyWindow> windows) : base(id)
    {
        DealershipId = dealershipId;
        Name = name.Trim();
        _capabilities.AddRange(capabilities.Select(code => code.Trim().ToUpperInvariant()));
        _windows.AddRange(windows);
    }
}

public enum ReservationStatus
{
    Held,
    Confirmed,
    Released,
    Expired
}

