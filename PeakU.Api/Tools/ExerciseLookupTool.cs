using System.Text.Json;

namespace PeakU.Api.Tools;

public class ExerciseLookupTool
{
    private readonly ILogger<ExerciseLookupTool> _logger;
    private readonly IWebHostEnvironment _environment;

    public ExerciseLookupTool(ILogger<ExerciseLookupTool> logger, IWebHostEnvironment environment)
    {
        _logger = logger;
        _environment = environment;
    }

    public async Task<string> LookupExercisesAsync(ExerciseLookupRequest request)
    {
        try
        {
            // Load exercises from JSON file
            var exercisesPath = Path.Combine(_environment.ContentRootPath, "Data", "exercises.json");
            var exercisesJson = await File.ReadAllTextAsync(exercisesPath);
            var allExercises = JsonSerializer.Deserialize<ExerciseData[]>(exercisesJson);

            if (allExercises == null)
            {
                return JsonSerializer.Serialize(new { error = "No exercises found" });
            }

            // Filter exercises based on request criteria
            var filteredExercises = allExercises.Where(exercise =>
            {
                // Equipment filter
                if (request.Equipment.Length > 0 && !request.Equipment.Any(eq => exercise.Equipment.Contains(eq)))
                    return false;

                // Target muscle filter
                if (!string.IsNullOrEmpty(request.TargetMuscle) && 
                    !exercise.MuscleGroup.Contains(request.TargetMuscle.ToLower()))
                    return false;

                // Movement type filter
                if (!string.IsNullOrEmpty(request.MovementType) && 
                    !exercise.MovementType.Contains(request.MovementType.ToLower()))
                    return false;

                // Limitations filter (exclude exercises that might be problematic)
                if (request.Limitations.Length > 0)
                {
                    if (request.Limitations.Contains("knee_soreness") && 
                        (exercise.Name.ToLower().Contains("squat") || exercise.Name.ToLower().Contains("lunge")))
                        return false;
                    
                    if (request.Limitations.Contains("back_issues") && 
                        exercise.Name.ToLower().Contains("deadlift"))
                        return false;
                }

                return true;
            }).ToArray();

            var result = new
            {
                exercises = filteredExercises.Select(ex => new
                {
                    name = ex.Name,
                    muscle_group = ex.MuscleGroup,
                    equipment = ex.Equipment,
                    movement_type = ex.MovementType,
                    cues = ex.Cues,
                    regressions = ex.Regressions,
                    progressions = ex.Progressions,
                    common_mistakes = ex.CommonMistakes
                }).ToArray(),
                total_found = filteredExercises.Length,
                filters_applied = new
                {
                    target_muscle = request.TargetMuscle,
                    equipment = request.Equipment,
                    movement_type = request.MovementType,
                    limitations = request.Limitations
                }
            };

            return JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error looking up exercises");
            return JsonSerializer.Serialize(new { error = "Failed to lookup exercises" });
        }
    }
}

public class ExerciseLookupRequest
{
    public string? TargetMuscle { get; set; }
    public string[] Equipment { get; set; } = Array.Empty<string>();
    public string? MovementType { get; set; }
    public string[] Limitations { get; set; } = Array.Empty<string>();
}

public class ExerciseData
{
    public string Name { get; set; } = string.Empty;
    public string MuscleGroup { get; set; } = string.Empty;
    public string Equipment { get; set; } = string.Empty;
    public string MovementType { get; set; } = string.Empty;
    public string[] Cues { get; set; } = Array.Empty<string>();
    public string[] Regressions { get; set; } = Array.Empty<string>();
    public string[] Progressions { get; set; } = Array.Empty<string>();
    public string[] CommonMistakes { get; set; } = Array.Empty<string>();
}
