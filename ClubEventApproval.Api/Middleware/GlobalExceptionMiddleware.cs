using System.Text.Json;
using ClubEventApproval.Api.DTOs;
using ClubEventApproval.Api.Exceptions;

namespace ClubEventApproval.Api.Middleware;

public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;
    private readonly IHostEnvironment _environment;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public GlobalExceptionMiddleware(
        RequestDelegate next,
        ILogger<GlobalExceptionMiddleware> logger,
        IHostEnvironment environment)
    {
        _next = next;
        _logger = logger;
        _environment = environment;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (AppException ex)
        {
            _logger.LogWarning(
                "Uygulama hatası ({StatusCode}): {Message} | TraceId: {TraceId}",
                ex.StatusCode,
                ex.Message,
                context.TraceIdentifier);

            IDictionary<string, string[]>? errors = ex is ValidationAppException validationEx
                ? validationEx.Errors
                : null;

            await WriteErrorResponseAsync(context, ex.StatusCode, ex.Message, errors);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Beklenmeyen sunucu hatası | Path: {Path} | TraceId: {TraceId}",
                context.Request.Path,
                context.TraceIdentifier);

            var message = _environment.IsDevelopment()
                ? $"Sunucu hatası: {ex.Message}"
                : "Beklenmeyen bir sunucu hatası oluştu. Lütfen daha sonra tekrar deneyiniz.";

            await WriteErrorResponseAsync(context, StatusCodes.Status500InternalServerError, message, null);
        }
    }

    private static async Task WriteErrorResponseAsync(
        HttpContext context,
        int statusCode,
        string message,
        IDictionary<string, string[]>? errors)
    {
        if (context.Response.HasStarted)
        {
            return;
        }

        context.Response.Clear();
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json; charset=utf-8";

        var payload = new ApiErrorResponse
        {
            StatusCode = statusCode,
            Message = message,
            Errors = errors,
            TraceId = context.TraceIdentifier,
            Timestamp = DateTime.UtcNow
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(payload, JsonOptions));
    }
}
