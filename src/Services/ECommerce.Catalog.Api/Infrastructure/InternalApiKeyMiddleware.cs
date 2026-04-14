namespace ECommerce.Catalog.Api.Infrastructure;

public static class InternalApiKeyMiddleware
{
    public const string HeaderName = "X-Internal-Key";

    public static void RequireInternalKey(HttpContext context, string configuredKey)
    {
        if (string.IsNullOrEmpty(configuredKey))
            return;
        if (!context.Request.Headers.TryGetValue(HeaderName, out var key) || key != configuredKey)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        }
    }
}
