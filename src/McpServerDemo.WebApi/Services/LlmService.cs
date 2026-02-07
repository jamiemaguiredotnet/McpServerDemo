namespace McpServerDemo.WebApi.Services;

public class LlmService : ILlmService
{
    public Task<string> SynthesiseAsync(string query, string context)
    {
        // Demo implementation - returns context directly
        // In production, call OpenAI/Azure OpenAI/Anthropic API to synthesise an answer
        
        // Example production implementation:
        // var response = await _openAiClient.ChatCompletions.CreateAsync(new()
        // {
        //     Model = "gpt-4o-mini",
        //     Messages =
        //     {
        //         new SystemChatMessage("You are a helpful documentation assistant. Answer the user's question based on the provided context."),
        //         new UserChatMessage($"Context:\n{context}\n\nQuestion: {query}")
        //     }
        // });
        // return response.Value.Choices[0].Message.Content;

        return Task.FromResult($"Based on the documentation:\n\n{context}");
    }
}
