using Microsoft.AspNetCore.Mvc.Filters;

namespace CariTakip.WebApi.Application.Filters;

public class SecurityHeadersFilter : IActionFilter
{
    public void OnActionExecuting(ActionExecutingContext context) { }

    public void OnActionExecuted(ActionExecutedContext context)
    {
        var response = context.HttpContext.Response;

        if (!response.Headers.ContainsKey("Cache-Control"))
        {
            response.Headers.Add("Cache-Control", "no-cache, no-store, must-revalidate");
        }

        if (!response.Headers.ContainsKey("Pragma"))
        {
            response.Headers.Add("Pragma", "no-cache");
        }

        if (!response.Headers.ContainsKey("Expires"))
        {
            response.Headers.Add("Expires", "0");
        }
    }
}
