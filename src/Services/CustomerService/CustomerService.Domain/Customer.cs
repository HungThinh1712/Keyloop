using BuildingBlocks.Domain;

namespace CustomerService.Domain;

public sealed class Customer : AggregateRoot
{
    public string FullName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string Phone { get; private set; } = string.Empty;

    private Customer()
    {
    }

    private Customer(Guid id) : base(id)
    {
    }

    public static Customer Create(Guid id, string fullName, string email, string phone)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullName);
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(phone);
        if (!email.Contains('@', StringComparison.Ordinal))
        {
            throw new DomainException("A customer email must contain @.", 400);
        }

        return new Customer(id)
        {
            FullName = fullName.Trim(),
            Email = email.Trim(),
            Phone = phone.Trim()
        };
    }
}
