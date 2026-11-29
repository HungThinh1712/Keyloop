using BuildingBlocks.Domain;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace BuildingBlocks.Infrastructure;

public sealed class ExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;

    public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
    {
        ArgumentNullException.ThrowIfNull(next);
        ArgumentNullException.ThrowIfNull(logger);
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (ValidationException exception)
        {
            await WriteAsync(context, StatusCodes.Status400BadRequest, "Validation failed", string.Join("; ", exception.Errors.Select(error => error.ErrorMessage)));
        }
        catch (DomainException exception)
        {
            await WriteAsync(context, exception.StatusCode, "Domain rule rejected the request", exception.Message);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Unhandled exception for {Path}", context.Request.Path);
            await WriteAsync(context, StatusCodes.Status500InternalServerError, "Unexpected error", "The request could not be completed.");
        }
    }

    private static Task WriteAsync(HttpContext context, int status, string title, string detail)
    {
        if (context.Response.HasStarted)
        {
            return Task.CompletedTask;
        }

        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
            Instance = context.Request.Path
        };
        context.Response.StatusCode = status;
        return context.Response.WriteAsJsonAsync(problem);
    }
}
