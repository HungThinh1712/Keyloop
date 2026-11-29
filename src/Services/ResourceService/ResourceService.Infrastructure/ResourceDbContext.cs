using BuildingBlocks.Domain;
using BuildingBlocks.Observability;
using IntegrationEvents;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using ResourceService.Application;
using ResourceService.Domain;

namespace ResourceService.Infrastructure;

public sealed class ResourceDbContext : DbContext
{
    public ResourceDbContext(DbContextOptions<ResourceDbContext> options) : base(options)
    {
    }

    public DbSet<TechnicianRecord> Technicians => Set<TechnicianRecord>();
    public DbSet<TechnicianQualification> TechnicianQualifications => Set<TechnicianQualification>();
    public DbSet<TechnicianWindow> TechnicianWindows => Set<TechnicianWindow>();
    public DbSet<ServiceBayRecord> ServiceBays => Set<ServiceBayRecord>();
    public DbSet<BayCapability> BayCapabilities => Set<BayCapability>();
    public DbSet<BayWindow> BayWindows => Set<BayWindow>();
    public DbSet<ResourceReservation> Reservations => Set<ResourceReservation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ResourceReservation>(entity =>
        {
            entity.HasKey(item => item.Id);
            entity.HasIndex(item => item.SagaId).IsUnique();
            entity.Property(item => item.Status).HasConversion<string>().HasMaxLength(20);
            entity.Ignore(item => item.DomainEvents);
        });
        modelBuilder.Entity<TechnicianWindow>().Property(item => item.Day).HasConversion<int>();
        modelBuilder.Entity<BayWindow>().Property(item => item.Day).HasConversion<int>();
        Seed(modelBuilder);
        modelBuilder.AddInboxStateEntity();
        modelBuilder.AddOutboxMessageEntity();
        modelBuilder.AddOutboxStateEntity();
    }

    private static void Seed(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TechnicianRecord>().HasData(
            new TechnicianRecord { Id = DemoCatalog.TechnicianId, DealershipId = DemoCatalog.DealershipId, Name = "Minh Technician" },
            new TechnicianRecord { Id = DemoCatalog.UnqualifiedTechnicianId, DealershipId = DemoCatalog.DealershipId, Name = "Body Technician" });
        modelBuilder.Entity<TechnicianQualification>().HasData(
            new TechnicianQualification { Id = Guid.Parse("55555555-5555-5555-5555-555555555561"), TechnicianId = DemoCatalog.TechnicianId, Code = "OIL" },
            new TechnicianQualification { Id = Guid.Parse("55555555-5555-5555-5555-555555555562"), TechnicianId = DemoCatalog.TechnicianId, Code = "BRAKE" },
            new TechnicianQualification { Id = Guid.Parse("55555555-5555-5555-5555-555555555563"), TechnicianId = DemoCatalog.UnqualifiedTechnicianId, Code = "BODY" });
        modelBuilder.Entity<ServiceBayRecord>().HasData(
            new ServiceBayRecord { Id = DemoCatalog.ServiceBayId, DealershipId = DemoCatalog.DealershipId, Name = "Bay 1" },
            new ServiceBayRecord { Id = DemoCatalog.WrongBayId, DealershipId = DemoCatalog.DealershipId, Name = "Alignment" });
        modelBuilder.Entity<BayCapability>().HasData(
            new BayCapability { Id = Guid.Parse("66666666-6666-6666-6666-666666666671"), ServiceBayId = DemoCatalog.ServiceBayId, Code = "LIFT" },
            new BayCapability { Id = Guid.Parse("66666666-6666-6666-6666-666666666672"), ServiceBayId = DemoCatalog.WrongBayId, Code = "ALIGNMENT" });

        var techWindows = WeekdayWindows("55555555-5555-5555-5555-55555555557", DemoCatalog.TechnicianId);
        var otherWindows = WeekdayWindows("55555555-5555-5555-5555-55555555558", DemoCatalog.UnqualifiedTechnicianId);
        var bayWindows = WeekdayWindows("66666666-6666-6666-6666-66666666668", DemoCatalog.ServiceBayId);
        var otherBayWindows = WeekdayWindows("66666666-6666-6666-6666-66666666669", DemoCatalog.WrongBayId);
        modelBuilder.Entity<TechnicianWindow>().HasData(techWindows.Concat(otherWindows).Select(window => new TechnicianWindow
        {
            Id = window.Id,
            TechnicianId = window.OwnerId,
            Day = window.Day,
            StartLocal = window.Start,
            EndLocal = window.End
        }).ToArray());
        modelBuilder.Entity<BayWindow>().HasData(bayWindows.Concat(otherBayWindows).Select(window => new BayWindow
        {
            Id = window.Id,
            ServiceBayId = window.OwnerId,
            Day = window.Day,
            StartLocal = window.Start,
            EndLocal = window.End
        }).ToArray());
    }

    private static IEnumerable<(Guid Id, Guid OwnerId, DayOfWeek Day, TimeOnly Start, TimeOnly End)> WeekdayWindows(string prefix, Guid ownerId)
    {
        var days = new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday };
        for (var index = 0; index < days.Length; index++)
        {
            yield return (Guid.Parse($"{prefix}{index}"), ownerId, days[index], new TimeOnly(8, 0), new TimeOnly(17, 0));
        }
    }
}

internal sealed class ResourceReservationService : IResourceReservationService
{
    private readonly ResourceDbContext _db;
    private readonly IClock _clock;
    private readonly IResourceSelectionStrategy _strategy;
    private readonly IPublishEndpoint _publish;
    private readonly int _holdMinutes;

    public ResourceReservationService(ResourceDbContext db, IClock clock, IResourceSelectionStrategy strategy, IPublishEndpoint publish, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(strategy);
        ArgumentNullException.ThrowIfNull(publish);
        _db = db;
        _clock = clock;
        _strategy = strategy;
        _publish = publish;
        _holdMinutes = int.TryParse(configuration["Reservation:HoldMinutes"], out var minutes) ? minutes : 5;
    }

    public async Task<ReservationResult> ReserveAsync(ReserveResourceCommand command, CancellationToken cancellationToken)
    {
        var existing = await _db.Reservations.FirstOrDefaultAsync(item => item.SagaId == command.SagaId, cancellationToken);
        if (existing is not null)
        {
            return existing.Status is ReservationStatus.Held or ReservationStatus.Confirmed
                ? Success(existing)
                : Failure(409, "Reservation for this saga is no longer active.");
        }

        var strategy = _db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
            var now = _clock.UtcNow;
            var expired = await _db.Reservations.Where(item => item.Status == ReservationStatus.Held && item.ExpiresAtUtc <= now).ToListAsync(cancellationToken);
            foreach (var reservation in expired)
            {
                reservation.Expire(now);
            }

            var technicians = await EligibleTechniciansAsync(command, cancellationToken);
            var bays = await EligibleBaysAsync(command, cancellationToken);
            var active = await _db.Reservations.Where(item =>
                    item.DealershipId == command.DealershipId &&
                    (item.Status == ReservationStatus.Held || item.Status == ReservationStatus.Confirmed) &&
                    item.StartTimeUtc < command.EndTimeUtc &&
                    item.EndTimeUtc > command.StartTimeUtc)
                .Select(item => new { item.TechnicianId, item.ServiceBayId })
                .ToListAsync(cancellationToken);
            var busyTechnicians = active.Select(item => item.TechnicianId).ToHashSet();
            var busyBays = active.Select(item => item.ServiceBayId).ToHashSet();
            var freeTechnicians = technicians.Where(id => !busyTechnicians.Contains(id)).OrderBy(id => id).ToArray();
            var freeBays = bays.Where(id => !busyBays.Contains(id)).OrderBy(id => id).ToArray();
            foreach (var technicianId in freeTechnicians)
            {
                foreach (var bayId in freeBays)
                {
                    var chosen = _strategy.Select([technicianId], [bayId]);
                    if (chosen is null)
                    {
                        continue;
                    }

                    var hold = ResourceReservation.Hold(Guid.NewGuid(), command.SagaId, command.DealershipId, chosen.Value.TechnicianId, chosen.Value.ServiceBayId, command.StartTimeUtc, command.EndTimeUtc, now.AddMinutes(_holdMinutes));
                    _db.Reservations.Add(hold);
                    try
                    {
                        await _db.SaveChangesAsync(cancellationToken);
                        await _publish.Publish(new ResourceReservedIntegrationEvent
                        {
                            ReservationId = hold.Id,
                            TechnicianId = hold.TechnicianId,
                            ServiceBayId = hold.ServiceBayId,
                            CorrelationId = command.SagaId,
                            CausationId = command.SagaId
                        }, cancellationToken);
                        await _db.SaveChangesAsync(cancellationToken);
                        await transaction.CommitAsync(cancellationToken);
                        return Success(hold);
                    }
                    catch (DbUpdateException exception) when (IsExclusionViolation(exception))
                    {
                        _db.Entry(hold).State = EntityState.Detached;
                    }
                }
            }

            BookingMetrics.ReservationFailure.Add(1);
            await _publish.Publish(new ResourceReservationFailedIntegrationEvent
            {
                SagaId = command.SagaId,
                Reason = "No technician and bay are free for the whole interval.",
                CorrelationId = command.SagaId,
                CausationId = command.SagaId
            }, cancellationToken);
            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Failure(409, "No technician and bay are free for the whole interval.");
        });
    }

    public async Task<ReservationResult> ConfirmAsync(Guid reservationId, CancellationToken cancellationToken)
    {
        var reservation = await _db.Reservations.FirstOrDefaultAsync(item => item.Id == reservationId, cancellationToken);
        if (reservation is null)
        {
            return Failure(404, "Reservation was not found.");
        }

        reservation.Confirm(_clock.UtcNow);
        await _db.SaveChangesAsync(cancellationToken);
        return Success(reservation);
    }

    public async Task<ReservationResult> ReleaseAsync(Guid reservationId, CancellationToken cancellationToken)
    {
        var reservation = await _db.Reservations.FirstOrDefaultAsync(item => item.Id == reservationId, cancellationToken);
        if (reservation is null)
        {
            return Failure(404, "Reservation was not found.");
        }

        reservation.Release();
        await _publish.Publish(new ResourceReservationReleasedIntegrationEvent
        {
            ReservationId = reservation.Id,
            CorrelationId = reservation.SagaId,
            CausationId = reservation.Id
        }, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
        return Success(reservation);
    }

    public async Task<ReservationResult?> GetAsync(Guid reservationId, CancellationToken cancellationToken)
    {
        var reservation = await _db.Reservations.AsNoTracking().FirstOrDefaultAsync(item => item.Id == reservationId, cancellationToken);
        return reservation is null ? null : Success(reservation);
    }

    public async Task<IReadOnlyList<AvailableSlot>> GetAvailabilityAsync(Guid dealershipId, DateOnly localDate, int durationMinutes, IReadOnlyCollection<string> qualifications, IReadOnlyCollection<string> capabilities, string timeZoneId, CancellationToken cancellationToken)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        var slots = new List<AvailableSlot>();
        var cursor = new TimeOnly(8, 0);
        var close = new TimeOnly(17, 0);
        while (cursor.AddMinutes(durationMinutes) <= close)
        {
            var startLocal = localDate.ToDateTime(cursor);
            var endLocal = startLocal.AddMinutes(durationMinutes);
            var startUtc = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(startLocal, DateTimeKind.Unspecified), zone);
            var endUtc = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(endLocal, DateTimeKind.Unspecified), zone);
            var command = new ReserveResourceCommand(Guid.Empty, dealershipId, startUtc, endUtc, qualifications, capabilities, timeZoneId);
            var technicians = await EligibleTechniciansAsync(command, cancellationToken);
            var bays = await EligibleBaysAsync(command, cancellationToken);
            var blocked = await _db.Reservations.AsNoTracking()
                .Where(item =>
                    item.DealershipId == dealershipId &&
                    (item.Status == ReservationStatus.Held || item.Status == ReservationStatus.Confirmed) &&
                    item.StartTimeUtc < endUtc &&
                    item.EndTimeUtc > startUtc)
                .Select(item => new { item.TechnicianId, item.ServiceBayId })
                .ToListAsync(cancellationToken);
            var freeTechnician = technicians.Any(id => blocked.All(item => item.TechnicianId != id));
            var freeBay = bays.Any(id => blocked.All(item => item.ServiceBayId != id));
            if (freeTechnician && freeBay)
            {
                slots.Add(new AvailableSlot(startUtc, endUtc));
            }

            cursor = cursor.AddMinutes(30);
        }

        return slots;
    }

    private async Task<List<Guid>> EligibleTechniciansAsync(ReserveResourceCommand command, CancellationToken cancellationToken)
    {
        var technicians = await _db.Technicians.AsNoTracking().Where(item => item.DealershipId == command.DealershipId).ToListAsync(cancellationToken);
        var qualifications = await _db.TechnicianQualifications.AsNoTracking().ToListAsync(cancellationToken);
        var windows = await _db.TechnicianWindows.AsNoTracking().ToListAsync(cancellationToken);
        return technicians.Where(technician =>
        {
            var owned = qualifications.Where(item => item.TechnicianId == technician.Id).Select(item => item.Code);
            var schedule = windows.Where(item => item.TechnicianId == technician.Id).Select(item => new DailyWindow(item.Day, item.StartLocal, item.EndLocal));
            return ScheduleCoverage.IsSuperset(owned, command.RequiredQualifications)
                && ScheduleCoverage.Covers(schedule, command.StartTimeUtc, command.EndTimeUtc, command.TimeZoneId);
        }).Select(item => item.Id).ToList();
    }

    private async Task<List<Guid>> EligibleBaysAsync(ReserveResourceCommand command, CancellationToken cancellationToken)
    {
        var bays = await _db.ServiceBays.AsNoTracking().Where(item => item.DealershipId == command.DealershipId).ToListAsync(cancellationToken);
        var capabilities = await _db.BayCapabilities.AsNoTracking().ToListAsync(cancellationToken);
        var windows = await _db.BayWindows.AsNoTracking().ToListAsync(cancellationToken);
        return bays.Where(bay =>
        {
            var owned = capabilities.Where(item => item.ServiceBayId == bay.Id).Select(item => item.Code);
            var schedule = windows.Where(item => item.ServiceBayId == bay.Id).Select(item => new DailyWindow(item.Day, item.StartLocal, item.EndLocal));
            return ScheduleCoverage.IsSuperset(owned, command.RequiredCapabilities)
                && ScheduleCoverage.Covers(schedule, command.StartTimeUtc, command.EndTimeUtc, command.TimeZoneId);
        }).Select(item => item.Id).ToList();
    }

    private static ReservationResult Success(ResourceReservation reservation)
        => new(true, 200, null, reservation.Id, reservation.TechnicianId, reservation.ServiceBayId, reservation.ExpiresAtUtc);

    private static ReservationResult Failure(int status, string detail) => new(false, status, detail, null, null, null, null);

    private static bool IsExclusionViolation(DbUpdateException exception)
        => exception.InnerException is PostgresException postgres && postgres.SqlState == "23P01";
}

