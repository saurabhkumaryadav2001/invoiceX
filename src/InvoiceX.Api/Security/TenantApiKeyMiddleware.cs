using InvoiceX.Api.Data;
using InvoiceX.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace InvoiceX.Api.Security;

public sealed class TenantApiKeyMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, TenantResolver resolver, InvoiceXDbContext db)
    {
        if (context.Request.Path.StartsWithSegments("/api/v1/admin") ||
            context.Request.Path.StartsWithSegments("/health") ||
            context.Request.Path.StartsWithSegments("/swagger"))
        {
            await next(context);
            return;
        }

        var apiKey = context.Request.Headers["X-API-Key"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new { error = "Missing X-API-Key header." });
            return;
        }

        var tenant = await resolver.FindAsync(apiKey, context.RequestAborted);
        if (tenant is null)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new { error = "Invalid API key." });
            return;
        }

        context.Items["Tenant"] = tenant;
        await next(context);
    }
}

public static class HttpContextTenantExtensions
{
    public static Tenant GetTenant(this HttpContext context)
        => context.Items["Tenant"] as Tenant
           ?? throw new InvalidOperationException("Authenticated tenant was not found.");
}
