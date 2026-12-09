namespace InvoiceX.Api.Contracts;

public sealed record CreateTenantRequest(string CompanyName);
public sealed record CreateTenantResponse(Guid TenantId, string CompanyName, string ApiKey);

public sealed record CreateInvoiceRequest(
    string CustomerName,
    string? CustomerEmail,
    string Currency,
    DateOnly IssueDate,
    DateOnly? DueDate,
    List<CreateInvoiceItemRequest> Items);

public sealed record CreateInvoiceItemRequest(
    string Description,
    decimal Quantity,
    decimal UnitPrice,
    decimal TaxRate);

public sealed record InvoiceResponse(
    Guid Id,
    string InvoiceNumber,
    string CustomerName,
    string? CustomerEmail,
    string Currency,
    DateOnly IssueDate,
    DateOnly? DueDate,
    decimal Subtotal,
    decimal TaxTotal,
    decimal Total,
    DateTime CreatedAt,
    IReadOnlyList<InvoiceItemResponse> Items);

public sealed record InvoiceItemResponse(
    string Description,
    decimal Quantity,
    decimal UnitPrice,
    decimal TaxRate,
    decimal LineTotal);
