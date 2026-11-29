namespace CustomerService.Application;

public sealed record CustomerSummary(Guid Id, string FullName, string Email, string Phone);

public interface ICustomerReader
{
    Task<CustomerSummary?> GetAsync(Guid id, CancellationToken cancellationToken);
}

public interface ICustomerWriter
{
    Task<CustomerSummary> CreateAsync(Guid id, string fullName, string email, string phone, CancellationToken cancellationToken);
}
