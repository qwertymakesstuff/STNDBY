using System.IO;
using System.Text.Json;

namespace StandbyDesk;

public sealed class AppSettings
{
    private const string FileName = "appsettings.json";

    public string ThemeFile { get; set; } = "themes/default.json";
    public string ClockFormat { get; set; } = "h:mm";
    public string DateFormat { get; set; } = "dddd, MMMM d";
    public string TextTimeFormat { get; set; } = "h:mm:ss tt";
    public string DefaultTemperature { get; set; } = "Loading";
    public string DefaultTemperatureLabel { get; set; } = "Outside temperature";
    public string TemperatureUnit { get; set; } = "fahrenheit";
    public int StartModuleIndex { get; set; }
    public bool ShowHotkeys { get; set; } = true;
    public bool AutoStartOnSystemStart { get; set; }
    public bool StartFullscreen { get; set; }
    public List<StandbyModule> Modules { get; set; } =
    [
        StandbyModule.Temperature(),
        StandbyModule.TimeText(),
        StandbyModule.Message(),
        StandbyModule.Music()
    ];

    public static AppSettings Load()
    {
        EnsureSampleFileExists();

        try
        {
            var json = File.ReadAllText(FileName);
            return JsonSerializer.Deserialize<AppSettings>(json, JsonOptions()) ?? new AppSettings();
        }
        catch
        {
            return new AppSettings();
        }
    }

    public void Save()
    {
        var json = JsonSerializer.Serialize(this, JsonOptions());
        File.WriteAllText(FileName, json);
    }

    private static void EnsureSampleFileExists()
    {
        if (File.Exists(FileName))
        {
            return;
        }

        var json = JsonSerializer.Serialize(new AppSettings(), JsonOptions());
        File.WriteAllText(FileName, json);
    }

    private static JsonSerializerOptions JsonOptions() => new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };
}
