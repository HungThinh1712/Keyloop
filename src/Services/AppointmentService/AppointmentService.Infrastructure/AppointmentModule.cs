using System.Net.Http.Json;
using System.Text.Json;
using AppointmentService.Application;
using AppointmentService.Domain;
using BuildingBlocks.Domain;
using BuildingBlocks.Infrastructure;
using FluentValidation;
using IntegrationEvents;
using MassTransit;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Logging;

namespace AppointmentService.Infrastructure;

public sealed class AppointmentServiceTokenHandler : ServiceTokenHandler
{
    public AppointmentServiceTokenHandler(DevTokenIssuer issuer) : base(issuer, "appointment-service")
    {
    }
}

public sealed class AppointmentDbContext : DbContext
{
    public AppointmentDbContext(DbContextOptions<AppointmentDbContext> options) : base(options)
    {
    }

    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<BookingSagaState> Sagas => Set<BookingSagaState>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Appointment>(entity =>
        {
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Status).HasConversion<string>().HasMaxLength(20);
            entity.Property(item => item.Version).IsConcurrencyToken();
            entity.Ignore(item => item.DomainEvents);
        });
        modelBuilder.Entity<BookingSagaState>(entity =>
        {
            entity.HasKey(item => item.Id);
            entity.HasIndex(item => item.IdempotencyKey).IsUnique();
            entity.Property(item => item.Step).HasConversion<string>().HasMaxLength(20);
            entity.Property(item => item.IdempotencyKey).HasMaxLength(100);
            entity.Property(item => item.RequestHash).HasMaxLength(64);
            entity.Property(item => item.ResponseBody).HasMaxLength(4000);
        });
        modelBuilder.AddInboxStateEntity();
        modelBuilder.AddOutboxMessageEntity();
        modelBuilder.AddOutboxStateEntity();
    }
}

