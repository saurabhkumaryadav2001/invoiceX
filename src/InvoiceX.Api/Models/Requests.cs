using System.ComponentModel.DataAnnotations;

namespace InvoiceX.Api.Models;

public sealed class CreateTenantRequest
{
    [Required, StringLength(120, MinimumLength = 2)]
    public string Name { get; init; } = "";
    [Required, EmailAddress, StringLength(254)]
    public string Email { get; init; } = "";
}

public sealed class CreateApiKeyRequest
{
    [Required, StringLength(80, MinimumLength = 2)]
    public string Name { get; init; } = "";
}

public sealed class CreateInvoiceRequest
{
    [Required, StringLength(120, MinimumLength = 2)]
    public string CustomerName { get; init; } = "";
    [EmailAddress, StringLength(254)]
    public string? CustomerEmail { get; init; }
    [StringLength(500)]
    public string? CustomerAddress { get; init; }
    [Required, RegularExpression("^[A-Z]{3}$")]
    public string Currency { get; init; } = "INR";
    public DateOnly IssueDate { get; init; } = DateOnly.FromDateTime(DateTime.UtcNow);
    public DateOnly? DueDate { get; init; }
    [StringLength(1000)]
    public string? Notes { get; init; }
    [Required, MinLength(1), MaxLength(100)]
    public List<CreateInvoiceLineRequest> Lines { get; init; } = [];
}

public sealed class CreateInvoiceLineRequest
{
    [Required, StringLength(250, MinimumLength = 1)]
    public string Description { get; init; } = "";
    [Range(typeof(decimal), "0.001", "100000000")]
    public decimal Quantity { get; init; }
    [Range(typeof(decimal), "0", "100000000")]
    public decimal UnitPrice { get; init; }
    [Range(typeof(decimal), "0", "100")]
    public decimal TaxRate { get; init; }
}
