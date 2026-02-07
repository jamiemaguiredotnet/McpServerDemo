using McpServerDemo.WebApi.Services;
using ModelContextProtocol.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Register services
builder.Services.AddSingleton<IDocumentSearchService, DocumentSearchService>();
builder.Services.AddSingleton<ILlmService, LlmService>();

// Configure MCP based on environment
if (builder.Environment.IsDevelopment())
{
    builder.Services.AddMcpServer()
        .WithHttpTransport()  // SSE for dev testing
        .WithToolsFromAssembly();
}
else
{
    builder.Services.AddMcpServer()
        .WithStdioServerTransport()  // STDIO for production
        .WithToolsFromAssembly();
}

var app = builder.Build();

// Request logging for debugging
if (app.Environment.IsDevelopment())
{
    app.Use(async (context, next) =>
    {
        Console.WriteLine($">>> Request: {context.Request.Method} {context.Request.Path}");
        await next();
    });
}

// Disable HTTPS redirect in development (breaks SSE in some clients)
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

// Map the MCP endpoint
app.MapMcp();

app.Run();
