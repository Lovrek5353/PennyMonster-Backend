using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PennyMonster.Exceptions; 

namespace PennyMonster.Middleware;

public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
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
            await HandleExceptionAsync(context, ex, _logger);
        }
    }

    private static async Task HandleExceptionAsync(HttpContext context, Exception exception, ILogger logger)
    {
        context.Response.ContentType = "application/json";

        var statusCode = (int)HttpStatusCode.InternalServerError;
        var title = "An unexpected server error occurred.";
        var detail = "Please contact support if this issue persists.";

        switch (exception)
        {
            case BusinessRuleException businessEx:
                statusCode = (int)HttpStatusCode.BadRequest;
                title = "Business Rule Violation";
                detail = businessEx.Message;
                logger.LogWarning("Business rule violation: {ViolationDetail}", businessEx.Message);
                break;

            case OperationCanceledException:
                statusCode = 499;
                title = "Request Cancelled";
                detail = "The request was cancelled by the client.";
                logger.LogInformation("Request was cancelled by the client at {Path}.", context.Request.Path);
                break;

            case UnauthorizedAccessException unauthEx:
                statusCode = (int)HttpStatusCode.Forbidden;
                title = "Access Denied";
                detail = "You do not have permission to access or modify this resource.";
                logger.LogWarning("Unauthorized access attempt: {Message}", unauthEx.Message);
                break;

            case DbUpdateConcurrencyException dbConcurrencyEx:
                statusCode = (int)HttpStatusCode.Conflict;
                title = "Data Conflict";
                detail = "The resource was modified by another process. Please refresh and try again.";
                logger.LogError(dbConcurrencyEx, "Concurrency exception occurred at {Path}.", context.Request.Path);
                break;

            case DbUpdateException dbUpdateEx:
                statusCode = (int)HttpStatusCode.BadRequest;
                title = "Database Update Error";
                detail = "Could not save changes. Please ensure your data is valid and try again.";
                logger.LogError(dbUpdateEx, "Database update failed at {Path}.", context.Request.Path);
                break;

            default:
                logger.LogError(exception, "A critical unhandled exception occurred while accessing {Path}", context.Request.Path);
                break;
        }

        context.Response.StatusCode = statusCode;

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = context.Request.Path
        };

        var jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        var result = JsonSerializer.Serialize(problemDetails, jsonOptions);
        await context.Response.WriteAsync(result);
    }
}