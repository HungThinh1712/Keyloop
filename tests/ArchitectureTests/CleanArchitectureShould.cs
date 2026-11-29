using AppointmentService.Domain;
using CustomerService.Domain;
using DealershipService.Domain;
using FluentAssertions;
using NetArchTest.Rules;
using ResourceService.Domain;
using VehicleService.Domain;

namespace ArchitectureTests;

public class CleanArchitectureShould
{
    [Theory]
    [MemberData(nameof(Domains))]
    public void Keep_domain_free_of_infrastructure(Type domainType, string forbidden)
    {
        var result = Types.InAssembly(domainType.Assembly)
            .Should()
            .NotHaveDependencyOn(forbidden)
            .GetResult();
        result.IsSuccessful.Should().BeTrue(string.Join(", ", result.FailingTypeNames ?? []));
    }

    public static IEnumerable<object[]> Domains()
    {
        yield return [typeof(Appointment), "AppointmentService.Infrastructure"];
        yield return [typeof(Appointment), "AppointmentService.API"];
        yield return [typeof(ResourceReservation), "ResourceService.Infrastructure"];
        yield return [typeof(Customer), "CustomerService.Infrastructure"];
        yield return [typeof(Vehicle), "VehicleService.Infrastructure"];
        yield return [typeof(Dealership), "DealershipService.Infrastructure"];
    }
}
