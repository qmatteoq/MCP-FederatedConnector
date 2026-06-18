namespace CustomerDataMcpServer.Models;

/// <summary>
/// Represents a customer record exposed by the MCP server.
/// </summary>
public sealed record Customer
{
    public required string Id { get; init; }

    public required string Name { get; init; }

    public required string Email { get; init; }

    public required string Company { get; init; }

    public required string City { get; init; }

    public required string Country { get; init; }

    public required string Status { get; init; }

    public required DateOnly CreatedOn { get; init; }
}
