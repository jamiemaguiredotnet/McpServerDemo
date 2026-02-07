namespace McpServerDemo.WebApi.Services;

public class DocumentSearchService : IDocumentSearchService
{
    // Sample documents for demo purposes
    // In production, this would query a vector database like Elasticsearch
    private static readonly List<Document> _sampleDocs = new()
    {
        new Document(
            "1",
            "https://docs.example.com/api/authentication",
            "Authentication API",
            "To authenticate with the API, include your API key in the Authorization header. Use the format: Authorization: Bearer YOUR_API_KEY. API keys can be generated from the dashboard."
        ),
        new Document(
            "2",
            "https://docs.example.com/tutorials/getting-started",
            "Getting Started Tutorial",
            "Welcome to our platform! This tutorial will guide you through the initial setup. First, install the SDK using npm install @example/sdk. Then, initialise the client with your credentials."
        ),
        new Document(
            "3",
            "https://docs.example.com/examples/basic-usage",
            "Basic Usage Examples",
            "Here are some common usage patterns. To create a new resource, use client.create(). To fetch existing resources, use client.get(id). To update, use client.update(id, data)."
        ),
        new Document(
            "4",
            "https://docs.example.com/reference/errors",
            "Error Reference",
            "Common error codes: 400 Bad Request - Invalid input parameters. 401 Unauthorized - Missing or invalid API key. 404 Not Found - Resource does not exist. 429 Too Many Requests - Rate limit exceeded."
        )
    };

    public Task<IEnumerable<DocumentChunk>> SearchAsync(string query)
    {
        // Simple keyword matching for demo
        // In production, use vector similarity search
        var queryLower = query.ToLowerInvariant();
        
        var chunks = _sampleDocs
            .Where(d => d.Content.ToLowerInvariant().Contains(queryLower) ||
                        d.Title.ToLowerInvariant().Contains(queryLower))
            .Select(d => new DocumentChunk(d.Id, d.Content[..Math.Min(200, d.Content.Length)], d.Url, 0.85))
            .ToList();

        return Task.FromResult<IEnumerable<DocumentChunk>>(chunks);
    }

    public Task<IEnumerable<Document>> GetFullDocumentsAsync(IEnumerable<DocumentChunk> chunks)
    {
        var chunkIds = chunks.Select(c => c.Id).ToHashSet();
        var documents = _sampleDocs.Where(d => chunkIds.Contains(d.Id));
        
        return Task.FromResult(documents);
    }
}
