using System.Net.Http;
using System.Text.Json;

namespace StandbyDesk;

public sealed record UpdateCheckResult(
    bool WasChecked,
    bool IsUpdateAvailable,
    string CurrentVersion,
    string? LatestVersion,
    string Message,
    string DownloadUrl);

public sealed class UpdateService
{
    private static readonly HttpClient Client = new()
    {
        Timeout = TimeSpan.FromSeconds(4)
    };

    public async Task<UpdateCheckResult> CheckAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await Client.GetAsync(AppVersion.VersionManifestUrl, cancellationToken);
            response.EnsureSuccessStatusCode();

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            var manifest = await JsonSerializer.DeserializeAsync<UpdateManifest>(stream, JsonOptions(), cancellationToken);
            var latestVersion = manifest?.Version?.Trim();

            if (string.IsNullOrWhiteSpace(latestVersion))
            {
                return CouldNotCheck("GitHub version info was empty.");
            }

            var updateAvailable = IsNewerVersion(latestVersion, AppVersion.Current);
            var message = updateAvailable
                ? $"Update available: v{latestVersion}"
                : "STNDBY is up to date";

            return new UpdateCheckResult(
                true,
                updateAvailable,
                AppVersion.Current,
                latestVersion,
                message,
                string.IsNullOrWhiteSpace(manifest?.DownloadUrl) ? AppVersion.ProjectUrl : manifest.DownloadUrl);
        }
        catch
        {
            return CouldNotCheck("Could not check GitHub for updates.");
        }
    }

    private static UpdateCheckResult CouldNotCheck(string message) =>
        new(false, false, AppVersion.Current, null, message, AppVersion.ProjectUrl);

    private static bool IsNewerVersion(string latestVersion, string currentVersion)
    {
        if (Version.TryParse(latestVersion, out var latest) &&
            Version.TryParse(currentVersion, out var current))
        {
            return latest > current;
        }

        return !string.Equals(latestVersion, currentVersion, StringComparison.OrdinalIgnoreCase);
    }

    private static JsonSerializerOptions JsonOptions() => new()
    {
        PropertyNameCaseInsensitive = true
    };

    private sealed class UpdateManifest
    {
        public string? Version { get; set; }
        public string? DownloadUrl { get; set; }
    }
}
