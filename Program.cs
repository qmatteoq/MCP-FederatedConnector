using CustomerDataMcpServer.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Identity.Web;
using ModelContextProtocol.AspNetCore.Authentication;
using ModelContextProtocol.Authentication;

var builder = WebApplication.CreateBuilder(args);

// Shared, read-only in-memory data store.
builder.Services.AddSingleton<DataRepository>();

// Public base URL clients use to reach this server and the scope they must request.
var serverUrl = builder.Configuration["Mcp:ServerUrl"] ?? "http://localhost:5000";
var mcpScope = builder.Configuration["Mcp:Scope"];
var authorizationServer =
    $"{builder.Configuration["AzureAd:Instance"]!.TrimEnd('/')}/{builder.Configuration["AzureAd:TenantId"]}/v2.0";

// The MCP endpoint path. The OAuth resource identifier (RFC 9728) MUST be the full
// URL clients actually call, including this path, or PRM validation fails.
const string mcpPath = "/mcp";
var resourceUrl = $"{serverUrl.TrimEnd('/')}{mcpPath}";

// Protect the server with Microsoft Entra ID. The MCP scheme adds OAuth resource
// metadata (RFC 9728) to 401 challenges so MCP clients can discover how to authenticate,
// while Microsoft.Identity.Web validates the incoming JWT bearer tokens.
builder.Services.AddAuthentication(options =>
{
    options.DefaultChallengeScheme = McpAuthenticationDefaults.AuthenticationScheme;
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
})
    .AddMicrosoftIdentityWebApi(builder.Configuration.GetSection("AzureAd"));

builder.Services.AddAuthentication()
    .AddMcp(options =>
    {
        options.ResourceMetadata = new ProtectedResourceMetadata
        {
            Resource = resourceUrl,
            AuthorizationServers = { authorizationServer },
            ScopesSupported = mcpScope is null ? [] : [mcpScope],
        };
    });

builder.Services.AddAuthorization();

// Allow any origin (test server only). Expose Mcp-Session-Id so browser-based
// MCP clients (e.g. MCP Inspector) can read it from the response.
builder.Services.AddCors(options =>
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod()
              .WithExposedHeaders("Mcp-Session-Id", "WWW-Authenticate")));

// Register the MCP server with the Streamable HTTP transport and discover tools in this assembly.
builder.Services
    .AddMcpServer()
    .WithHttpTransport()
    .WithToolsFromAssembly();

var app = builder.Build();

// Listen on both HTTP and HTTPS unless the URLs are overridden (e.g. via ASPNETCORE_URLS).
if (!app.Urls.Any() &&
    string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ASPNETCORE_URLS")))
{
    app.Urls.Add("http://localhost:5000");
    app.Urls.Add("https://localhost:5001");
}

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

// Map the MCP endpoints (Streamable HTTP) at the "/mcp" path, requiring a valid token.
app.MapMcp(mcpPath).RequireAuthorization();

app.Run();
