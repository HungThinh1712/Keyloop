using AppointmentService.Domain;
using BuildingBlocks.Domain;
using FluentAssertions;

namespace AppointmentService.UnitTests;

public class AppointmentShould
{
    private static readonly DateTime Now = new(2026, 11, 30, 1, 0, 0, DateTimeKind.Utc);

    private static Appointment Pending()
        => Appointment.Request(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Now, Now.AddHours(1), "alex.morgan@example.com", Now);

    [Fact]
    public void Reject_an_end_time_that_is_not_after_the_start()
    {
        var act = () => Appointment.Request(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Now, Now, "alex.morgan@example.com", Now);
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Confirm_only_with_a_technician_bay_and_reservation()
    {
        var appointment = Pending();
        appointment.Confirm(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Now);
        appointment.Status.Should().Be(AppointmentStatus.Confirmed);
        appointment.DomainEvents.Should().ContainSingle();
    }

    [Fact]
    public void Reject_completion_after_cancellation()
    {
        var appointment = Pending();
        appointment.Confirm(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Now);
        appointment.DequeueEvents();
        appointment.Cancel(Now);
        var act = () => appointment.Complete(Now);
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Reject_cancellation_after_completion()
    {
        var appointment = Pending();
        appointment.Confirm(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Now);
        appointment.Complete(Now);
        var act = () => appointment.Cancel(Now);
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Treat_a_touching_interval_as_free()
    {
        var start = Now;
        var end = Now.AddHours(1);
        ScheduleCoverage.Covers(
            [new DailyWindow(DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(17, 0))],
            start,
            end,
            "Asia/Ho_Chi_Minh").Should().BeTrue();
    }
}
