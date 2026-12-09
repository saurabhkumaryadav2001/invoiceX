using InvoiceX.Api.Contracts;
using InvoiceX.Api.Data;
using InvoiceX.Api.Models;
using InvoiceX.Api.Security;
using InvoiceX.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InvoiceX.Api.Controllers;

[ApiController]
[Route("api/v1/invoices")]
public sealed class InvoicesController(
    InvoiceXDbContext db,
    InvoicePdfService pdfService) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<InvoiceResponse>> Create(
        CreateInvoiceRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.CustomerName) || request.CustomerName.Length > 200)
            return BadRequest(new { error = "CustomerName is required and must be at most 200 characters." });
        if (request.Items is null || request.Items.Count is 0 or > 100)
            return BadRequest(new { error = "An invoice must contain between 1 and 100 items." });
        if (request.Currency is null || request.Currency.Length != 3 || !request.Currency.All(char.IsLetter))
            return BadRequest(new { error = "Currency must be a 3-letter ISO currency code." });

        foreach (var item in request.Items)
        {
            if (string.IsNullOrWhiteSpace(item.Description) || item.Description.Length > 500 ||
                item.Quantity <= 0 || item.UnitPrice < 0 || item.TaxRate is < 0 or > 100)
                return BadRequest(new { error = "Each item needs a description, positive quantity, non-negative price, and tax rate from 0 to 100." });
        }

        var tenant = HttpContext.GetTenant();
        var sequence = await db.Invoices.CountAsync(x => x.TenantId == tenant.Id, cancellationToken) + 1;
        var invoice = new Invoice
        {
            TenantId = tenant.Id,
            InvoiceNumber = $"INV-{DateTime.UtcNow:yyyyMMdd}-{sequence:D5}",
            CustomerName = request.CustomerName.Trim(),
            CustomerEmail = request.CustomerEmail,
            Currency = request.Currency.ToUpperInvariant(),
            IssueDate = request.IssueDate,
            DueDate = request.DueDate,
            Items = request.Items.Select(item =>
            {
                var lineSubtotal = decimal.Round(item.Quantity * item.UnitPrice, 2, MidpointRounding.AwayFromZero);
                var tax = decimal.Round(lineSubtotal * item.TaxRate / 100m, 2, MidpointRounding.AwayFromZero);
                return new InvoiceItem
                {
                    Description = item.Description.Trim(),
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice,
                    TaxRate = item.TaxRate,
                    LineTotal = lineSubtotal + tax
                };
            }).ToList()
        };

        invoice.Subtotal = invoice.Items.Sum(x => decimal.Round(x.Quantity * x.UnitPrice, 2, MidpointRounding.AwayFromZero));
        invoice.TaxTotal = invoice.Items.Sum(x => decimal.Round(
            decimal.Round(x.Quantity * x.UnitPrice, 2, MidpointRounding.AwayFromZero) * x.TaxRate / 100m,
            2, MidpointRounding.AwayFromZero));
        invoice.Total = invoice.Subtotal + invoice.TaxTotal;

        db.Invoices.Add(invoice);
        await db.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = invoice.Id }, Map(invoice));
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<InvoiceResponse>>> List(CancellationToken cancellationToken)
    {
        var tenantId = HttpContext.GetTenant().Id;
        var invoices = await db.Invoices.AsNoTracking()
            .Where(x => x.TenantId == tenantId)
            .OrderByDescending(x => x.CreatedAt)
            .Take(100)
            .Include(x => x.Items)
            .ToListAsync(cancellationToken);
        return Ok(invoices.Select(Map).ToList());
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<InvoiceResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = HttpContext.GetTenant().Id;
        var invoice = await db.Invoices.AsNoTracking()
            .Include(x => x.Items)
            .SingleOrDefaultAsync(x => x.Id == id && x.TenantId == tenantId, cancellationToken);
        return invoice is null ? NotFound() : Ok(Map(invoice));
    }

    [HttpGet("{id:guid}/pdf")]
    public async Task<IActionResult> DownloadPdf(Guid id, CancellationToken cancellationToken)
    {
        var tenant = HttpContext.GetTenant();
        var invoice = await db.Invoices.AsNoTracking()
            .Include(x => x.Items)
            .SingleOrDefaultAsync(x => x.Id == id && x.TenantId == tenant.Id, cancellationToken);
        if (invoice is null) return NotFound();

        var bytes = pdfService.Generate(invoice, tenant.CompanyName);
        return File(bytes, "application/pdf", $"{invoice.InvoiceNumber}.pdf");
    }

    private static InvoiceResponse Map(Invoice invoice) => new(
        invoice.Id,
        invoice.InvoiceNumber,
        invoice.CustomerName,
        invoice.CustomerEmail,
        invoice.Currency,
        invoice.IssueDate,
        invoice.DueDate,
        invoice.Subtotal,
        invoice.TaxTotal,
        invoice.Total,
        invoice.CreatedAt,
        invoice.Items.Select(x => new InvoiceItemResponse(
            x.Description, x.Quantity, x.UnitPrice, x.TaxRate, x.LineTotal)).ToList());
}
