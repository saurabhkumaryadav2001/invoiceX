using InvoiceX.Api.Models;
using InvoiceX.Api.Security;
using InvoiceX.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceX.Api.Controllers;

[ApiController]
[Route("api/v1/invoices")]
public sealed class InvoicesController(InvoiceService invoices, InvoicePdfService pdf) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(CreateInvoiceRequest request, CancellationToken ct)
    {
        var invoice = await invoices.CreateAsync(HttpContext.RequireTenantId(), request, ct);
        return CreatedAtAction(nameof(Get), new { id = invoice.Id }, ToResponse(invoice));
    }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        if (page < 1 || pageSize is < 1 or > 100)
            return BadRequest(new { error = "invalid_pagination", message = "Page must be >= 1 and pageSize must be 1-100." });
        var rows = await invoices.ListAsync(HttpContext.RequireTenantId(), page, pageSize, ct);
        return Ok(rows.Select(ToResponse));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        var invoice = await invoices.GetAsync(HttpContext.RequireTenantId(), id, ct);
        return invoice is null ? NotFound() : Ok(ToResponse(invoice));
    }

    [HttpGet("{id:guid}/pdf")]
    public async Task<IActionResult> DownloadPdf(Guid id, CancellationToken ct)
    {
        var invoice = await invoices.GetAsync(HttpContext.RequireTenantId(), id, ct);
        if (invoice is null) return NotFound();
        var bytes = pdf.Generate(invoice);
        return File(bytes, "application/pdf", $"{invoice.InvoiceNumber}.pdf");
    }

    private static object ToResponse(Invoice x) => new
    {
        x.Id, x.InvoiceNumber, x.Currency, x.CustomerName, x.CustomerEmail,
        x.Subtotal, x.TaxTotal, x.Total, x.IssueDate, x.DueDate, x.CreatedAt,
        lines = x.Lines.Select(l => new
        {
            l.Description, l.Quantity, l.UnitPrice, l.TaxRate,
            l.LineSubtotal, l.TaxAmount, l.LineTotal
        })
    };
}
