using CustomerDataMcpServer.Models;

namespace CustomerDataMcpServer.Data;

/// <summary>
/// In-memory store of deterministic fake customers and invoices.
/// All access is read-only.
/// </summary>
public sealed class DataRepository
{
    private readonly IReadOnlyList<Customer> _customers;
    private readonly IReadOnlyList<Invoice> _invoices;

    public DataRepository()
    {
        _customers = SeedCustomers();
        _invoices = SeedInvoices();
    }

    public IReadOnlyList<Customer> Customers => _customers;

    public IReadOnlyList<Invoice> Invoices => _invoices;

    public Customer? GetCustomer(string id) =>
        _customers.FirstOrDefault(c => string.Equals(c.Id, id, StringComparison.OrdinalIgnoreCase));

    public Invoice? GetInvoice(string id) =>
        _invoices.FirstOrDefault(i => string.Equals(i.Id, id, StringComparison.OrdinalIgnoreCase));

    public IEnumerable<Invoice> GetInvoicesForCustomer(string customerId) =>
        _invoices.Where(i => string.Equals(i.CustomerId, customerId, StringComparison.OrdinalIgnoreCase));

    private static IReadOnlyList<Customer> SeedCustomers() =>
    [
        new() { Id = "CUST-1001", Name = "Alice Johnson", Email = "alice.johnson@contoso.com", Company = "Contoso Ltd", City = "Seattle", Country = "USA", Status = "Active", CreatedOn = new DateOnly(2023, 1, 15) },
        new() { Id = "CUST-1002", Name = "Bruno Costa", Email = "bruno.costa@fabrikam.com", Company = "Fabrikam Inc", City = "Lisbon", Country = "Portugal", Status = "Active", CreatedOn = new DateOnly(2023, 3, 4) },
        new() { Id = "CUST-1003", Name = "Chen Wei", Email = "chen.wei@adventure-works.com", Company = "Adventure Works", City = "Singapore", Country = "Singapore", Status = "Suspended", CreatedOn = new DateOnly(2022, 11, 22) },
        new() { Id = "CUST-1004", Name = "Diana Müller", Email = "diana.mueller@northwind.com", Company = "Northwind Traders", City = "Berlin", Country = "Germany", Status = "Active", CreatedOn = new DateOnly(2024, 6, 9) },
        new() { Id = "CUST-1005", Name = "Eshan Patel", Email = "eshan.patel@tailspintoys.com", Company = "Tailspin Toys", City = "Mumbai", Country = "India", Status = "Inactive", CreatedOn = new DateOnly(2021, 8, 30) },
        new() { Id = "CUST-1006", Name = "Fatima Al-Sayed", Email = "fatima.alsayed@wingtiptoys.com", Company = "Wingtip Toys", City = "Dubai", Country = "UAE", Status = "Active", CreatedOn = new DateOnly(2024, 2, 18) },
    ];

    private static IReadOnlyList<Invoice> SeedInvoices() =>
    [
        new()
        {
            Id = "INV-2001", CustomerId = "CUST-1001", IssuedOn = new DateOnly(2025, 1, 10), DueOn = new DateOnly(2025, 2, 9),
            Status = "Paid", Currency = "USD",
            LineItems =
            [
                new() { Description = "Annual Support Plan", Quantity = 1, UnitPrice = 1200m },
                new() { Description = "Onboarding Workshop", Quantity = 2, UnitPrice = 450m },
            ],
        },
        new()
        {
            Id = "INV-2002", CustomerId = "CUST-1002", IssuedOn = new DateOnly(2025, 2, 1), DueOn = new DateOnly(2025, 3, 3),
            Status = "Open", Currency = "EUR",
            LineItems =
            [
                new() { Description = "Cloud Hosting (monthly)", Quantity = 12, UnitPrice = 80m },
                new() { Description = "Premium SLA Add-on", Quantity = 1, UnitPrice = 600m },
            ],
        },
        new()
        {
            Id = "INV-2003", CustomerId = "CUST-1001", IssuedOn = new DateOnly(2025, 3, 15), DueOn = new DateOnly(2025, 4, 14),
            Status = "Overdue", Currency = "USD",
            LineItems =
            [
                new() { Description = "Additional User Seats", Quantity = 25, UnitPrice = 15m },
            ],
        },
        new()
        {
            Id = "INV-2004", CustomerId = "CUST-1004", IssuedOn = new DateOnly(2025, 4, 2), DueOn = new DateOnly(2025, 5, 2),
            Status = "Open", Currency = "EUR",
            LineItems =
            [
                new() { Description = "Data Migration Service", Quantity = 1, UnitPrice = 3500m },
                new() { Description = "Training (per day)", Quantity = 3, UnitPrice = 800m },
            ],
        },
        new()
        {
            Id = "INV-2005", CustomerId = "CUST-1006", IssuedOn = new DateOnly(2025, 5, 20), DueOn = new DateOnly(2025, 6, 19),
            Status = "Paid", Currency = "USD",
            LineItems =
            [
                new() { Description = "Enterprise License", Quantity = 1, UnitPrice = 9800m },
            ],
        },
        new()
        {
            Id = "INV-2006", CustomerId = "CUST-1003", IssuedOn = new DateOnly(2024, 12, 5), DueOn = new DateOnly(2025, 1, 4),
            Status = "Overdue", Currency = "SGD",
            LineItems =
            [
                new() { Description = "Consulting Retainer", Quantity = 6, UnitPrice = 2000m },
            ],
        },
    ];
}
