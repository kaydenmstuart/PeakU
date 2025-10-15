using PeakU.Api.Ai;
using PeakU.Api.Tools;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = null; // Use exact property names
        options.JsonSerializerOptions.PropertyNameCaseInsensitive = true; // Allow case insensitive
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();

// Add CORS for frontend
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins("http://localhost:5173", "http://localhost:3000")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

// Add HttpClient
builder.Services.AddHttpClient();

// Register AI client based on configuration
var aiProvider = builder.Configuration["AI_PROVIDER"] ?? "mock";
var aiModel = builder.Configuration["AI_MODEL"] ?? "mock-model";

// Log provider selection
var logger = builder.Services.BuildServiceProvider().GetRequiredService<ILogger<Program>>();
logger.LogInformation("AI_PROVIDER={Provider}, AI_MODEL={Model}", aiProvider, aiModel);

string selectedProvider;
switch (aiProvider.ToLowerInvariant())
{
    case "openai":
        var openaiKey = builder.Configuration["OPENAI_API_KEY"];
        if (string.IsNullOrEmpty(openaiKey))
        {
            logger.LogWarning("OPENAI_API_KEY not found, falling back to MockAiClient");
            builder.Services.AddScoped<IAiClient, MockAiClient>();
            selectedProvider = "mock (no OpenAI key)";
        }
        else
        {
            // Check if we should use mock due to quota issues
            var useMock = builder.Configuration["USE_MOCK_AI"] == "true";
            if (useMock)
            {
                logger.LogWarning("USE_MOCK_AI=true, using MockAiClient instead of OpenAI");
                builder.Services.AddScoped<IAiClient, MockAiClient>();
                selectedProvider = "mock (quota exceeded)";
            }
            else
            {
                builder.Services.AddScoped<IAiClient, OpenAiClient>();
                selectedProvider = "openai";
            }
        }
        break;
    case "azure":
        var azureKey = builder.Configuration["AZURE_OPENAI_API_KEY"];
        var azureEndpoint = builder.Configuration["AZURE_OPENAI_ENDPOINT"];
        if (string.IsNullOrEmpty(azureKey) || string.IsNullOrEmpty(azureEndpoint))
        {
            logger.LogWarning("Azure OpenAI credentials not found, falling back to MockAiClient");
            builder.Services.AddScoped<IAiClient, MockAiClient>();
            selectedProvider = "mock (no Azure credentials)";
        }
        else
        {
            builder.Services.AddScoped<IAiClient, AzureOpenAiClient>();
            selectedProvider = "azure";
        }
        break;
    default:
        logger.LogWarning("Using MockAiClient (no real LLM keys found)");
        builder.Services.AddScoped<IAiClient, MockAiClient>();
        selectedProvider = "mock";
        break;
}

// Store provider info for debug endpoint
builder.Services.AddSingleton(new ProviderInfo { Provider = selectedProvider, Model = aiModel });

// Register tools
builder.Services.AddScoped<WorkoutPlanTool>();
builder.Services.AddScoped<ExerciseLookupTool>();
builder.Services.AddScoped<NutritionTool>();
builder.Services.AddScoped<ScheduleTool>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseCors();

// Health check endpoint
app.MapGet("/healthz", () => new { ok = true })
   .WithName("HealthCheck");

// Debug endpoint for provider info
app.MapGet("/debug/provider", (IServiceProvider services) =>
{
    var providerInfo = services.GetRequiredService<ProviderInfo>();
    return providerInfo;
})
.WithName("DebugProvider");

// Map controllers
app.MapControllers();

app.Run();

public class ProviderInfo
{
    public string Provider { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
}
