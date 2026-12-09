using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using Verger.Core.Localization;
using Verger.Core.MenuBar;

namespace Verger.Core.Widgets;

public sealed record HourlyForecast(string Hour, int Temperature);

public sealed record WeatherReport(string City, int Temperature, int WeatherCode, int Max, int Min, IReadOnlyList<HourlyForecast> Hours)
{
    public string Description => WeatherCodes.Description(WeatherCode);
    public string Glyph => WeatherCodes.Glyph(WeatherCode);
    public string MaxMin => Strings.Format("Weather.MaxMin", Max, Min);
}

public sealed record GeoLocation(string Name, double Latitude, double Longitude);

/// <summary>Codes météo WMO d'Open-Meteo → texte français et pictogramme.</summary>
public static class WeatherCodes
{
    public static string Description(int code) => Strings.Get(code switch
    {
        0 => "Weather.Clear",
        1 or 2 => "Weather.PartlyCloudy",
        3 => "Weather.Cloudy",
        45 or 48 => "Weather.Fog",
        >= 51 and <= 57 => "Weather.Drizzle",
        >= 61 and <= 67 or >= 80 and <= 82 => "Weather.Rain",
        >= 71 and <= 77 or 85 or 86 => "Weather.Snow",
        >= 95 => "Weather.Storm",
        _ => "Weather.Cloudy",
    });

    public static string Glyph(int code) => code switch
    {
        0 => Glyphs.Sun,
        1 or 2 or 3 => Glyphs.Cloud,
        45 or 48 => Glyphs.Fog,
        >= 51 and <= 67 or >= 80 and <= 82 => Glyphs.Rain,
        >= 71 and <= 77 or 85 or 86 => Glyphs.Snow,
        >= 95 => Glyphs.Storm,
        _ => Glyphs.Cloud,
    };
}

/// <summary>
/// WG-03 : météo de la ville choisie via Open-Meteo, gratuit et sans clé. C'est le seul appel réseau de
/// Verger (NF-06) : aucune donnée personnelle n'est envoyée, seulement le nom de la ville ou ses coordonnées.
/// </summary>
public sealed class WeatherClient(HttpClient http)
{
    public const string GeocodingHost = "geocoding-api.open-meteo.com";
    public const string ForecastHost = "api.open-meteo.com";
    public static readonly TimeSpan RefreshInterval = TimeSpan.FromMinutes(30);

    public static Uri GeocodingUri(string city) =>
        new($"https://{GeocodingHost}/v1/search?name={Uri.EscapeDataString(city.Trim())}&count=1&language=fr&format=json");

    public static Uri ForecastUri(double latitude, double longitude) =>
        new(string.Create(CultureInfo.InvariantCulture,
            $"https://{ForecastHost}/v1/forecast?latitude={latitude:0.####}&longitude={longitude:0.####}&current=temperature_2m,weather_code&hourly=temperature_2m&daily=temperature_2m_max,temperature_2m_min&timezone=auto&forecast_days=2"));

    public async Task<GeoLocation?> FindCityAsync(string city, CancellationToken cancel = default)
    {
        if (string.IsNullOrWhiteSpace(city)) return null;
        using var doc = JsonDocument.Parse(await http.GetStringAsync(GeocodingUri(city), cancel));
        if (!doc.RootElement.TryGetProperty("results", out var results) || results.GetArrayLength() == 0) return null;
        var r = results[0];
        return new GeoLocation(r.GetProperty("name").GetString() ?? city, r.GetProperty("latitude").GetDouble(), r.GetProperty("longitude").GetDouble());
    }

    public async Task<WeatherReport> ForecastAsync(string city, double latitude, double longitude, CancellationToken cancel = default) =>
        Parse(city, await http.GetStringAsync(ForecastUri(latitude, longitude), cancel));

    /// <summary>Lit la réponse : température actuelle, max/min du jour, et les quatre heures suivantes.</summary>
    public static WeatherReport Parse(string city, string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var current = root.GetProperty("current");
        var now = DateTime.Parse(current.GetProperty("time").GetString()!, CultureInfo.InvariantCulture);
        var daily = root.GetProperty("daily");
        var hourly = root.GetProperty("hourly");
        var times = hourly.GetProperty("time").EnumerateArray().Select(t => DateTime.Parse(t.GetString()!, CultureInfo.InvariantCulture)).ToList();
        var temps = hourly.GetProperty("temperature_2m").EnumerateArray().Select(t => t.GetDouble()).ToList();
        var hours = times.Select((t, i) => (Time: t, Temp: temps[i]))
            .Where(h => h.Time > now)
            .Take(4)
            .Select(h => new HourlyForecast($"{h.Time.Hour}h", (int)Math.Round(h.Temp)))
            .ToList();
        return new WeatherReport(city,
            (int)Math.Round(current.GetProperty("temperature_2m").GetDouble()),
            current.GetProperty("weather_code").GetInt32(),
            (int)Math.Round(daily.GetProperty("temperature_2m_max")[0].GetDouble()),
            (int)Math.Round(daily.GetProperty("temperature_2m_min")[0].GetDouble()),
            hours);
    }
}
