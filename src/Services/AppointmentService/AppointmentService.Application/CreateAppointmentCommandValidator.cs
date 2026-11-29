using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AppointmentService.Domain;
using BuildingBlocks.Domain;
using BuildingBlocks.Observability;
using FluentValidation;
using IntegrationEvents;
using MediatR;
using Microsoft.Extensions.Logging;

namespace AppointmentService.Application;

public sealed class CreateAppointmentCommandValidator : AbstractValidator<CreateAppointmentCommand>
{
    public CreateAppointmentCommandValidator()
    {
        RuleFor(command => command.CustomerId).NotEmpty();
        RuleFor(command => command.VehicleId).NotEmpty();
        RuleFor(command => command.DealershipId).NotEmpty();
        RuleFor(command => command.ServiceTypeId).NotEmpty();
        RuleFor(command => command.IdempotencyKey).NotEmpty().MaximumLength(100);
        RuleFor(command => command.StartTimeUtc).Must(start => start.Kind != DateTimeKind.Unspecified).WithMessage("Start time must be UTC.");
    }
}

public sealed class ValidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly IEnumerable<IValidator<TRequest>> _validators;

    public ValidationBehavior(IEnumerable<IValidator<TRequest>> validators)
    {
        _validators = validators;
    }

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var failures = _validators.Select(validator => validator.Validate(request)).SelectMany(result => result.Errors).Where(error => error is not null).ToList();
        if (failures.Count > 0)
        {
            throw new ValidationException(failures);
        }

        return await next();
    }
}

