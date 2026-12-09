using System.Security.Cryptography;
using System.Text;
using InvoiceX.Api.Contracts;
using InvoiceX.Api.Data;
using InvoiceX.Api.Models;
using InvoiceX.Api.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InvoiceX.Api.Controllers;

[ApiController]
[Route("api/v1/admin/tenants")]
public sealed class AdminTenantsController(
    InvoiceXDbContext db,
    ApiKeyHasher hasher,
    IConfiguration configuration) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<CreateTenantResponse>> Create(
        CreateTenantRequest request, CancellationToken cancellationToken)
    {
        var expected = configuration["Bootstrap:AdminKey"];
        var supplied = Request.Headers["X-Admin-Key"].FirstOrDefault();

        if (string.IsNullOrWhiteSpace(expected) || string.IsNullOrWhiteSpace(supplied) ||
            !CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(supplied)))
            return Unauthorized(new { error = "Invalid admin key." });

        if (string.IsNullOrWhiteSpace(request.CompanyName) || request.CompanyName.Length > 200)
            return BadRequest(new { error = "CompanyName is required and must be at most 200 characters." });

        var apiKey = hasher.Generate();
        var tenant = new Tenant
        {
            CompanyName = request.CompanyName.Trim(),
            ApiKeyHash = hasher.Hash(apiKey)
        };

        db.Tenants.Add(tenant);
        await db.SaveChangesAsync(cancellationToken);

        return Created($"/api/v1/admin/tenants/{tenant.Id}",
            new CreateTenantResponse(tenant.Id, tenant.CompanyName, apiKey));
    }
}
