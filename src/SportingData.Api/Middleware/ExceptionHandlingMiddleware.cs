using System.Net;
using System.Text.Json;
using SportingData.Application.Common;

namespace SportingData.Api.Middleware;

public sealed class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception exception)
        {
            if (exception is NotFoundException or ConflictException or ForbiddenException or UnauthorizedException or BadRequestException or ExternalProviderException)
            {
                logger.LogWarning(
                    "Request {Path} failed with {ExceptionType}: {Message}",
                    context.Request.Path,
                    exception.GetType().Name,
                    exception.Message);
            }
            else
            {
                logger.LogError(exception, "Unhandled exception processing request {Path}", context.Request.Path);
            }

            await HandleExceptionAsync(context, exception);
        }
    }

    private static async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var statusCode = exception switch
        {
            NotFoundException => HttpStatusCode.NotFound,
            ConflictException => HttpStatusCode.Conflict,
            BadRequestException => HttpStatusCode.BadRequest,
            UnauthorizedException => HttpStatusCode.Unauthorized,
            ForbiddenException => HttpStatusCode.Forbidden,
            ExternalProviderException => HttpStatusCode.BadGateway,
            _ => HttpStatusCode.InternalServerError
        };

        var isUnexpectedError = statusCode == HttpStatusCode.InternalServerError;
        var payload = new
        {
            title = isUnexpectedError ? "InternalServerError" : exception.GetType().Name,
            status = (int)statusCode,
            detail = isUnexpectedError
                ? "An unexpected error occurred while processing the request."
                : exception.Message,
            traceId = context.TraceIdentifier
        };

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)statusCode;
        await context.Response.WriteAsync(JsonSerializer.Serialize(payload));
    }
}
