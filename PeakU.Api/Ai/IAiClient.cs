using System.Text.Json;

namespace PeakU.Api.Ai;

public interface IAiClient
{
    Task<IAsyncEnumerable<string>> StreamChatAsync(ChatRequest request, CancellationToken cancellationToken = default);
    Task<string> SendToolResultAsync(string toolCallId, string jsonResult, CancellationToken cancellationToken = default);
}

public class ChatResponse
{
    public string Content { get; set; } = string.Empty;
    public List<ToolCall> ToolCalls { get; set; } = new();
    public bool IsComplete { get; set; }
}

public class ChatRequest
{
    public string UserId { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string SystemPrompt { get; set; } = string.Empty;
    public List<ToolDefinition> Tools { get; set; } = new();
    public string? UserContext { get; set; }
}

public class ToolDefinition
{
    public string Type { get; set; } = "function";
    public ToolFunction Function { get; set; } = new();
}

public class ToolFunction
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public JsonElement Parameters { get; set; }
}

public class ToolCall
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public JsonElement Arguments { get; set; }
}
