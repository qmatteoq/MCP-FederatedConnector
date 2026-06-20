# Customer Data MCP Server

A sample [Model Context Protocol](https://modelcontextprotocol.io/) (MCP) server built with
**.NET 10 / C#** that exposes **read-only** access to fake customer and invoice data over the
Streamable HTTP transport, protected with Microsoft Entra ID authentication.

> 📝 **Blog post:** This repository accompanies the article
> [From MCP server to Copilot data source: building a federated connector](https://www.developerscantina.com/p/mcp-federated-connector/),
> which walks through securing this server with Microsoft Entra and registering it as a
> federated Copilot Connector for Microsoft 365 Copilot.

## Tools

All tools are marked `readOnly` — the server never mutates data.

### Customers

| Tool | Description |
| --- | --- |
| `search_customers` | Free-text search across id, name, email, company, city, country, and status. |
| `fetch_customer` | Fetch a single customer by exact id (e.g. `CUST-1001`). |
| `query_customers` | Structured filtering by `status`, `country`, and `company` (combined with AND). |
| `count_customers` | Summary count of all customers with a breakdown by `status` (no individual records). |

### Invoices

| Tool | Description |
| --- | --- |
| `search_invoices` | Free-text search across id, customer id, status, and currency. |
| `fetch_invoice` | Fetch a single invoice by exact id (e.g. `INV-2001`), including line items and total. |
| `query_invoices` | Structured filtering by `customerId`, `status`, `currency`, and `minTotal`. |

## Project layout

```
Models/Customer.cs        Customer record
Models/Invoice.cs         Invoice and line-item records
Data/DataRepository.cs    In-memory seeded fake data (read-only)
Tools/CustomerTools.cs    search_customers / fetch_customer / query_customers / count_customers
Tools/InvoiceTools.cs     search_invoices / fetch_invoice / query_invoices
Program.cs                Web host + MCP server registration (Streamable HTTP + Entra auth)
appsettings.json          Microsoft Entra ID and MCP resource-metadata configuration
cowork-plugin/            Microsoft 365 Copilot Cowork plugin that consumes this MCP server
```

## Build & run

```powershell
dotnet build -c Release
dotnet run -c Release
```

The server communicates over **Streamable HTTP** (JSON-RPC). By default Kestrel listens on the
URLs configured for the app (e.g. `http://localhost:5000`); the MCP endpoint is mapped at `/mcp`.
Set a fixed port with the `ASPNETCORE_URLS` environment variable if needed, for example
`ASPNETCORE_URLS=http://localhost:5000`.

## Authentication & authorization

The `/mcp` endpoint is protected with **Microsoft Entra ID** (OAuth 2.0 / JWT bearer tokens).
Every request must present a valid access token; unauthenticated requests receive a
`401 Unauthorized` with a `WWW-Authenticate` header pointing at the OAuth resource metadata
([RFC 9728](https://datatracker.ietf.org/doc/rfc9728/)), which MCP clients use to discover how
to authenticate.

### How it works

- [Microsoft.Identity.Web](https://learn.microsoft.com/entra/msal/dotnet/microsoft-identity-web/)
  validates incoming JWT bearer tokens (issuer, audience, signature, lifetime).
- The MCP authentication scheme serves the discovery document at
  `/.well-known/oauth-protected-resource`, advertising the authorization server and the required
  scope.
- `MapMcp("/mcp").RequireAuthorization()` enforces a valid token on every MCP call.

### Configuration

Settings live in [appsettings.json](appsettings.json) and come from the Entra app registration:

| Setting | Description |
| --- | --- |
| `AzureAd:Instance` | Entra login authority (`https://login.microsoftonline.com/`). |
| `AzureAd:TenantId` | Tenant the tokens are validated against. Use `organizations` to accept any tenant (the app is multi-tenant). |
| `AzureAd:ClientId` | The app registration's client id. |
| `AzureAd:Audiences` | Accepted token audience — the client-id GUID carried by the v2 access tokens this server validates. |
| `Mcp:ServerUrl` | Public base URL clients use to reach this server (used in the resource metadata). |
| `Mcp:Scope` | Delegated scope clients must request (`…/access_as_user`). |

> When hosting behind a dev tunnel, set `Mcp:ServerUrl` to the public tunnel URL (for example
> `https://<id>-5000.euw.devtunnels.ms`) so the advertised resource metadata matches the address
> clients actually call.

## Connect from an MCP client

> The endpoint requires authentication. The clients below support the OAuth flow and will prompt
> the user to sign in with Microsoft Entra ID and consent to the `access_as_user` scope.

### VS Code (`.vscode/mcp.json`)

```json
{
  "servers": {
    "customer-data": {
      "type": "http",
      "url": "http://localhost:5000/mcp"
    }
  }
}
```

### Claude Desktop (`claude_desktop_config.json`)

```json
{
  "mcpServers": {
    "customer-data": {
      "type": "http",
      "url": "http://localhost:5000/mcp"
    }
  }
}
```

### MCP Inspector

Select transport **Streamable HTTP**, set the URL to `http://localhost:5000/mcp`, and complete the
OAuth sign-in when prompted. Inspector reads the resource metadata from the `401` challenge to drive
the flow automatically.

## Microsoft 365 Copilot Cowork plugin

The [`cowork-plugin/`](cowork-plugin/) folder contains a **Microsoft 365 Copilot Cowork**
plugin that consumes this same MCP server as a connector. It reuses the very same Entra
client app registration and Teams Developer Portal OAuth registration created for the
federated connector — the same authentication setup powers both surfaces.

The plugin is a Microsoft 365 App Package (a `.zip` with all files at the root):

```
cowork-plugin/
  manifest.json                              M365 Unified App Manifest (v1.28): skill + MCP connector
  color.png                                  Full-color app icon (192x192)
  outline.png                                Outline app icon (32x32)
  toolDescription.json                       The MCP tools, matching the server's tools/list response
  skills/customer-data-assistant/SKILL.md    Skill that routes requests to the connector's tools
```

The connector is declared under `agentConnectors` in `manifest.json`. Its
`authorization` block uses `OAuthPluginVault` with a `referenceId` pointing at the OAuth
client registration in the Teams Developer Portal:

```json
"agentConnectors": [
  {
    "id": "mcp-data-server",
    "displayName": "Customer Data MCP Server",
    "toolSource": {
      "remoteMcpServer": {
        "mcpServerUrl": "https://<your-mcp-server-url>/mcp",
        "mcpToolDescription": { "file": "toolDescription.json" },
        "authorization": {
          "type": "OAuthPluginVault",
          "referenceId": "<your-teams-developer-portal-reference-id>"
        }
      }
    }
  }
]
```

> Replace `<your-mcp-server-url>` with the public URL of your MCP server (for example your
> dev tunnel, including the `/mcp` path) and `<your-teams-developer-portal-reference-id>`
> with the Reference ID generated when you registered the OAuth connection in the Teams
> Developer Portal.

### Packaging and deploying

Zip the contents of `cowork-plugin/` (with the files at the **root** of the archive), then
either:

- **Test it for yourself** with the Microsoft 365 Agents Toolkit CLI:
  `atk install --file-path <path-to>/cowork-plugin.zip --scope Personal`
- **Publish it to the organization** by uploading the package through the Microsoft 365
  Admin Center, the same way you publish a Teams app.

Once installed, the plugin appears in **Cowork → Sources & Skills**.

## Sample data

Six customers (`CUST-1001` … `CUST-1006`) and six invoices (`INV-2001` … `INV-2006`) are seeded
deterministically in [Data/DataRepository.cs](Data/DataRepository.cs). Invoice totals are computed
from their line items.
