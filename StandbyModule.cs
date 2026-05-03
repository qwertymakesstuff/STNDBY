namespace StandbyDesk;

public sealed class StandbyModule
{
    public string Type { get; set; } = "timeText";
    public string Title { get; set; } = "Time";
    public string? Value { get; set; }
    public string? Subtitle { get; set; }
    public string? Format { get; set; }
    public string? Artist { get; set; }
    public string? Album { get; set; }
    public string? AlbumCover { get; set; }
    public string? Url { get; set; }

    public static StandbyModule Temperature() => new()
    {
        Type = "temperature",
        Title = "Outside",
        Subtitle = "Local weather"
    };

    public static StandbyModule TimeText() => new()
    {
        Type = "timeText",
        Title = "Time",
        Format = "h:mm:ss tt",
        Subtitle = "Current time"
    };

    public static StandbyModule Message() => new()
    {
        Type = "message",
        Title = "Note",
        Value = "Make the room feel calm.",
        Subtitle = "Edit appsettings.json to change this"
    };

    public static StandbyModule Music() => new()
    {
        Type = "youtubeMusic",
        Title = "YouTube Music",
        Value = "Not connected",
        Artist = "Open YouTube Music or add a media-session integration",
        Album = "Playback details unavailable",
        Url = "https://music.youtube.com"
    };
}
