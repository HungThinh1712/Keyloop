using System.Diagnostics.Metrics;

namespace BuildingBlocks.Observability;

public static class BookingMetrics
{
    public const string MeterName = "Keyloop.Booking";
    private static readonly Meter Meter = new(MeterName);

    public static readonly Counter<long> BookingSuccess = Meter.CreateCounter<long>("booking.success");
    public static readonly Counter<long> BookingConflict = Meter.CreateCounter<long>("booking.conflict");
    public static readonly Counter<long> ReservationFailure = Meter.CreateCounter<long>("reservation.failure");
    public static readonly Counter<long> SagaFailure = Meter.CreateCounter<long>("saga.failure");
    public static readonly Counter<long> CacheHits = Meter.CreateCounter<long>("cache.hit");
    public static readonly Counter<long> CacheMisses = Meter.CreateCounter<long>("cache.miss");
}
