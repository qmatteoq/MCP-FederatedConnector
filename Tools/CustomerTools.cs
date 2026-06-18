using System.ComponentModel;
using System.Text.Json;
using CustomerDataMcpServer.Data;
using CustomerDataMcpServer.Models;
using ModelContextProtocol.Server;

namespace CustomerDataMcpServer.Tools;

/// <summary>
/// Read-only MCP tools for browsing fake customer data.
/// </summary>
[McpServerToolType]
public sealed class CustomerTools(DataRepository repository)
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    [McpServerTool(Name = "search_customers", ReadOnly = true)]
    [Description("Search customers by a free-text term. Matches against id, name, email, company, city, country, and status. Returns a JSON array of matching customers.")]
    public string SearchCustomers(
        [Description("Free-text term to search for. Leave empty to return all customers.")] string? query = null,
        [Description("Maximum number of results to return (default 20).")] int limit = 20)
    {
        IEnumerable<Customer> results = repository.Customers;

        if (!string.IsNullOrWhiteSpace(query))
        {
            var term = query.Trim();
            results = results.Where(c =>
                Contains(c.Id, term) ||
                Contains(c.Name, term) ||
                Contains(c.Email, term) ||
                Contains(c.Company, term) ||
                Contains(c.City, term) ||
                Contains(c.Country, term) ||
                Contains(c.Status, term));
        }

        results = results.Take(Math.Clamp(limit, 1, 100));
        return JsonSerializer.Serialize(results, JsonOptions);
    }

    [McpServerTool(Name = "fetch_customer", ReadOnly = true)]
    [Description("Fetch a single customer by its exact id (for example, CUST-1001). Returns the customer as JSON, or an error message if not found.")]
    public string FetchCustomer(
        [Description("The exact customer id, e.g. CUST-1001.")] string customerId)
    {
        var customer = repository.GetCustomer(customerId);
        return customer is null
            ? $"No customer found with id '{customerId}'."
            : JsonSerializer.Serialize(customer, JsonOptions);
    }

    [McpServerTool(Name = "query_customers", ReadOnly = true)]
    [Description("Query customers using optional structured filters. All filters are combined with AND. Returns a JSON array of matching customers.")]
    public string QueryCustomers(
        [Description("Filter by status (e.g. Active, Inactive, Suspended).")] string? status = null,
        [Description("Filter by country (case-insensitive exact match).")] string? country = null,
        [Description("Filter by company (case-insensitive substring match).")] string? company = null)
    {
        IEnumerable<Customer> results = repository.Customers;

        if (!string.IsNullOrWhiteSpace(status))
        {
            results = results.Where(c => string.Equals(c.Status, status.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(country))
        {
            results = results.Where(c => string.Equals(c.Country, country.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(company))
        {
            results = results.Where(c => Contains(c.Company, company.Trim()));
        }

        return JsonSerializer.Serialize(results, JsonOptions);
    }

    [McpServerTool(Name = "count_customers", ReadOnly = true)]
    [Description("Return the total number of customers and a breakdown of how many are in each status. Read-only summary that does not list individual records. Returns JSON with 'total' and 'byStatus'.")]
    public string CountCustomers()
    {
        var byStatus = repository.Customers
            .GroupBy(c => c.Status, StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(g => g.Count())
            .ToDictionary(g => g.Key, g => g.Count());

        var summary = new
        {
            total = repository.Customers.Count(),
            byStatus,
        };

        return JsonSerializer.Serialize(summary, JsonOptions);
    }

    private static bool Contains(string value, string term) =>
        value.Contains(term, StringComparison.OrdinalIgnoreCase);
}
