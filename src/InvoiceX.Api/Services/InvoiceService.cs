using InvoiceX.Api.Data;
using InvoiceX.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace InvoiceX.Api.Services;

public sealed class InvoiceService(InvoiceXDbContext db)
{
    public async Task<Invoice> CreateAsync(Guid tenantId, CreateInvoiceRequest request, CancellationToken ct)
    {
        if (request.DueDate is not null && request.DueDate < request.IssueDate)
            throw new ArgumentException("DueDate cannot be earlier than IssueDate.");

        var lines = request.Lines.Select(item =>
        {
            var subtotal = decimal.Round(item.Quantity * item.UnitPrice, 2, MidpointRounding.AwayFromZero);
            var tax = decimal.Round(subtotal * item.TaxRate / 100m, 2, MidpointRounding.AwayFromZero);
            return new InvoiceLine
            {
                Description = item.Description.Trim(),
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice,
                TaxRate = item.TaxRate,
                LineSubtotal = subtotal,
                TaxAmount = tax,
                LineTotal = subtotal + tax
            };
        }).ToList();

        var subtotalTotal = lines.Sum(x => x.LineSubtotal);
        var taxTotal = lines.Sum(x => x.TaxAmount);
        var invoice = new Invoice
        {
            TenantId = tenantId,
            InvoiceNumber = await NextNumberAsync(tenantId, ct),
            Currency = request.Currency,
            CustomerName = request.CustomerName.Trim(),
            CustomerEmail = request.CustomerEmail?.Trim(),
            CustomerAddress = request.CustomerAddress?.Trim(),
            Notes = request.Notes?.Trim(),
            IssueDate = request.IssueDate,
            DueDate = request.DueDate,
            Subtotal = subtotalTotal,
            TaxTotal = taxTotal,
            Total = subtotalTotal + taxTotal,
            Lines = lines
        };

        db.Invoices.Add(invoice);
        await db.SaveChangesAsync(ct);
        return invoice;
    }

    public Task<Invoice?> GetAsync(Guid tenantId, Guid id, CancellationToken ct) =>
        db.Invoices.Include(x => x.Lines)
            .SingleOrDefaultAsync(x => x.TenantId == tenantId && x.Id == id, ct);

    public async Task<List<Invoice>> ListAsync(Guid tenantId, int page, int pageSize, CancellationToken ct) =>
        await db.Invoices.AsNoTracking().Include(x => x.Lines)
            .Where(x => x.TenantId == tenantId)
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);

    private async Task<string> NextNumberAsync(Guid tenantId, CancellationToken ct)
    {
        // Unique tenant-scoped constraint protects correctness; retry conflicts should be handled by caller.
        var count = await db.Invoices.CountAsync(x => x.TenantId == tenantId, ct);
        return $"INV-{DateTime.UtcNow:yyyy}-{count + 1:000000}";
    }
}
