using System.IO;
using Windows.Media.Control;
using Windows.Media.Playback;
using Windows.Storage.Streams;

namespace StandbyDesk;

public sealed record MusicSnapshot(
    bool IsConnected,
    bool IsPlaying,
    string Title,
    string Artist,
    string Album,
    byte[]? AlbumArt,
    string SourceApp);

public sealed class MediaSessionService
{
    private GlobalSystemMediaTransportControlsSessionManager? _manager;
    private GlobalSystemMediaTransportControlsSession? _session;

    public async Task<MusicSnapshot> GetCurrentAsync()
    {
        _manager ??= await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
        _session = PickBestSession(_manager);

        if (_session is null)
        {
            return Disconnected();
        }

        var playback = _session.GetPlaybackInfo();
        var properties = await _session.TryGetMediaPropertiesAsync();
        var title = string.IsNullOrWhiteSpace(properties.Title) ? "Unknown track" : properties.Title;
        var artist = string.IsNullOrWhiteSpace(properties.Artist) ? "Unknown artist" : properties.Artist;
        var album = string.IsNullOrWhiteSpace(properties.AlbumTitle) ? "YouTube Music" : properties.AlbumTitle;

        return new MusicSnapshot(
            true,
            playback.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing,
            title,
            artist,
            album,
            await ReadThumbnailAsync(properties.Thumbnail),
            _session.SourceAppUserModelId);
    }

    public async Task TogglePlayPauseAsync()
    {
        if (await EnsureSessionAsync())
        {
            await _session!.TryTogglePlayPauseAsync();
        }
    }

    public async Task PreviousAsync()
    {
        if (await EnsureSessionAsync())
        {
            await _session!.TrySkipPreviousAsync();
        }
    }

    public async Task NextAsync()
    {
        if (await EnsureSessionAsync())
        {
            await _session!.TrySkipNextAsync();
        }
    }

    private async Task<bool> EnsureSessionAsync()
    {
        _manager ??= await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
        _session = PickBestSession(_manager);
        return _session is not null;
    }

    private static GlobalSystemMediaTransportControlsSession? PickBestSession(GlobalSystemMediaTransportControlsSessionManager manager)
    {
        var current = manager.GetCurrentSession();
        if (current is not null)
        {
            return current;
        }

        return manager
            .GetSessions()
            .OrderByDescending(session => IsLikelyYouTubeMusic(session.SourceAppUserModelId))
            .ThenByDescending(session => session.GetPlaybackInfo().PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing)
            .FirstOrDefault();
    }

    private static bool IsLikelyYouTubeMusic(string sourceAppUserModelId)
    {
        var id = sourceAppUserModelId.ToLowerInvariant();
        return id.Contains("youtube") || id.Contains("chrome") || id.Contains("edge");
    }

    private static async Task<byte[]?> ReadThumbnailAsync(IRandomAccessStreamReference? thumbnail)
    {
        if (thumbnail is null)
        {
            return null;
        }

        try
        {
            using var stream = await thumbnail.OpenReadAsync();
            using var reader = new DataReader(stream);
            await reader.LoadAsync((uint)stream.Size);
            var bytes = new byte[stream.Size];
            reader.ReadBytes(bytes);
            return bytes;
        }
        catch
        {
            return null;
        }
    }

    private static MusicSnapshot Disconnected() => new(
        false,
        false,
        "Not connected",
        "Play something in YouTube Music",
        "Waiting for Windows media-session metadata",
        null,
        "No active media session");
}
