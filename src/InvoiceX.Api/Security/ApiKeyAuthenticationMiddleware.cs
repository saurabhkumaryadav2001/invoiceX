using System.Security.Cryptography;
using System.Text;
using InvoiceX.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace InvoiceX.Api.Security;

public sealed class ApiKeyAuthenticationMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, InvoiceXDbContext db,
        IOptions<SecurityOptions> options)
    {
        var path = context.Request.Path;
        if (path.StartsWithSegments("/health") || path.StartsWithSegments("/swagger"))
        {
            await next(context);
            return;
        }

        var rawKey = context.Request.Headers["X-API-Key"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(rawKey))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new { error = "missing_api_key", message = "Supply X-API-Key." });
            return;
        }

        var pepper = options.Value.ApiKeyPepper;
        if (string.IsNullOrWhiteSpace(pepper) || pepper.Length < 32)
        {
            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            await context.Response.WriteAsJsonAsync(new { error = "security_not_configured" });
            return;
        }

        var hash = Convert.ToHexString(HMACSHA256.HashData(
            Encoding.UTF8.GetBytes(pepper), Encoding.UTF8.GetBytes(rawKey)));
        var apiKey = await db.ApiKeys.AsNoTracking()
            .Where(x => x.KeyHash == hash && x.RevokedAt == null)
            .Select(x => new { x.TenantId })
            .SingleOrDefaultAsync(context.RequestAborted);

        if (apiKey is null)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new { error = "invalid_api_key" });
            return;
        }

        var tenantActive = await db.Tenants.AnyAsync(x => x.Id == apiKey.TenantId && x.IsActive,
            context.RequestAborted);
        if (!tenantActive)
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new { error = "tenant_disabled" });
            return;
        }

        context.Items[nameof(TenantContext)] = new TenantContext { TenantId = apiKey.TenantId };
        await next(context);
    }
}
