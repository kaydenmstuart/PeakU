using System.Text;
using System.Text.Json;

namespace PeakU.Api.Ai;

public class OpenAiClient : IAiClient
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<OpenAiClient> _logger;

    public OpenAiClient(HttpClient httpClient, IConfiguration configuration, ILogger<OpenAiClient> logger)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _logger = logger;
        
        var apiKey = _configuration["OPENAI_API_KEY"];
        if (string.IsNullOrEmpty(apiKey))
        {
            throw new InvalidOperationException("OPENAI_API_KEY is required");
        }
        
        _httpClient.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);
    }

    public async Task<IAsyncEnumerable<string>> StreamChatAsync(ChatRequest request, CancellationToken cancellationToken = default)
    {
        var model = _configuration["AI_MODEL"] ?? "gpt-4o-mini";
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
            model = model,
            messages = messages,
            tools = request.Tools,
            tool_choice = "auto",
            stream = true
        };

        var json = JsonSerializer.Serialize(requestBody);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await _httpClient.PostAsync("https://api.openai.com/v1/chat/completions", content, cancellationToken);
        
        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogError("OpenAI API error: {StatusCode} - {Content}", response.StatusCode, errorContent);
            throw new HttpRequestException($"OpenAI API error: {response.StatusCode}");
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
