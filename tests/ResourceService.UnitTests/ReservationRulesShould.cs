using BuildingBlocks.Domain;
using FluentAssertions;
using ResourceService.Domain;

namespace ResourceService.UnitTests;

public class ReservationRulesShould
{
    [Fact]
    public void Choose_the_lowest_ids()
    {
        var lowTech = Guid.Parse("00000000-0000-0000-0000-000000000001");
        var highTech = Guid.Parse("00000000-0000-0000-0000-000000000002");
        var lowBay = Guid.Parse("00000000-0000-0000-0000-000000000003");
        var highBay = Guid.Parse("00000000-0000-0000-0000-000000000004");
        var selected = new LowestIdSelectionStrategy().Select([highTech, lowTech], [highBay, lowBay]);
        selected.Should().Be((lowTech, lowBay));
    }

    [Fact]
    public void Treat_half_open_touching_intervals_as_not_overlapping()
    {
        var start = new DateTime(2026, 11, 30, 8, 0, 0, DateTimeKind.Utc);
        IntervalOverlap.Overlaps(start, start.AddHours(1), start.AddHours(1), start.AddHours(2)).Should().BeFalse();
        IntervalOverlap.Overlaps(start, start.AddHours(1), start.AddMinutes(30), start.AddHours(2)).Should().BeTrue();
    }

    [Fact]
    public void Require_a_superset_of_qualifications_and_allow_an_empty_requirement()
    {
        ScheduleCoverage.IsSuperset(["OIL", "BRAKE"], ["OIL"]).Should().BeTrue();
        ScheduleCoverage.IsSuperset(["BODY"], ["OIL"]).Should().BeFalse();
        ScheduleCoverage.IsSuperset(["BODY"], []).Should().BeTrue();
    }

    [Fact]
    public void Expire_only_a_hold_that_has_passed_its_deadline()
    {
        var now = DateTime.UtcNow;
        var reservation = ResourceReservation.Hold(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), now, now.AddHours(1), now.AddMinutes(-1));
        reservation.Expire(now);
        reservation.Status.Should().Be(ReservationStatus.Expired);
        var act = () => reservation.Confirm(now);
        act.Should().Throw<DomainException>();
    }
}
