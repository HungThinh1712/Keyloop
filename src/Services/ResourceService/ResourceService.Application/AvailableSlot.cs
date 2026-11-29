namespace ResourceService.Application;

public sealed record AvailableSlot(DateTime StartTimeUtc, DateTime EndTimeUtc);

public interface IResourceReservationService
{
    Task<ReservationResult> ReserveAsync(ReserveResourceCommand command, CancellationToken cancellationToken);
    Task<ReservationResult> ConfirmAsync(Guid reservationId, CancellationToken cancellationToken);
    Task<ReservationResult> ReleaseAsync(Guid reservationId, CancellationToken cancellationToken);
    Task<ReservationResult?> GetAsync(Guid reservationId, CancellationToken cancellationToken);
    Task<IReadOnlyList<AvailableSlot>> GetAvailabilityAsync(Guid dealershipId, DateOnly localDate, int durationMinutes, IReadOnlyCollection<string> qualifications, IReadOnlyCollection<string> capabilities, string timeZoneId, CancellationToken cancellationToken);
}
