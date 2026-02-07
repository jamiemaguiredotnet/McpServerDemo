namespace McpServerDemo.WebApi.Services;

public interface ILlmService
{
    Task<string> SynthesiseAsync(string query, string context);
}
