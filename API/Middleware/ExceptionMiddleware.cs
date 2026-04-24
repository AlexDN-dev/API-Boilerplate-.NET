using System.Text.Json;
using BLL.Exceptions;

namespace API.Middleware;

public class ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled exception: {Message}", ex.Message);
            await HandleExceptionAsync(context, ex);
        }
    }

    private static async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/json";

        var (statusCode, message, errors) = exception switch
        {
            BLL.Exceptions.ValidationException ve => (ve.StatusCode, ve.Message, ve.Errors),
            NotFoundException nfe                 => (nfe.StatusCode, nfe.Message, Enumerable.Empty<string>()),
            UnauthorizedException ue              => (ue.StatusCode, ue.Message, Enumerable.Empty<string>()),
            ConflictException ce                  => (ce.StatusCode, ce.Message, Enumerable.Empty<string>()),
            AppException ae                       => (ae.StatusCode, ae.Message, Enumerable.Empty<string>()),
            _                                     => (500, "Une erreur interne s'est produite.", Enumerable.Empty<string>()),
        };

        context.Response.StatusCode = statusCode;

        var payload = new
        {
            statusCode,
            message,
            errors = errors.Any() ? errors : null,
        };

        var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        await context.Response.WriteAsync(JsonSerializer.Serialize(payload, options));
    }
}
