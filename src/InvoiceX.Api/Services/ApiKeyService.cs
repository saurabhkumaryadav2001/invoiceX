using System.Security.Cryptography;
using System.Text;
using InvoiceX.Api.Data;
using InvoiceX.Api.Models;
using InvoiceX.Api.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace InvoiceX.Api.Services;

public sealed class ApiKeyService(
    InvoiceXDbContext db,
    IOptions<SecurityOptions> security,
    IOptions<BootstrapOptions> bootstrap)
{
    public async Task<(Tenant Tenant, string ApiKey)> CreateTenantAsync(
        CreateTenantRequest request, string suppliedAdminKey, CancellationToken ct)
    {
        var expected = bootstrap.Value.AdminKey;
        if (string.IsNullOrWhiteSpace(expected) ||
            !CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(suppliedAdminKey)))
            throw new UnauthorizedAccessException("Invalid bootstrap admin credential.");

        if (await db.Tenants.AnyAsync(x => x.Email == request.Email, ct))
            throw new InvalidOperationException("A tenant with this email already exists.");

        var tenant = new Tenant { Name = request.Name.Trim(), Email = request.Email.Trim().ToLowerInvariant() };
        var rawKey = "ix_live_" + Convert.ToBase64String(RandomNumberGenerator.GetBytes(36))
            .Replace("+", "-").Replace("/", "_").TrimEnd('=');
        tenant.ApiKeys.Add(new ApiKey
        {
            Name = "Initial production key",
            KeyPrefix = rawKey[..15],
            KeyHash = Hash(rawKey)
        });
        db.Tenants.Add(tenant);
        await db.SaveChangesAsync(ct);
        return (tenant, rawKey);
    }

    public async Task<(ApiKey Key, string RawKey)> CreateKeyAsync(Guid tenantId, string name, CancellationToken ct)
    {
        var rawKey = "ix_live_" + Convert.ToBase64String(RandomNumberGenerator.GetBytes(36))
            .Replace("+", "-").Replace("/", "_").TrimEnd('=');
        var key = new ApiKey
        {
            TenantId = tenantId,
            Name = name.Trim(),
            KeyPrefix = rawKey[..15],
            KeyHash = Hash(rawKey)
        };
        db.ApiKeys.Add(key);
        await db.SaveChangesAsync(ct);
        return (key, rawKey);
    }

    private string Hash(string rawKey)
    {
        var pepper = security.Value.ApiKeyPepper;
        if (pepper.Length < 32) throw new InvalidOperationException("Security:ApiKeyPepper must be at least 32 characters.");
        return Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(pepper), Encoding.UTF8.GetBytes(rawKey)));
    }
}
