using System.Text.Json;

namespace PeakU.Api.Tools;

public class ScheduleTool
{
    private readonly ILogger<ScheduleTool> _logger;
    private readonly IWebHostEnvironment _environment;

    public ScheduleTool(ILogger<ScheduleTool> logger, IWebHostEnvironment environment)
    {
        _logger = logger;
        _environment = environment;
    }

    public async Task<string> ProposeScheduleAsync(ScheduleRequest request)
    {
        try
        {
            // Load templates from JSON file
            var templatesPath = Path.Combine(_environment.ContentRootPath, "Data", "templates.json");
            var templatesJson = await File.ReadAllTextAsync(templatesPath);
            var templates = JsonSerializer.Deserialize<TemplatesData>(templatesJson);

            var timezone = string.IsNullOrEmpty(request.Timezone) ? "UTC" : request.Timezone;
            var now = DateTime.UtcNow;
            var sessions = new List<object>();

            // Try to find a matching template first
            ScheduleTemplate? matchingTemplate = null;
            if (templates?.ScheduleTemplates != null)
            {
                matchingTemplate = templates.ScheduleTemplates.FirstOrDefault(t => 
                    t.DaysPerWeek <= request.PreferredDays.Length &&
                    Math.Abs(t.DurationMinutes - request.DurationMinutes) <= 15);
            }

            if (matchingTemplate != null)
            {
                // Use template-based scheduling
                sessions = GenerateSessionsFromTemplate(matchingTemplate, request, now, timezone);
            }
            else
            {
                // Generate custom schedule
                sessions = GenerateCustomSchedule(request, now, timezone);
            }

            var result = new
            {
                proposed_sessions = sessions.ToArray(),
                total_sessions = sessions.Count,
                schedule_period = new
                {
                    start_date = now.ToString("yyyy-MM-dd"),
                    end_date = now.AddDays(7).ToString("yyyy-MM-dd")
                },
                preferences = new
                {
                    preferred_days = request.PreferredDays,
                    blackout_times = request.BlackoutTimes,
                    duration_minutes = request.DurationMinutes,
                    timezone = timezone
                },
                template_used = matchingTemplate?.Name ?? "custom"
            };

            return JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error proposing schedule");
            return JsonSerializer.Serialize(new { error = "Failed to propose schedule" });
        }
    }

    private List<object> GenerateSessionsFromTemplate(ScheduleTemplate template, ScheduleRequest request, DateTime now, string timezone)
    {
        var sessions = new List<object>();

        for (int i = 0; i < 7; i++)
        {
            var date = now.AddDays(i);
            var dayOfWeek = date.DayOfWeek.ToString().ToLower();

            // Check if this day matches template preferences
            if (template.PreferredDays.Any(d => 
                string.Equals(d, dayOfWeek, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(d, dayOfWeek.Substring(0, 3), StringComparison.OrdinalIgnoreCase)))
            {
                var timeSlot = template.TimeSlots.FirstOrDefault(ts => 
                    string.Equals(ts.Day, dayOfWeek, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(ts.Day, dayOfWeek.Substring(0, 3), StringComparison.OrdinalIgnoreCase));

                var sessionTime = timeSlot != null ? 
                    DateTime.Parse($"{date:yyyy-MM-dd} {timeSlot.Time}") :
                    new DateTime(date.Year, date.Month, date.Day, 18, 0, 0);

                sessions.Add(new
                {
                    date = date.ToString("yyyy-MM-dd"),
                    time = sessionTime.ToString("yyyy-MM-ddTHH:mm:ssZ"),
                    duration_minutes = request.DurationMinutes,
                    day_of_week = dayOfWeek,
                    timezone = timezone,
                    workout_type = timeSlot?.WorkoutType ?? "general"
                });
            }
        }

        return sessions;
    }

    private List<object> GenerateCustomSchedule(ScheduleRequest request, DateTime now, string timezone)
    {
        var sessions = new List<object>();

        // Generate sessions for the next 7 days
        for (int i = 0; i < 7; i++)
        {
            var date = now.AddDays(i);
            var dayOfWeek = date.DayOfWeek.ToString().ToLower();

            // Check if this day is in preferred days
            if (request.PreferredDays.Any(d => 
                string.Equals(d, dayOfWeek, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(d, dayOfWeek.Substring(0, 3), StringComparison.OrdinalIgnoreCase)))
            {
                // Generate a time slot (default to 6 PM if no specific preference)
                var sessionTime = new DateTime(date.Year, date.Month, date.Day, 18, 0, 0, DateTimeKind.Utc);
                
                // Check against blackout times (simplified check)
                var timeString = sessionTime.ToString("HH:mm");
                if (!request.BlackoutTimes.Any(bt => timeString.Contains(bt)))
                {
                    sessions.Add(new
                    {
                        date = date.ToString("yyyy-MM-dd"),
                        time = sessionTime.ToString("yyyy-MM-ddTHH:mm:ssZ"),
                        duration_minutes = request.DurationMinutes,
                        day_of_week = dayOfWeek,
                        timezone = timezone
                    });
                }
            }
        }

        return sessions;
    }
}

public class ScheduleRequest
{
    public string[] PreferredDays { get; set; } = Array.Empty<string>();
    public string[] BlackoutTimes { get; set; } = Array.Empty<string>();
    public int DurationMinutes { get; set; }
    public string? Timezone { get; set; }
}
