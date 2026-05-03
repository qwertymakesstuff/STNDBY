using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace StandbyDesk;

public sealed record WeatherSnapshot(string Temperature, string Location, string Source);

public sealed class WeatherService
{
    private static readonly HttpClient Client = new()
    {
        Timeout = TimeSpan.FromSeconds(10)
    };

    public async Task<WeatherSnapshot> GetLocalWeatherAsync(string temperatureUnit)
    {
        var location = await GetApproximateLocationAsync();
        var unit = temperatureUnit.Equals("celsius", StringComparison.OrdinalIgnoreCase) ? "celsius" : "fahrenheit";
        var url = string.Create(
            CultureInfo.InvariantCulture,
            $"https://api.open-meteo.com/v1/forecast?latitude={location.Latitude}&longitude={location.Longitude}&current=temperature_2m&temperature_unit={unit}");

        await using var weatherStream = await Client.GetStreamAsync(url);
        var weather = await JsonSerializer.DeserializeAsync<OpenMeteoResponse>(weatherStream, JsonOptions());
        var value = weather?.Current?.Temperature;
        var suffix = unit == "celsius" ? "C" : "F";

        if (value is null)
        {
            throw new InvalidOperationException("The weather service did not return a temperature.");
        }

        return new WeatherSnapshot($"{Math.Round(value.Value)} {suffix}", location.DisplayName, "Open-Meteo");
    }

    private static async Task<IpLocation> GetApproximateLocationAsync()
    {
        await using var locationStream = await Client.GetStreamAsync("http://ip-api.com/json/?fields=status,message,city,regionName,lat,lon");
        var location = await JsonSerializer.DeserializeAsync<IpLocationResponse>(locationStream, JsonOptions());

        if (location is null || !location.Status.Equals("success", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(location?.Message ?? "Could not detect location.");
        }

        return new IpLocation(location.Latitude, location.Longitude, $"{location.City}, {location.RegionName}".Trim(' ', ','));
    }

    private static JsonSerializerOptions JsonOptions() => new()
    {
        PropertyNameCaseInsensitive = true
    };

    private sealed record IpLocation(double Latitude, double Longitude, string DisplayName);

    private sealed class IpLocationResponse
    {
        public string Status { get; set; } = "";
        public string? Message { get; set; }
        public string City { get; set; } = "";
        public string RegionName { get; set; } = "";
        [JsonPropertyName("lat")]
        public double Latitude { get; set; }
        [JsonPropertyName("lon")]
        public double Longitude { get; set; }
    }

    private sealed class OpenMeteoResponse
    {
        public CurrentWeather? Current { get; set; }
    }

    private sealed class CurrentWeather
    {
        [JsonPropertyName("temperature_2m")]
        public double? Temperature { get; set; }
    }
}
