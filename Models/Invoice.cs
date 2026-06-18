namespace CustomerDataMcpServer.Models;

/// <summary>
/// Represents a single line item on an invoice.
/// </summary>
public sealed record InvoiceLineItem
{
    public required string Description { get; init; }

    public required int Quantity { get; init; }

    public required decimal UnitPrice { get; init; }

    public decimal LineTotal => Quantity * UnitPrice;
}

/// <summary>
/// Represents an invoice issued to a customer.
/// </summary>
public sealed record Invoice
{
    public required string Id { get; init; }

    public required string CustomerId { get; init; }

    public required DateOnly IssuedOn { get; init; }

    public required DateOnly DueOn { get; init; }

    public required string Status { get; init; }

    public required string Currency { get; init; }

    public required IReadOnlyList<InvoiceLineItem> LineItems { get; init; }

    public decimal Total => LineItems.Sum(item => item.LineTotal);
}
