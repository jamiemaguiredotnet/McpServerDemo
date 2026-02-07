namespace McpServerDemo.WebApi.Services;

public interface IDocumentSearchService
{
    Task<IEnumerable<DocumentChunk>> SearchAsync(string query);
    Task<IEnumerable<Document>> GetFullDocumentsAsync(IEnumerable<DocumentChunk> chunks);
}

public record DocumentChunk(string Id, string Content, string SourceUrl, double Score);

public record Document(string Id, string Url, string Title, string Content);
