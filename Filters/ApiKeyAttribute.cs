using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace SafetyPlatform.Filters;

/// <summary>Protects write endpoints of the Web API with an X-Api-Key header (value in appsettings.json).</summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
public class ApiKeyAttribute : Attribute, IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var config = context.HttpContext.RequestServices.GetRequiredService<IConfiguration>();
        var expected = config["ApiKey"];

        if (!context.HttpContext.Request.Headers.TryGetValue("X-Api-Key", out var provided) || provided != expected)
        {
            context.Result = new UnauthorizedObjectResult(new { error = "Missing or invalid X-Api-Key header." });
            return;
        }
        await next();
    }
}
