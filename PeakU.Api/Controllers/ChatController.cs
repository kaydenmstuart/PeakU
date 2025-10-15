using Microsoft.AspNetCore.Mvc;
using PeakU.Api.Ai;
using PeakU.Api.Tools;
using System.Text;
using System.Text.Json;

namespace PeakU.Api.Controllers;

[ApiController]
[Route("ai")]
public class ChatController : ControllerBase
{
    private readonly IAiClient _aiClient;
    private readonly WorkoutPlanTool _workoutPlanTool;
    private readonly ExerciseLookupTool _exerciseLookupTool;
    private readonly NutritionTool _nutritionTool;
    private readonly ScheduleTool _scheduleTool;
    private readonly ILogger<ChatController> _logger;

    public ChatController(
        IAiClient aiClient,
        WorkoutPlanTool workoutPlanTool,
        ExerciseLookupTool exerciseLookupTool,
        NutritionTool nutritionTool,
        ScheduleTool scheduleTool,
        ILogger<ChatController> logger)
    {
        _aiClient = aiClient;
        _workoutPlanTool = workoutPlanTool;
        _exerciseLookupTool = exerciseLookupTool;
        _nutritionTool = nutritionTool;
        _scheduleTool = scheduleTool;
        _logger = logger;
    }

    [HttpPost("chat")]
    public async Task<IActionResult> Chat([FromBody] ChatRequestDto request)
    {
        var requestId = Guid.NewGuid().ToString();
        var startTime = DateTime.UtcNow;

        // Debug logging
        _logger.LogInformation("Received chat request: UserId={UserId}, Message={Message}", 
            request?.userId ?? "null", request?.message ?? "null");

        if (request == null)
        {
            _logger.LogError("Request body is null");
            return BadRequest("Request body is required");
        }

        if (string.IsNullOrEmpty(request.userId) || string.IsNullOrEmpty(request.message))
        {
            _logger.LogError("Missing required fields: UserId={UserId}, Message={Message}", 
                request.userId, request.message);
            return BadRequest("UserId and Message are required");
        }

        try
        {
            // Get user profile for context
            var userProfile = await GetUserProfileAsync(request.userId);
            
            // Create tools
            var tools = CreateToolDefinitions();
            
            // Create chat request
            var chatRequest = new ChatRequest
            {
                UserId = request.userId,
                Message = request.message,
                SystemPrompt = Prompts.SystemPrompt,
                Tools = tools,
                UserContext = userProfile
            };

            // Stream response with tool calling support
            Response.ContentType = "text/plain; charset=utf-8";
            Response.Headers["Cache-Control"] = "no-cache";
            Response.Headers["Connection"] = "keep-alive";

            await StreamWithToolCallsAsync(chatRequest, requestId);

            // Log metadata
            var duration = DateTime.UtcNow - startTime;
            _logger.LogInformation("Chat request {RequestId} completed in {Duration}ms", 
                requestId, duration.TotalMilliseconds);

            return new EmptyResult();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing chat request {RequestId}", requestId);
            
            // Handle OpenAI quota exceeded error
            if (ex.Message.Contains("quota") || ex.Message.Contains("insufficient_quota") || ex.Message.Contains("TooManyRequests"))
            {
                _logger.LogWarning("OpenAI quota exceeded, falling back to mock response");
                Response.ContentType = "text/plain; charset=utf-8";
                await Response.WriteAsync("I apologize, but I'm currently experiencing high demand and my quota has been exceeded. Please try again later or contact support for assistance.");
                return new EmptyResult();
            }
            
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    private async Task StreamWithToolCallsAsync(ChatRequest request, string requestId)
    {
        _logger.LogInformation("stream-start reqId={RequestId}", requestId);
        
        var responseStream = await _aiClient.StreamChatAsync(request);
        var fullResponse = "";
        var chunkCount = 0;

        await foreach (var chunk in responseStream)
        {
            chunkCount++;
            fullResponse += chunk;
            
            _logger.LogDebug("stream-chunk n={ChunkCount} len={Length}", chunkCount, chunk.Length);
            
            await Response.WriteAsync(chunk);
            await Response.Body.FlushAsync();

            // Check for tool calls in the response (simplified - in production you'd parse more carefully)
            if (chunk.Contains("generate_workout_plan") || chunk.Contains("exercise_lookup") || 
                chunk.Contains("nutrition_guidance") || chunk.Contains("propose_schedule"))
            {
                // For now, we'll execute tools based on keywords in the response
                // In a full implementation, you'd parse the actual tool calls from the AI response
                await ExecuteToolCallsAsync(request, chunk);
            }
        }
        
        _logger.LogInformation("stream-end reqId={RequestId}", requestId);
        
        // Ensure the response is properly terminated
        await Response.Body.FlushAsync();
    }

    private async Task ExecuteToolCallsAsync(ChatRequest request, string responseChunk)
    {
        // TODO: Implement proper tool calling without writing to response body
        // For now, we'll just log the tool call detection to avoid duplication
        _logger.LogDebug("Tool call detected in chunk: {Chunk}", responseChunk);
        
        // Tool execution is disabled to prevent response duplication
        // In a proper implementation, tool calls should be handled by the AI client
        // and the results should be streamed back through the main response stream
    }

    private async Task<string> GetUserProfileAsync(string userId)
    {
        try
        {
            // Load user profiles from JSON file
            var profilesPath = Path.Combine(Directory.GetCurrentDirectory(), "Data", "userProfiles.json");
            var profilesJson = await System.IO.File.ReadAllTextAsync(profilesPath);
            var profilesData = JsonSerializer.Deserialize<UserProfilesData>(profilesJson);

            // Find user profile or use default
            var userProfile = profilesData?.Profiles?.FirstOrDefault(p => p.UserId == userId);
            
            if (userProfile == null)
            {
                // Use demo user as fallback
                userProfile = profilesData?.Profiles?.FirstOrDefault(p => p.UserId == "demo_user_1") ?? 
                             new UserProfile
                             {
                                 Goal = "strength_maintenance",
                                 Experience = "intermediate",
                                 Equipment = new[] { "resistance_bands" },
                                 TimeAvailableMinutes = 25,
                                 Constraints = new[] { "knee_soreness" },
                                 Timezone = "UTC"
                             };
            }

            return $"""
                User Profile:
                - Goal: {userProfile.Goal}
                - Experience: {userProfile.Experience}
                - Equipment: {string.Join(", ", userProfile.Equipment)}
                - Time available: {userProfile.TimeAvailableMinutes} minutes
                - Constraints: {string.Join(", ", userProfile.Constraints)}
                - Timezone: {userProfile.Timezone}
                """;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading user profile for {UserId}", userId);
            
            // Fallback to default profile
            return $"""
                User Profile:
                - Goal: strength_maintenance
                - Experience: intermediate  
                - Equipment: resistance_bands
                - Time available: 25 minutes
                - Constraints: knee_soreness
                - Timezone: UTC
                """;
        }
    }

    private WorkoutPlanRequest ParseWorkoutRequest(string message)
    {
        // Parse user message to extract workout plan parameters
        var messageLower = message.ToLowerInvariant();
        
        var goal = "strength"; // default
        if (messageLower.Contains("fat loss") || messageLower.Contains("weight loss")) goal = "fat_loss";
        else if (messageLower.Contains("muscle gain") || messageLower.Contains("bulk")) goal = "muscle_gain";
        else if (messageLower.Contains("endurance") || messageLower.Contains("cardio")) goal = "endurance";
        else if (messageLower.Contains("strength")) goal = "strength";

        var daysPerWeek = 3; // default
        if (messageLower.Contains("2 day") || messageLower.Contains("twice")) daysPerWeek = 2;
        else if (messageLower.Contains("4 day")) daysPerWeek = 4;
        else if (messageLower.Contains("5 day")) daysPerWeek = 5;

        var sessionMinutes = 30; // default
        if (messageLower.Contains("15 min") || messageLower.Contains("15min")) sessionMinutes = 15;
        else if (messageLower.Contains("20 min") || messageLower.Contains("20min")) sessionMinutes = 20;
        else if (messageLower.Contains("25 min") || messageLower.Contains("25min")) sessionMinutes = 25;
        else if (messageLower.Contains("45 min") || messageLower.Contains("45min")) sessionMinutes = 45;
        else if (messageLower.Contains("60 min") || messageLower.Contains("1 hour")) sessionMinutes = 60;

        var equipment = new List<string>();
        if (messageLower.Contains("band") || messageLower.Contains("resistance")) equipment.Add("resistance_bands");
        if (messageLower.Contains("dumbbell") || messageLower.Contains("weight")) equipment.Add("dumbbells");
        if (messageLower.Contains("bodyweight") || messageLower.Contains("no equipment")) equipment.Add("bodyweight");
        if (equipment.Count == 0) equipment.Add("resistance_bands"); // default

        var experience = "intermediate"; // default
        if (messageLower.Contains("beginner") || messageLower.Contains("new")) experience = "beginner";
        else if (messageLower.Contains("advanced") || messageLower.Contains("expert")) experience = "advanced";

        var constraints = new List<string>();
        if (messageLower.Contains("knee") || messageLower.Contains("sore")) constraints.Add("knee_soreness");
        if (messageLower.Contains("back")) constraints.Add("back_issues");
        if (messageLower.Contains("shoulder")) constraints.Add("shoulder_issues");

        return new WorkoutPlanRequest
        {
            Goal = goal,
            DaysPerWeek = daysPerWeek,
            SessionMinutes = sessionMinutes,
            Equipment = equipment.ToArray(),
            Experience = experience,
            Constraints = constraints.ToArray()
        };
    }

    private ExerciseLookupRequest ParseExerciseRequest(string message)
    {
        var messageLower = message.ToLowerInvariant();
        
        var targetMuscle = "";
        if (messageLower.Contains("chest")) targetMuscle = "chest";
        else if (messageLower.Contains("back")) targetMuscle = "back";
        else if (messageLower.Contains("leg") || messageLower.Contains("quad")) targetMuscle = "legs";
        else if (messageLower.Contains("shoulder")) targetMuscle = "shoulders";
        else if (messageLower.Contains("arm") || messageLower.Contains("bicep")) targetMuscle = "arms";

        var equipment = new List<string>();
        if (messageLower.Contains("band") || messageLower.Contains("resistance")) equipment.Add("resistance_bands");
        if (messageLower.Contains("dumbbell") || messageLower.Contains("weight")) equipment.Add("dumbbells");
        if (messageLower.Contains("bodyweight") || messageLower.Contains("no equipment")) equipment.Add("bodyweight");
        if (equipment.Count == 0) equipment.Add("resistance_bands");

        var movementType = "";
        if (messageLower.Contains("compound")) movementType = "compound";
        else if (messageLower.Contains("isolation")) movementType = "isolation";
        else if (messageLower.Contains("mobility") || messageLower.Contains("stretch")) movementType = "mobility";

        var limitations = new List<string>();
        if (messageLower.Contains("knee") || messageLower.Contains("sore")) limitations.Add("knee_soreness");
        if (messageLower.Contains("back")) limitations.Add("back_issues");
        if (messageLower.Contains("shoulder")) limitations.Add("shoulder_issues");

        return new ExerciseLookupRequest
        {
            TargetMuscle = string.IsNullOrEmpty(targetMuscle) ? null : targetMuscle,
            Equipment = equipment.ToArray(),
            MovementType = string.IsNullOrEmpty(movementType) ? null : movementType,
            Limitations = limitations.ToArray()
        };
    }

    private NutritionRequest ParseNutritionRequest(string message)
    {
        var messageLower = message.ToLowerInvariant();
        
        var caloriesTarget = 500; // default
        if (messageLower.Contains("300")) caloriesTarget = 300;
        else if (messageLower.Contains("400")) caloriesTarget = 400;
        else if (messageLower.Contains("500")) caloriesTarget = 500;
        else if (messageLower.Contains("600")) caloriesTarget = 600;
        else if (messageLower.Contains("700")) caloriesTarget = 700;

        var macroTargets = new MacroTargets { Protein = 30, Carbs = 40, Fat = 20 };
        if (messageLower.Contains("high protein") || messageLower.Contains("protein"))
        {
            macroTargets.Protein = 40;
            macroTargets.Carbs = 30;
            macroTargets.Fat = 20;
        }

        var dietPref = "none";
        if (messageLower.Contains("vegetarian")) dietPref = "vegetarian";
        else if (messageLower.Contains("vegan")) dietPref = "vegan";
        else if (messageLower.Contains("keto")) dietPref = "keto";
        else if (messageLower.Contains("high protein")) dietPref = "high_protein";
        else if (messageLower.Contains("mediterranean")) dietPref = "mediterranean";

        var timeAvailable = "15min";
        if (messageLower.Contains("5 min") || messageLower.Contains("quick")) timeAvailable = "5min";
        else if (messageLower.Contains("30 min") || messageLower.Contains("30min")) timeAvailable = "30min";
        else if (messageLower.Contains("45 min") || messageLower.Contains("45min")) timeAvailable = "45min+";

        return new NutritionRequest
        {
            CaloriesTarget = caloriesTarget,
            MacroTargets = macroTargets,
            DietPref = dietPref,
            TimeAvailable = timeAvailable
        };
    }

    private ScheduleRequest ParseScheduleRequest(string message)
    {
        var messageLower = message.ToLowerInvariant();
        
        var preferredDays = new List<string>();
        if (messageLower.Contains("mon") || messageLower.Contains("monday")) preferredDays.Add("monday");
        if (messageLower.Contains("tue") || messageLower.Contains("tuesday")) preferredDays.Add("tuesday");
        if (messageLower.Contains("wed") || messageLower.Contains("wednesday")) preferredDays.Add("wednesday");
        if (messageLower.Contains("thu") || messageLower.Contains("thursday")) preferredDays.Add("thursday");
        if (messageLower.Contains("fri") || messageLower.Contains("friday")) preferredDays.Add("friday");
        if (messageLower.Contains("sat") || messageLower.Contains("saturday")) preferredDays.Add("saturday");
        if (messageLower.Contains("sun") || messageLower.Contains("sunday")) preferredDays.Add("sunday");
        if (preferredDays.Count == 0) preferredDays.AddRange(new[] { "monday", "wednesday", "friday" }); // default

        var blackoutTimes = new List<string>();
        if (messageLower.Contains("morning")) blackoutTimes.Add("06:00-12:00");
        if (messageLower.Contains("afternoon")) blackoutTimes.Add("12:00-17:00");
        if (messageLower.Contains("evening")) blackoutTimes.Add("17:00-22:00");

        var durationMinutes = 30;
        if (messageLower.Contains("15 min") || messageLower.Contains("15min")) durationMinutes = 15;
        else if (messageLower.Contains("20 min") || messageLower.Contains("20min")) durationMinutes = 20;
        else if (messageLower.Contains("25 min") || messageLower.Contains("25min")) durationMinutes = 25;
        else if (messageLower.Contains("45 min") || messageLower.Contains("45min")) durationMinutes = 45;
        else if (messageLower.Contains("60 min") || messageLower.Contains("1 hour")) durationMinutes = 60;

        var timezone = "UTC";
        if (messageLower.Contains("mt") || messageLower.Contains("mountain")) timezone = "America/Denver";
        else if (messageLower.Contains("pt") || messageLower.Contains("pacific")) timezone = "America/Los_Angeles";
        else if (messageLower.Contains("et") || messageLower.Contains("eastern")) timezone = "America/New_York";
        else if (messageLower.Contains("ct") || messageLower.Contains("central")) timezone = "America/Chicago";

        return new ScheduleRequest
        {
            PreferredDays = preferredDays.ToArray(),
            BlackoutTimes = blackoutTimes.ToArray(),
            DurationMinutes = durationMinutes,
            Timezone = timezone
        };
    }

    private List<ToolDefinition> CreateToolDefinitions()
    {
        return new List<ToolDefinition>
        {
            new()
            {
                Function = new ToolFunction
                {
                    Name = "generate_workout_plan",
                    Description = "Create a weekly workout plan tailored to user's goals and constraints.",
                    Parameters = JsonSerializer.SerializeToElement(new
                    {
                        type = "object",
                        properties = new
                        {
                            goal = new { type = "string", @enum = new[] { "fat_loss", "muscle_gain", "strength", "endurance", "recomp" } },
                            days_per_week = new { type = "integer", minimum = 1, maximum = 7 },
                            session_minutes = new { type = "integer", minimum = 10, maximum = 120 },
                            equipment = new { type = "array", items = new { type = "string" } },
                            experience = new { type = "string", @enum = new[] { "beginner", "intermediate", "advanced" } },
                            constraints = new { type = "array", items = new { type = "string" } }
                        },
                        required = new[] { "goal", "days_per_week", "session_minutes", "equipment", "experience" }
                    })
                }
            },
            new()
            {
                Function = new ToolFunction
                {
                    Name = "exercise_lookup",
                    Description = "Find exercises by muscle group, equipment, or limitations.",
                    Parameters = JsonSerializer.SerializeToElement(new
                    {
                        type = "object",
                        properties = new
                        {
                            target_muscle = new { type = "string" },
                            equipment = new { type = "array", items = new { type = "string" } },
                            movement_type = new { type = "string", @enum = new[] { "compound", "isolation", "mobility" } },
                            limitations = new { type = "array", items = new { type = "string" } }
                        }
                    })
                }
            },
            new()
            {
                Function = new ToolFunction
                {
                    Name = "nutrition_guidance",
                    Description = "Suggest meals aligned to macro targets and dietary preferences.",
                    Parameters = JsonSerializer.SerializeToElement(new
                    {
                        type = "object",
                        properties = new
                        {
                            calories_target = new { type = "integer" },
                            macro_targets = new
                            {
                                type = "object",
                                properties = new
                                {
                                    protein = new { type = "integer" },
                                    carbs = new { type = "integer" },
                                    fat = new { type = "integer" }
                                }
                            },
                            diet_pref = new { type = "string", @enum = new[] { "none", "vegetarian", "vegan", "keto", "high_protein", "mediterranean" } },
                            time_available = new { type = "string", @enum = new[] { "5min", "15min", "30min", "45min+" } }
                        }
                    })
                }
            },
            new()
            {
                Function = new ToolFunction
                {
                    Name = "propose_schedule",
                    Description = "Propose workout session times for the next week.",
                    Parameters = JsonSerializer.SerializeToElement(new
                    {
                        type = "object",
                        properties = new
                        {
                            preferred_days = new { type = "array", items = new { type = "string" } },
                            blackout_times = new { type = "array", items = new { type = "string" } },
                            duration_minutes = new { type = "integer" },
                            timezone = new { type = "string" }
                        }
                    })
                }
            }
        };
    }
}

public class ChatRequestDto
{
    public string userId { get; set; } = string.Empty;
    public string message { get; set; } = string.Empty;
}

public class UserProfilesData
{
    public UserProfile[]? Profiles { get; set; }
}

public class UserProfile
{
    public string UserId { get; set; } = string.Empty;
    public string Goal { get; set; } = string.Empty;
    public string Experience { get; set; } = string.Empty;
    public string[] Equipment { get; set; } = Array.Empty<string>();
    public int TimeAvailableMinutes { get; set; }
    public string[] Constraints { get; set; } = Array.Empty<string>();
    public string Timezone { get; set; } = string.Empty;
    public UserPreferences? Preferences { get; set; }
}

public class UserPreferences
{
    public string[] WorkoutTimes { get; set; } = Array.Empty<string>();
    public string[] PreferredDays { get; set; } = Array.Empty<string>();
    public string[] DietaryRestrictions { get; set; } = Array.Empty<string>();
    public string FitnessLevel { get; set; } = string.Empty;
}
