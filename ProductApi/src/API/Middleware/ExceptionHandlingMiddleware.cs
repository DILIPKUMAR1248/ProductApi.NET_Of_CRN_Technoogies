using System.Net;
using System.Text.Json;
using ProductApi.Domain.Exceptions;

namespace ProductApi.API.Middleware;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception while processing {Method} {Path}", context.Request.Method, context.Request.Path);
            await HandleExceptionAsync(context, ex);
        }
    }

    private static Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var (statusCode, title, errors) = exception switch
        {
            NotFoundException => (HttpStatusCode.NotFound, "Resource not found.", (IDictionary<string, string[]>?)null),
            BadRequestException => (HttpStatusCode.BadRequest, exception.Message, null),
            ValidationAppException validationEx => (HttpStatusCode.BadRequest, "Validation failed.", validationEx.Errors),
            UnauthorizedAccessException => (HttpStatusCode.Unauthorized, "Unauthorized.", null),
            _ => (HttpStatusCode.InternalServerError, "An unexpected error occurred.", null)
        };

        var problemDetails = new
        {
            status = (int)statusCode,
            title,
            detail = statusCode == HttpStatusCode.InternalServerError ? null : exception.Message,
            errors,
            traceId = context.TraceIdentifier
        };

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)statusCode;

        return context.Response.WriteAsync(JsonSerializer.Serialize(problemDetails, new JsonSerializerOptions
        {
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        }));
    }
}
