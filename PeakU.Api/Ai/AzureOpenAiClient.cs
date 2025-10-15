using System.Text;
using System.Text.Json;

namespace PeakU.Api.Ai;

public class AzureOpenAiClient : IAiClient
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AzureOpenAiClient> _logger;

    public AzureOpenAiClient(HttpClient httpClient, IConfiguration configuration, ILogger<AzureOpenAiClient> logger)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _logger = logger;
        
        var apiKey = _configuration["AZURE_OPENAI_API_KEY"];
        var endpoint = _configuration["AZURE_OPENAI_ENDPOINT"];
        
        if (string.IsNullOrEmpty(apiKey) || string.IsNullOrEmpty(endpoint))
        {
            throw new InvalidOperationException("AZURE_OPENAI_API_KEY and AZURE_OPENAI_ENDPOINT are required");
        }
        
        _httpClient.DefaultRequestHeaders.Add("api-key", apiKey);
    }

    public async Task<IAsyncEnumerable<string>> StreamChatAsync(ChatRequest request, CancellationToken cancellationToken = default)
    {
        var deployment = _configuration["AZURE_OPENAI_DEPLOYMENT"] ?? "gpt-4";
        var endpoint = _configuration["AZURE_OPENAI_ENDPOINT"];
        var url = $"{endpoint}/openai/deployments/{deployment}/chat/completions?api-version=2024-02-15-preview";

        var messages = new List<object>
        {
            new { role = "system", content = request.SystemPrompt }
        };

        if (!string.IsNullOrEmpty(request.UserContext))
        {
            messages.Add(new { role = "system", content = $"User context: {request.UserContext}" });
        }

        messages.Add(new { role = "user", content = request.Message });

        var requestBody = new
        {
            messages = messages,
            tools = request.Tools,
            tool_choice = "auto",
            stream = true
        };

        var json = JsonSerializer.Serialize(requestBody);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await _httpClient.PostAsync(url, content, cancellationToken);
        
        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogError("Azure OpenAI API error: {StatusCode} - {Content}", response.StatusCode, errorContent);
            throw new HttpRequestException($"Azure OpenAI API error: {response.StatusCode}");
        }

        return StreamResponseAsync(response, cancellationToken);
    }

    private async IAsyncEnumerable<string> StreamResponseAsync(HttpResponseMessage response, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var reader = new StreamReader(stream);

        while (!reader.EndOfStream && !cancellationToken.IsCancellationRequested)
        {
            var line = await reader.ReadLineAsync();
            if (string.IsNullOrEmpty(line) || !line.StartsWith("data: "))
                continue;

            var data = line[6..]; // Remove "data: " prefix
            if (data == "[DONE]")
                yield break;

            var json = JsonSerializer.Deserialize<JsonElement>(data);
            if (json.TryGetProperty("choices", out var choices) && choices.GetArrayLength() > 0)
            {
                var choice = choices[0];
                if (choice.TryGetProperty("delta", out var delta) && 
                    delta.TryGetProperty("content", out var content) &&
                    content.ValueKind == JsonValueKind.String)
                {
                    yield return content.GetString() ?? "";
                }
            }
        }
    }

    public async Task<string> SendToolResultAsync(string toolCallId, string jsonResult, CancellationToken cancellationToken = default)
    {
        // This would typically be handled in the main chat flow
        // For now, return a simple acknowledgment
        return "Tool result received and processed.";
    }
}
