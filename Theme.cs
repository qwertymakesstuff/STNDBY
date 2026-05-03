using System.IO;
using System.Text.Json;

namespace StandbyDesk;

public sealed class Theme
{
    public static Theme Default => new();

    public string Name { get; set; } = "Default Night";
    public string Background { get; set; } = "#08090D";
    public string PanelBackground { get; set; } = "#151821";
    public string PanelBorder { get; set; } = "#2A3040";
    public string Divider { get; set; } = "#3D465C";
    public string Text { get; set; } = "#F7F1E8";
    public string MutedText { get; set; } = "#A8AFBD";
    public string Accent { get; set; } = "#7DD3FC";
    public string FontFamily { get; set; } = "Bahnschrift";
    public string ClockFaceBackground { get; set; } = "#10131A";
    public string ClockFaceBorder { get; set; } = "#354052";
    public string ClockNumberColor { get; set; } = "#F7F1E8";
    public string ClockTickColor { get; set; } = "#8E98AA";
    public string ClockHourHandColor { get; set; } = "#F7F1E8";
    public string ClockMinuteHandColor { get; set; } = "#F7F1E8";
    public string ClockSecondHandColor { get; set; } = "#7DD3FC";
    public string ClockCenterPinColor { get; set; } = "#7DD3FC";
    public string ClockNumberFontFamily { get; set; } = "Segoe UI Variable Display";
    public string MusicCardBackground { get; set; } = "#1B202B";
    public string MusicControlBackground { get; set; } = "#263042";
    public string ModuleBackgroundImage { get; set; } = "";
    public double ModuleBackgroundImageOpacity { get; set; } = 0.28;
    public string ModuleFrostColor { get; set; } = "#D8F3FF";
    public double ModuleFrostOpacity { get; set; } = 0.08;
    public double ClockFontSize { get; set; } = 132;
    public double DateFontSize { get; set; } = 28;
    public double CaptionFontSize { get; set; } = 18;
    public double ModuleTitleFontSize { get; set; } = 26;
    public double ModuleIndexFontSize { get; set; } = 18;
    public double ModuleValueFontSize { get; set; } = 108;
    public double ModuleMessageFontSize { get; set; } = 56;
    public double ModuleSubtitleFontSize { get; set; } = 24;
    public double HintFontSize { get; set; } = 15;

    public static Theme Load(string path)
    {
        EnsureDefaultThemesExist();

        try
        {
            var json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<Theme>(json, JsonOptions()) ?? Default;
        }
        catch
        {
            return Default;
        }
    }

    private static void EnsureDefaultThemesExist()
    {
        Directory.CreateDirectory("themes");
        WriteThemeIfMissing("themes/default.json", Default);
        WriteThemeIfMissing("themes/sunrise.json", new Theme
        {
            Name = "Sunrise",
            Background = "#101015",
            PanelBackground = "#211B22",
            PanelBorder = "#5A3A43",
            Divider = "#8B5E5F",
            Text = "#FFF6EB",
            MutedText = "#D6B7A3",
            Accent = "#F9A03F"
        });
        WriteThemeIfMissing("themes/focus.json", new Theme
        {
            Name = "Focus",
            Background = "#07110E",
            PanelBackground = "#10211C",
            PanelBorder = "#265346",
            Divider = "#4D7C68",
            Text = "#EFFAF4",
            MutedText = "#9FC8BA",
            Accent = "#A7F3D0"
        });
        WriteThemeIfMissing("themes/arctic.json", new Theme
        {
            Name = "Arctic Glass",
            Background = "#061018",
            PanelBackground = "#101C28",
            PanelBorder = "#29485D",
            Divider = "#41687C",
            Text = "#F3FAFF",
            MutedText = "#A7C5D7",
            Accent = "#9EE7FF",
            ClockFaceBackground = "#08131C",
            ClockFaceBorder = "#4B7890",
            ClockNumberColor = "#F3FAFF",
            ClockTickColor = "#83AFC6",
            ClockHourHandColor = "#F3FAFF",
            ClockMinuteHandColor = "#D7F5FF",
            ClockSecondHandColor = "#8BE9FF",
            ClockCenterPinColor = "#8BE9FF",
            MusicCardBackground = "#172435",
            MusicControlBackground = "#22364A",
            ModuleFrostColor = "#D8F3FF",
            ModuleFrostOpacity = 0.12
        });
        WriteThemeIfMissing("themes/rose-neon.json", new Theme
        {
            Name = "Rose Neon",
            Background = "#0E0811",
            PanelBackground = "#1A1020",
            PanelBorder = "#4B254B",
            Divider = "#7A3972",
            Text = "#FFF4FA",
            MutedText = "#D7A9C7",
            Accent = "#FF5DAE",
            ClockFaceBackground = "#150A19",
            ClockFaceBorder = "#743463",
            ClockNumberColor = "#FFF4FA",
            ClockTickColor = "#B56A9C",
            ClockHourHandColor = "#FFF4FA",
            ClockMinuteHandColor = "#FFD0E8",
            ClockSecondHandColor = "#FF5DAE",
            ClockCenterPinColor = "#FF5DAE",
            MusicCardBackground = "#211529",
            MusicControlBackground = "#3C2448",
            ModuleFrostColor = "#FFD3EA",
            ModuleFrostOpacity = 0.09
        });
        WriteThemeIfMissing("themes/ember.json", new Theme
        {
            Name = "Ember",
            Background = "#0D0B08",
            PanelBackground = "#17130F",
            PanelBorder = "#46372A",
            Divider = "#6E563D",
            Text = "#FFF7ED",
            MutedText = "#D0B79B",
            Accent = "#FFB86B",
            ClockFaceBackground = "#120F0B",
            ClockFaceBorder = "#6D5035",
            ClockNumberColor = "#FFF7ED",
            ClockTickColor = "#A9855F",
            ClockHourHandColor = "#FFF7ED",
            ClockMinuteHandColor = "#FFE6C7",
            ClockSecondHandColor = "#FFB86B",
            ClockCenterPinColor = "#FFB86B",
            MusicCardBackground = "#211912",
            MusicControlBackground = "#3B2A1E",
            ModuleFrostColor = "#FFE1B8",
            ModuleFrostOpacity = 0.07
        });
        WriteThemeIfMissing("themes/mono-lux.json", new Theme
        {
            Name = "Mono Lux",
            Background = "#07080A",
            PanelBackground = "#121417",
            PanelBorder = "#30343A",
            Divider = "#4B525C",
            Text = "#F8F8F2",
            MutedText = "#AEB5BF",
            Accent = "#E5E7EB",
            ClockFaceBackground = "#090B0F",
            ClockFaceBorder = "#444B55",
            ClockNumberColor = "#F8F8F2",
            ClockTickColor = "#8B929D",
            ClockHourHandColor = "#F8F8F2",
            ClockMinuteHandColor = "#F8F8F2",
            ClockSecondHandColor = "#D1D5DB",
            ClockCenterPinColor = "#D1D5DB",
            MusicCardBackground = "#191C21",
            MusicControlBackground = "#292E36",
            ModuleFrostColor = "#FFFFFF",
            ModuleFrostOpacity = 0.05
        });
    }

    private static void WriteThemeIfMissing(string path, Theme theme)
    {
        if (File.Exists(path))
        {
            return;
        }

        var json = JsonSerializer.Serialize(theme, JsonOptions());
        File.WriteAllText(path, json);
    }

    private static JsonSerializerOptions JsonOptions() => new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };
}
