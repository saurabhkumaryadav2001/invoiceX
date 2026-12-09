using InvoiceX.Api.Data;
using InvoiceX.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace InvoiceX.Api.Security;

public sealed class TenantResolver(InvoiceXDbContext db, ApiKeyHasher hasher)
{
    public async Task<Tenant?> FindAsync(string apiKey, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(apiKey) || apiKey.Length > 200)
            return null;

        var hash = hasher.Hash(apiKey);
        return await db.Tenants.AsNoTracking()
            .SingleOrDefaultAsync(x => x.ApiKeyHash == hash && x.IsActive, cancellationToken);
    }
}
