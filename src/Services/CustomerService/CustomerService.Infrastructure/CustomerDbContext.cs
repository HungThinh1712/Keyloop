using CustomerService.Application;
using CustomerService.Domain;
using IntegrationEvents;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CustomerService.Infrastructure;

public sealed class CustomerDbContext : DbContext
{
    public CustomerDbContext(DbContextOptions<CustomerDbContext> options) : base(options)
    {
    }

    public DbSet<Customer> Customers => Set<Customer>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var customer = modelBuilder.Entity<Customer>();
        customer.HasKey(item => item.Id);
        customer.Property(item => item.FullName).HasMaxLength(200).IsRequired();
        customer.Property(item => item.Email).HasMaxLength(320).IsRequired();
        customer.Property(item => item.Phone).HasMaxLength(40).IsRequired();
        customer.Ignore(item => item.DomainEvents);
        customer.HasData(Customer.Create(DemoCatalog.CustomerId, "Alex Morgan", DemoCatalog.CustomerEmail, "+84901234567"));
    }
}

internal sealed class CustomerStore : ICustomerReader, ICustomerWriter
{
    private readonly CustomerDbContext _db;

    public CustomerStore(CustomerDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);
        _db = db;
    }

    public Task<CustomerSummary?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        return _db.Customers.AsNoTracking()
            .Where(item => item.Id == id)
            .Select(item => new CustomerSummary(item.Id, item.FullName, item.Email, item.Phone))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<CustomerSummary> CreateAsync(Guid id, string fullName, string email, string phone, CancellationToken cancellationToken)
    {
        var customer = Customer.Create(id == Guid.Empty ? Guid.NewGuid() : id, fullName, email, phone);
        _db.Customers.Add(customer);
        await _db.SaveChangesAsync(cancellationToken);
        return new CustomerSummary(customer.Id, customer.FullName, customer.Email, customer.Phone);
    }
}

