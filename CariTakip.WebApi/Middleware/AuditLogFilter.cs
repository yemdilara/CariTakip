using CariTakip.WebApi.Services;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Text.Json;

namespace CariTakip.WebApi.Application.Filters;

public class AuditLogFilter : IAsyncActionFilter
{
    private readonly IAuditService _auditService;

    public AuditLogFilter(IAuditService auditService)
    {
        _auditService = auditService;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var startTime = DateTime.UtcNow;
        var executedContext = await next();
        var endTime = DateTime.UtcNow;

        if (ShouldLog(context))
        {
            var userId = context.HttpContext.User?.Identity?.Name ?? "System";
            var action = $"{context.ActionDescriptor.RouteValues["controller"]}.{context.ActionDescriptor.RouteValues["action"]}";
            var details = GetActionDetails(context, executedContext);

            await _auditService.LogAsync(new AuditLog
            {
                UserId = userId,
                Action = action,
                IpAddress = context.HttpContext.Connection.RemoteIpAddress?.ToString() ?? "",
                Timestamp = startTime,
                ResponseTime = (endTime - startTime).TotalMilliseconds,
                StatusCode = context.HttpContext.Response.StatusCode,
                Details = details
            });
        }
    }

    private static bool ShouldLog(ActionExecutingContext context)
    {
        var method = context.HttpContext.Request.Method.ToUpper();
        return method == "POST" || method == "PUT" || method == "DELETE";
    }

    private static string GetActionDetails(ActionExecutingContext context, ActionExecutedContext executedContext)
    {
        var details = new
        {
            Controller = context.ActionDescriptor.RouteValues["controller"],
            Action = context.ActionDescriptor.RouteValues["action"],
            Arguments = context.ActionArguments.Keys.ToArray(),
            Success = executedContext.Exception == null,
            Error = executedContext.Exception?.Message
        };

        return JsonSerializer.Serialize(details);
    }
}