using System.Text.Json;

namespace HudaGoldenWind;

internal sealed class AppSettings
{
    public const int MaxDurationSeconds = 24 * 60 * 60; // Strictly capped at 24 hours (86,400s)
    public const int MinDurationSeconds = 1;

    public int DurationSeconds { get; set; } = 3600; // Default 1 hour
    public int Volume { get; set; } = 85;
    public double PlaybackRate { get; set; } = 1.0;
    public bool KeepAwake { get; set; } = true;
    public bool EffectsEnabled { get; set; } = true;
    public long LifetimeLoops { get; set; } = 0;
    public long LifetimeSeconds { get; set; } = 0;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    public void Clamp()
    {
        DurationSeconds = Math.Clamp(DurationSeconds, MinDurationSeconds, MaxDurationSeconds);
        Volume = Math.Clamp(Volume, 0, 100);
        PlaybackRate = PlaybackRate switch
        {
            0.5 or 0.75 or 1.0 or 1.25 or 1.5 or 2.0 => PlaybackRate,
            _ => 1.0
        };
        if (LifetimeLoops < 0) LifetimeLoops = 0;
        if (LifetimeSeconds < 0) LifetimeSeconds = 0;
    }

    public static AppSettings Load(string filePath)
    {
        try
        {
            if (File.Exists(filePath))
            {
                string json = File.ReadAllText(filePath);
                var loaded = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
                if (loaded is not null)
                {
                    loaded.Clamp();
                    return loaded;
                }
            }
        }
        catch
        {
            // Fall back to defaults if settings file is missing or unreadable.
        }

        return new AppSettings();
    }

    public void Save(string filePath)
    {
        try
        {
            Clamp();
            string? dir = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            string json = JsonSerializer.Serialize(this, JsonOptions);
            File.WriteAllText(filePath, json);
        }
        catch
        {
            // Ignore non-fatal settings write errors.
        }
    }
}
