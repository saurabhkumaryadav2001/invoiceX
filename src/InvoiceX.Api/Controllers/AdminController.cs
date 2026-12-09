using InvoiceX.Api.Models;
using InvoiceX.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceX.Api.Controllers;

[ApiController]
[Route("api/v1/admin/tenants")]
public sealed class AdminController(ApiKeyService keys) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> CreateTenant(CreateTenantRequest request, CancellationToken ct)
    {
        var adminKey = Request.Headers["X-Admin-Key"].FirstOrDefault() ?? "";
        var (tenant, apiKey) = await keys.CreateTenantAsync(request, adminKey, ct);
        return Created($"/api/v1/admin/tenants/{tenant.Id}", new
        {
            tenant.Id, tenant.Name, tenant.Email,
            apiKey,
            warning = "Copy this API key now. It is shown only once."
        });
    }
}
