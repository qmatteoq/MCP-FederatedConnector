using System.ComponentModel;
using System.Text.Json;
using CustomerDataMcpServer.Data;
using CustomerDataMcpServer.Models;
using ModelContextProtocol.Server;

namespace CustomerDataMcpServer.Tools;

/// <summary>
/// Read-only MCP tools for browsing fake invoice data.
/// </summary>
[McpServerToolType]
public sealed class InvoiceTools(DataRepository repository)
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    [McpServerTool(Name = "search_invoices", ReadOnly = true)]
    [Description("Search invoices by a free-text term. Matches against id, customer id, status, and currency. Returns a JSON array of matching invoices.")]
    public string SearchInvoices(
        [Description("Free-text term to search for. Leave empty to return all invoices.")] string? query = null,
        [Description("Maximum number of results to return (default 20).")] int limit = 20)
    {
        IEnumerable<Invoice> results = repository.Invoices;

        if (!string.IsNullOrWhiteSpace(query))
        {
            var term = query.Trim();
            results = results.Where(i =>
                Contains(i.Id, term) ||
                Contains(i.CustomerId, term) ||
                Contains(i.Status, term) ||
                Contains(i.Currency, term));
        }

        results = results.Take(Math.Clamp(limit, 1, 100));
        return JsonSerializer.Serialize(results, JsonOptions);
    }

    [McpServerTool(Name = "fetch_invoice", ReadOnly = true)]
    [Description("Fetch a single invoice by its exact id (for example, INV-2001), including its line items and total. Returns JSON, or an error message if not found.")]
    public string FetchInvoice(
        [Description("The exact invoice id, e.g. INV-2001.")] string invoiceId)
    {
        var invoice = repository.GetInvoice(invoiceId);
        return invoice is null
            ? $"No invoice found with id '{invoiceId}'."
            : JsonSerializer.Serialize(invoice, JsonOptions);
    }

    [McpServerTool(Name = "query_invoices", ReadOnly = true)]
    [Description("Query invoices using optional structured filters. All filters are combined with AND. Returns a JSON array of matching invoices.")]
    public string QueryInvoices(
        [Description("Filter by the owning customer id, e.g. CUST-1001.")] string? customerId = null,
        [Description("Filter by status (e.g. Paid, Open, Overdue).")] string? status = null,
        [Description("Filter by currency code (e.g. USD, EUR).")] string? currency = null,
        [Description("Only include invoices with a total greater than or equal to this amount.")] decimal? minTotal = null)
    {
        IEnumerable<Invoice> results = repository.Invoices;

        if (!string.IsNullOrWhiteSpace(customerId))
        {
            results = results.Where(i => string.Equals(i.CustomerId, customerId.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            results = results.Where(i => string.Equals(i.Status, status.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(currency))
        {
            results = results.Where(i => string.Equals(i.Currency, currency.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        if (minTotal is { } floor)
        {
            results = results.Where(i => i.Total >= floor);
        }

        return JsonSerializer.Serialize(results, JsonOptions);
    }

    private static bool Contains(string value, string term) =>
        value.Contains(term, StringComparison.OrdinalIgnoreCase);
}
