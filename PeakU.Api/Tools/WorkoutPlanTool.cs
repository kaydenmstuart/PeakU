using System.Text.Json;

namespace PeakU.Api.Tools;

public class WorkoutPlanTool
{
    private readonly ILogger<WorkoutPlanTool> _logger;
    private readonly IWebHostEnvironment _environment;

    public WorkoutPlanTool(ILogger<WorkoutPlanTool> logger, IWebHostEnvironment environment)
    {
        _logger = logger;
        _environment = environment;
    }

    public async Task<string> GenerateWorkoutPlanAsync(WorkoutPlanRequest request)
    {
        try
        {
            // Load templates from JSON file
            var templatesPath = Path.Combine(_environment.ContentRootPath, "Data", "templates.json");
            var templatesJson = await File.ReadAllTextAsync(templatesPath);
            var templates = JsonSerializer.Deserialize<TemplatesData>(templatesJson);

            // Find matching template or create custom plan
            var matchingTemplate = templates?.WorkoutTemplates?.FirstOrDefault(t => 
                t.Goal == request.Goal && 
                t.Equipment.Any(e => request.Equipment.Contains(e)) &&
                Math.Abs(t.DurationMinutes - request.SessionMinutes) <= 10);

            if (matchingTemplate != null)
            {
                return await GenerateFromTemplateAsync(matchingTemplate, request);
            }
            else
            {
                return await GenerateCustomPlanAsync(request);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating workout plan");
            return await GenerateCustomPlanAsync(request);
        }
    }

    private async Task<string> GenerateFromTemplateAsync(WorkoutTemplate template, WorkoutPlanRequest request)
    {
        await Task.Delay(50); // Simulate processing

        var plan = new
        {
            week_plan = new
            {
                goal = request.Goal,
                days_per_week = request.DaysPerWeek,
                session_minutes = request.SessionMinutes,
                equipment = request.Equipment,
                experience = request.Experience,
                constraints = request.Constraints,
                daily_plans = GenerateDailyPlansFromTemplate(template, request)
            },
            notes = GenerateNotes(request),
            alternatives = GenerateAlternatives(request)
        };

        return JsonSerializer.Serialize(plan, new JsonSerializerOptions { WriteIndented = true });
    }

    private async Task<string> GenerateCustomPlanAsync(WorkoutPlanRequest request)
    {
        await Task.Delay(100); // Simulate processing

        var plan = new
        {
            week_plan = new
            {
                goal = request.Goal,
                days_per_week = request.DaysPerWeek,
                session_minutes = request.SessionMinutes,
                equipment = request.Equipment,
                experience = request.Experience,
                constraints = request.Constraints,
                daily_plans = GenerateDailyPlans(request)
            },
            notes = GenerateNotes(request),
            alternatives = GenerateAlternatives(request)
        };

        return JsonSerializer.Serialize(plan, new JsonSerializerOptions { WriteIndented = true });
    }

    private object[] GenerateDailyPlans(WorkoutPlanRequest request)
    {
        var plans = new List<object>();
        var days = Math.Min(request.DaysPerWeek, 3); // Cap at 3 for simplicity

        for (int i = 0; i < days; i++)
        {
            var dayPlan = new
            {
                day = i + 1,
                warmup = new { duration_minutes = 5, exercises = new[] { "Arm circles", "Leg swings", "Light cardio" } },
                main_workout = GenerateMainWorkout(request),
                cooldown = new { duration_minutes = 5, exercises = new[] { "Static stretching", "Deep breathing" } },
                total_time_minutes = request.SessionMinutes
            };
            plans.Add(dayPlan);
        }

        return plans.ToArray();
    }

    private object GenerateMainWorkout(WorkoutPlanRequest request)
    {
        var exercises = new List<object>();

        if (request.Goal == "strength" && request.Equipment.Contains("resistance_bands"))
        {
            exercises.AddRange(new[]
            {
                new { name = "Band Squats", sets = 3, reps = "12-15", rest_seconds = 60, rpe = 7 },
                new { name = "Band Rows", sets = 3, reps = "10-12", rest_seconds = 60, rpe = 7 },
                new { name = "Band Chest Press", sets = 3, reps = "10-12", rest_seconds = 60, rpe = 7 },
                new { name = "Band Deadlifts", sets = 3, reps = "8-10", rest_seconds = 90, rpe = 8 }
            });
        }
        else
        {
            // Generic bodyweight workout
            exercises.AddRange(new[]
            {
                new { name = "Push-ups", sets = 3, reps = "8-12", rest_seconds = 60, rpe = 7 },
                new { name = "Bodyweight Squats", sets = 3, reps = "12-15", rest_seconds = 60, rpe = 6 },
                new { name = "Plank", sets = 3, reps = "30-45 seconds", rest_seconds = 60, rpe = 7 }
            });
        }

        return new { exercises = exercises.ToArray() };
    }

    private object[] GenerateDailyPlansFromTemplate(WorkoutTemplate template, WorkoutPlanRequest request)
    {
        var plans = new List<object>();
        var days = Math.Min(request.DaysPerWeek, template.Exercises.Length);

        for (int i = 0; i < days; i++)
        {
            var dayPlan = new
            {
                day = i + 1,
                warmup = new { duration_minutes = 5, exercises = new[] { "Arm circles", "Leg swings", "Light cardio" } },
                main_workout = new { exercises = template.Exercises.Select(ex => new
                {
                    name = ex.Name,
                    sets = ex.Sets,
                    reps = ex.Reps,
                    rest_seconds = ex.RestSeconds,
                    rpe = ex.Rpe
                }).ToArray() },
                cooldown = new { duration_minutes = 5, exercises = new[] { "Static stretching", "Deep breathing" } },
                total_time_minutes = request.SessionMinutes
            };
            plans.Add(dayPlan);
        }

        return plans.ToArray();
    }

    private string GenerateNotes(WorkoutPlanRequest request)
    {
        var notes = new List<string>
        {
            "Start with lighter weights and focus on form. Increase intensity gradually.",
            "If you experience pain, stop and consult a professional."
        };

        if (request.Constraints.Contains("knee_soreness"))
        {
            notes.Add("Be extra cautious with knee-intensive movements. Consider regressions if needed.");
        }

        if (request.Experience == "beginner")
        {
            notes.Add("Focus on learning proper form before increasing intensity.");
        }

        return string.Join(" ", notes);
    }

    private string[] GenerateAlternatives(WorkoutPlanRequest request)
    {
        var alternatives = new List<string>();

        if (request.Constraints.Contains("knee_soreness"))
        {
            alternatives.Add("If knee soreness persists, replace squats with seated leg presses or wall sits");
        }

        if (request.Constraints.Contains("back_issues"))
        {
            alternatives.Add("For back issues, avoid heavy deadlifts and consider lighter alternatives");
        }

        if (request.Equipment.Contains("resistance_bands") && request.Goal == "strength")
        {
            alternatives.Add("If bands feel too easy, try single-arm variations or increase tension");
        }

        return alternatives.ToArray();
    }
}

public class WorkoutPlanRequest
{
    public string Goal { get; set; } = string.Empty;
    public int DaysPerWeek { get; set; }
    public int SessionMinutes { get; set; }
    public string[] Equipment { get; set; } = Array.Empty<string>();
    public string Experience { get; set; } = string.Empty;
    public string[] Constraints { get; set; } = Array.Empty<string>();
}

public class TemplatesData
{
    public WorkoutTemplate[]? WorkoutTemplates { get; set; }
    public NutritionTemplate[]? NutritionTemplates { get; set; }
    public ScheduleTemplate[]? ScheduleTemplates { get; set; }
}

public class WorkoutTemplate
{
    public string Name { get; set; } = string.Empty;
    public string Goal { get; set; } = string.Empty;
    public string[] Equipment { get; set; } = Array.Empty<string>();
    public int DurationMinutes { get; set; }
    public string ExperienceLevel { get; set; } = string.Empty;
    public ExerciseTemplate[] Exercises { get; set; } = Array.Empty<ExerciseTemplate>();
}

public class ExerciseTemplate
{
    public string Name { get; set; } = string.Empty;
    public int Sets { get; set; }
    public string Reps { get; set; } = string.Empty;
    public int RestSeconds { get; set; }
    public int Rpe { get; set; }
}

public class NutritionTemplate
{
    public string Name { get; set; } = string.Empty;
    public int Calories { get; set; }
    public MacroTargets Macros { get; set; } = new();
    public string PrepTime { get; set; } = string.Empty;
    public string[] Ingredients { get; set; } = Array.Empty<string>();
    public string[] Instructions { get; set; } = Array.Empty<string>();
}

public class ScheduleTemplate
{
    public string Name { get; set; } = string.Empty;
    public int DaysPerWeek { get; set; }
    public string[] PreferredDays { get; set; } = Array.Empty<string>();
    public int DurationMinutes { get; set; }
    public TimeSlot[] TimeSlots { get; set; } = Array.Empty<TimeSlot>();
}

public class TimeSlot
{
    public string Day { get; set; } = string.Empty;
    public string Time { get; set; } = string.Empty;
    public string WorkoutType { get; set; } = string.Empty;
}
