namespace InvoiceX.Api.Security;

public static class TenantContextExtensions
{
    public static Guid RequireTenantId(this HttpContext context)
    {
        if (context.Items[nameof(TenantContext)] is TenantContext tenant)
            return tenant.TenantId;
        throw new UnauthorizedAccessException("Tenant context was not established.");
    }
}
