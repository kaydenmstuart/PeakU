using System.Text.Json;

namespace PeakU.Api.Tools;

public class NutritionTool
{
    private readonly ILogger<NutritionTool> _logger;
    private readonly IWebHostEnvironment _environment;

    public NutritionTool(ILogger<NutritionTool> logger, IWebHostEnvironment environment)
    {
        _logger = logger;
        _environment = environment;
    }

    public async Task<string> GetNutritionGuidanceAsync(NutritionRequest request)
    {
        try
        {
            // Load templates from JSON file
            var templatesPath = Path.Combine(_environment.ContentRootPath, "Data", "templates.json");
            var templatesJson = await File.ReadAllTextAsync(templatesPath);
            var templates = JsonSerializer.Deserialize<TemplatesData>(templatesJson);

            var meals = new List<object>();

            if (templates?.NutritionTemplates != null)
            {
                // Filter and select appropriate templates based on request
                var suitableTemplates = templates.NutritionTemplates.Where(template =>
                {
                    // Match calories (within 100 calories)
                    if (request.CaloriesTarget.HasValue && 
                        Math.Abs(template.Calories - request.CaloriesTarget.Value) > 100)
                        return false;

                    // Match prep time
                    if (!string.IsNullOrEmpty(request.TimeAvailable))
                    {
                        var requestedTime = request.TimeAvailable.Replace("min", "").Replace("+", "");
                        if (int.TryParse(requestedTime, out var time) && template.PrepTime != "5min" && time < 15)
                            return false;
                    }

                    return true;
                }).Take(3).ToArray();

                foreach (var template in suitableTemplates)
                {
                    meals.Add(new
                    {
                        name = template.Name,
                        calories = template.Calories,
                        macros = new 
                        { 
                            protein = template.Macros.Protein, 
                            carbs = template.Macros.Carbs, 
                            fat = template.Macros.Fat 
                        },
                        ingredients = template.Ingredients,
                        prep_time = template.PrepTime,
                        instructions = template.Instructions
                    });
                }
            }

            // Add some quick alternatives if we don't have enough templates
            if (meals.Count < 3)
            {
                meals.Add(new
                {
                    name = "Quick Protein Smoothie",
                    calories = 280,
                    macros = new { protein = 25, carbs = 20, fat = 8 },
                    ingredients = new[] { "1 scoop protein powder", "1 banana", "1 cup almond milk", "1 tbsp peanut butter" },
                    prep_time = "5min",
                    instructions = new[] { "Add all ingredients to blender", "Blend until smooth", "Add ice if desired" }
                });
            }

            var result = new
            {
                meals = meals.ToArray(),
                total_meals = meals.Count,
                target_calories = request.CaloriesTarget,
                macro_targets = request.MacroTargets,
                dietary_preference = request.DietPref,
                time_available = request.TimeAvailable,
                notes = "Adjust portion sizes based on your individual needs. Consult a nutritionist for personalized guidance."
            };

            return JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting nutrition guidance");
            return JsonSerializer.Serialize(new { error = "Failed to get nutrition guidance" });
        }
    }
}

public class NutritionRequest
{
    public int? CaloriesTarget { get; set; }
    public MacroTargets? MacroTargets { get; set; }
    public string? DietPref { get; set; }
    public string? TimeAvailable { get; set; }
}

public class MacroTargets
{
    public int Protein { get; set; }
    public int Carbs { get; set; }
    public int Fat { get; set; }
}
