# Model Context Protocol (MCP): Building and Debugging Your First MCP Server in .NET

In earlier posts, we've explored how AI agents can be extended using function tools and plugins.

In this post, we take a look at the Model Context Protocol (MCP) – an emerging standard that lets AI assistants like Claude, Cursor, and VS Code Continue discover and call tools exposed by your applications.

Specifically, we cover the following:

- What is MCP
- Why MCP matters for AI applications
- Setting up an MCP server in ASP.NET Core
- Transport options: SSE vs STDIO
- Testing and debugging your MCP server
- Running in Visual Studio and consuming with VS Code Continue
- Configuring popular MCP clients

A practical walkthrough is included. Let's dig in.

~

## What Is MCP

The Model Context Protocol (MCP) is an open standard that enables AI assistants to discover and invoke tools exposed by external servers. Think of it as a universal adapter that lets any MCP-compatible client communicate with any MCP-compatible server.

Rather than building custom integrations for each AI tool, you build one MCP server and multiple clients can consume it.

The protocol uses JSON-RPC 2.0 over different transport mechanisms, making it both standardised and flexible.

~

## Why MCP Matters

Traditional AI integrations require custom code for each platform. If you want your documentation search to work in Claude Desktop, Cursor, and VS Code Continue, you'd typically need three separate integrations.

MCP changes this. Build once, connect everywhere.

Key benefits include:

- **Tool Discovery**: Clients automatically discover what tools your server offers
- **Standardised Communication**: JSON-RPC 2.0 provides a well-defined message format
- **Multiple Transports**: Choose HTTP/SSE for development, STDIO for production
- **Growing Ecosystem**: Major AI tools are adopting MCP support

~

## Setting Up an MCP Server in ASP.NET Core

Let's build an MCP server that exposes a documentation search tool. We'll use Microsoft's MCP SDK.

First, add the required NuGet packages:

```bash
dotnet add package ModelContextProtocol --prerelease
dotnet add package ModelContextProtocol.AspNetCore --prerelease
```

Next, configure the MCP server in `Program.cs`:

```csharp
var builder = WebApplication.CreateBuilder(args);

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

// Map the MCP endpoint
app.MapMcp();

app.Run();
```

The key decision here is the transport mechanism. During development, HTTP/SSE is easier to debug. For production deployments to Claude Desktop, STDIO is preferred.

~

## Creating Your First MCP Tool

MCP tools are similar to function tools in the Microsoft Agent Framework. You annotate methods with descriptive attributes to help AI clients understand when to invoke them.

Here's a documentation search tool:

```csharp
using ModelContextProtocol.Server;
using System.ComponentModel;

namespace MyApp.MCP.Tools;

[McpServerToolType]
public class SearchDocs
{
    private readonly IDocumentSearchService _searchService;
    private readonly ILlmService _llmService;

    public SearchDocs(
        IDocumentSearchService searchService,
        ILlmService llmService)
    {
        _searchService = searchService;
        _llmService = llmService;
    }

    [McpServerTool]
    [Description("Searches documentation and returns a synthesised answer")]
    public async Task<string> Search(
        [Description("The natural language search query")] 
        string query,
        [Description("Optional category filter: API, Tutorials, Examples, Reference")] 
        string? category = null)
    {
        // 1. Vector search for relevant chunks
        var chunks = await _searchService.SearchAsync(query, category);
        
        if (!chunks.Any())
        {
            return "No relevant documentation found for your query.";
        }

        // 2. Fetch full documents
        var documents = await _searchService.GetFullDocumentsAsync(chunks);

        // 3. Synthesise answer using LLM
        var context = string.Join("\n\n", documents.Select(d => d.Content));
        var answer = await _llmService.SynthesiseAsync(query, context);

        // 4. Return with source attribution
        var sources = string.Join("\n", documents.Select(d => $"- {d.Url}"));
        return $"{answer}\n\n**Sources:**\n{sources}";
    }
}
```

The `[Description]` attributes are crucial – they tell the AI client what the tool does and how to use it.

~

## Testing with MCP Inspector

The fastest way to test your MCP server is using the MCP Inspector. This is a browser-based tool from Anthropic.

First, ensure Node.js is installed:

```powershell
winget install OpenJS.NodeJS.LTS
```

Then launch the inspector:

```powershell
npx @modelcontextprotocol/inspector
```

Open `http://localhost:6274` in your browser and connect to your SSE endpoint:

```
http://localhost:5125/sse
```

You should see your tools listed. Click on a tool to test it with sample inputs.

~

## Testing with MCP Explorer (Windows)

If you prefer a native Windows experience without Node.js, MCP Explorer is an excellent alternative.

Download it from [https://mcp-explorer.com](https://mcp-explorer.com) and install.

Key features include:

- **No Node.js Required**: A standalone Windows application
- **Auto-Detection**: Automatically discovers servers from your Claude Desktop config
- **Visual Tool Execution**: Test tools with a clean UI
- **JSON-RPC Monitoring**: See the raw protocol messages for debugging

To connect manually, enter your SSE endpoint URL:

```
http://localhost:5125/sse
```

MCP Explorer is particularly useful when you want to inspect the JSON-RPC traffic between client and server – great for understanding exactly what's happening under the hood.

~

## Debugging Connection Issues

When things go wrong, here's a systematic approach to debugging.

**Add Request Logging**

Add middleware to see what requests are hitting your server:

```csharp
app.Use(async (context, next) =>
{
    Console.WriteLine($">>> Request: {context.Request.Method} {context.Request.Path}");
    await next();
});
```

**Check for HTTPS Redirect Issues**

A common gotcha is HTTPS redirection breaking SSE connections. Disable it for development:

```csharp
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}
```

**Verify Port Configuration**

Check your `launchSettings.json` to confirm the correct ports:

```json
{
  "profiles": {
    "http": {
      "applicationUrl": "http://localhost:5125"
    },
    "https": {
      "applicationUrl": "https://localhost:7073;http://localhost:5125"
    }
  }
}
```

**Watch for Multiple Instances**

If you're getting unexpected behaviour, check Task Manager for stray `dotnet.exe` processes. Multiple instances can cause port conflicts.

~

## Running Your MCP Server in Visual Studio and Consuming with VS Code Continue

A common development workflow is to run your MCP server in Visual Studio while consuming it from VS Code with the Continue extension. This gives you the best of both worlds: full debugging capabilities in VS and AI-assisted coding in VS Code.

**Step 1: Configure Visual Studio**

Open your solution in Visual Studio 2022. Ensure your `launchSettings.json` has the HTTP profile configured:

```json
{
  "profiles": {
    "http": {
      "commandName": "Project",
      "dotnetRunMessages": true,
      "launchBrowser": false,
      "applicationUrl": "http://localhost:5125",
      "environmentVariables": {
        "ASPNETCORE_ENVIRONMENT": "Development"
      }
    }
  }
}
```

Press F5 to start debugging. You should see output confirming the server is listening:

```
info: Microsoft.Hosting.Lifetime[14]
      Now listening on: http://localhost:5125
```

**Step 2: Configure VS Code Continue**

In VS Code, install the Continue extension if you haven't already. Then create the MCP server configuration.

On Windows, create a new file at:

```
C:\Users\<username>\.continue\mcpServers\my-server.yaml
```

On macOS/Linux:

```
~/.continue/mcpServers/my-server.yaml
```

You may need to create the `.continue` and `mcpServers` folders if they don't already exist.

Add the following content:

```yaml
name: My MCP Server
version: 0.0.1
schema: v1
mcpServers:
  - name: my-server
    type: sse
    url: http://localhost:5125/sse
```

Restart VS Code or reload the Continue extension for the changes to take effect.

**Step 3: Configure Continue's LLM**

Continue needs its own LLM to decide when to use tools. Open Continue's settings and configure your preferred model. You can use OpenAI, Anthropic, or a local model via Ollama.

Example `config.yaml` for OpenAI:

```yaml
models:
  - title: GPT-4
    provider: openai
    model: gpt-4
    apiKey: your-api-key-here
```

**Step 4: Verify the Connection**

Back in Visual Studio, watch the Output window or console. When Continue connects, you should see requests like:

```
>>> Request: GET /sse
>>> Request: POST /message
```

The `initialize` and `tools/list` JSON-RPC calls confirm Continue has discovered your tools.

**Step 5: Use Agent Mode**

In VS Code, open the Continue panel and ensure you're in **Agent Mode** (not Chat mode). The mode selector is near the input box.

Now type a prompt that should trigger your tool:

```
Search the documentation for authentication examples
```

If everything is configured correctly, you'll see `tools/call` requests in Visual Studio's console, and your breakpoints in the tool method will be hit.

**Troubleshooting**

If Continue doesn't discover your tools:

1. Check that Visual Studio is running and the server is listening on the correct port
2. Verify the YAML file is in the correct location (`C:\Users\<username>\.continue\mcpServers\` on Windows)
3. Ensure the URL matches exactly: `http://localhost:5125/sse`
4. Restart VS Code after making configuration changes
5. Check for port conflicts – only one process can bind to port 5125

~

## Configuring MCP Clients

Once your server is running, you can connect various AI tools.

**Claude Desktop**

Edit `%APPDATA%\Claude\claude_desktop_config.json`:

```json
{
  "mcpServers": {
    "my-docs": {
      "command": "npx",
      "args": ["mcp-remote", "http://localhost:5125/sse"]
    }
  }
}
```

**Cursor**

In Settings → MCP:

```json
{
  "mcpServers": {
    "my-docs": {
      "url": "http://localhost:5125/sse",
      "transport": "sse"
    }
  }
}
```

**VS Code Continue**

Create a file at `C:\Users\<username>\.continue\mcpServers\my-docs.yaml` (Windows) or `~/.continue/mcpServers/my-docs.yaml` (macOS/Linux):

```yaml
name: My Docs
version: 0.0.1
schema: v1
mcpServers:
  - name: my-docs
    type: sse
    url: http://localhost:5125/sse
```

Note: Continue requires its own LLM configured to use tools. Ensure you have an API key set up and are using Agent Mode.

~

## Tips for Triggering Tool Usage

The LLM decides whether to use your tools based on the user's prompt. To improve tool invocation:

**Be Explicit in Prompts**

- ✅ "Search the docs for authentication examples"
- ✅ "Use the documentation tool to find API reference info"
- ❌ "How do I authenticate?" (might use general knowledge)

**Use Clear Tool Descriptions**

Your `[Description]` attributes should be specific and action-oriented. The LLM reads these to decide when to invoke your tool.

**Check Agent Mode**

In tools like Continue, ensure you're in Agent mode, not Chat mode. Tools only work in Agent mode.

~

## What's Next

In this post, we've covered the fundamentals of building and debugging an MCP server. In future posts, we'll explore:

- Query logging for training data collection
- Caching with vector similarity matching
- Authentication and authorisation for MCP endpoints
- Deploying MCP servers to Azure

MCP represents a significant step forward in AI tool interoperability. By adopting this standard, you're building integrations that will work across an expanding ecosystem of AI assistants.

~

## Resources

- [Model Context Protocol Specification](https://modelcontextprotocol.io/)
- [MCP Inspector](https://github.com/modelcontextprotocol/inspector)
- [Microsoft MCP SDK](https://github.com/microsoft/semantic-kernel)

---

*Have you built an MCP server? I'd love to hear about your experiences. Connect with me on [Twitter](https://twitter.com/jamie_maguire1) or [LinkedIn](https://www.linkedin.com/in/jamiemaguiredotnet/).*
