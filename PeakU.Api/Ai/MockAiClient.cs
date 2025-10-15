using System.Text;

namespace PeakU.Api.Ai;

public class MockAiClient : IAiClient
{
    public Task<IAsyncEnumerable<string>> StreamChatAsync(ChatRequest request, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(StreamMockResponse(request, cancellationToken));
    }

    private async IAsyncEnumerable<string> StreamMockResponse(ChatRequest request, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var response = "Mock coach active. Set AI_PROVIDER=openai and OPENAI_API_KEY to use a real model.";
        var words = response.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        
        foreach (var word in words)
        {
            if (cancellationToken.IsCancellationRequested)
                yield break;
                
            await Task.Delay(50, cancellationToken); // Simulate streaming
            yield return word + " ";
        }
        
        // Add a final newline to complete the response
        yield return "\n";
    }

    public Task<string> SendToolResultAsync(string toolCallId, string jsonResult, CancellationToken cancellationToken = default)
    {
        return Task.FromResult("Tool result processed in mock mode.");
    }
}
