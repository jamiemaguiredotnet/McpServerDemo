using McpServerDemo.WebApi.Services;
using ModelContextProtocol.Server;
using System.ComponentModel;

namespace McpServerDemo.WebApi.Tools;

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
    public async Task<string> Search([Description("The natural language search query")] string query)
    {
        // 1. Vector search for relevant chunks
        var chunks = await _searchService.SearchAsync(query);
        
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
