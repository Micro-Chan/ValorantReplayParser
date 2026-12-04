using System.Text.Json;

namespace CliReader.Viewer;

/// <summary>A map's minimap image and the transform from world to image (0–1) coordinates, from valorant-api.com.</summary>
/// <param name="Name">Display name, e.g. Bind.</param>
/// <param name="ImageDataUri">The minimap as a PNG data URI, or null when it could not be fetched.</param>
/// <param name="XMultiplier">Image x = (world y × XMultiplier + XScalarToAdd).</param>
/// <param name="YMultiplier">Image y = (world x × YMultiplier + YScalarToAdd).</param>
/// <param name="XScalarToAdd">See <paramref name="XMultiplier"/>.</param>
/// <param name="YScalarToAdd">See <paramref name="YMultiplier"/>.</param>
internal sealed record Minimap(string Name, string? ImageDataUri, double XMultiplier, double YMultiplier, double XScalarToAdd, double YScalarToAdd);

/// <summary>
/// Fetches minimaps from the public valorant-api.com map list once and caches them (list and PNGs) in a local folder.
/// Sends no replay or player data.
/// </summary>
internal static class Minimaps
{
    private const string MapsUrl = "https://valorant-api.com/v1/maps";

    public static string DefaultCacheFolder() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ValorantReplayParser", "minimaps");

    /// <summary>The minimap for a level path such as <c>/Game/Maps/Duality/Duality</c>; null when unknown or offline.</summary>
    public static Minimap? Find(string? levelPath, string cacheFolder)
    {
        if (string.IsNullOrEmpty(levelPath))
        {
            return null;
        }

        try
        {
            Directory.CreateDirectory(cacheFolder);
            var listPath = Path.Combine(cacheFolder, "maps.json");
            if (!File.Exists(listPath))
            {
                File.WriteAllText(listPath, Get(MapsUrl, http => http.GetStringAsync(MapsUrl)));
            }

            using var list = JsonDocument.Parse(File.ReadAllText(listPath));
            foreach (var map in list.RootElement.GetProperty("data").EnumerateArray())
            {
                if (!string.Equals(map.GetProperty("mapUrl").GetString(), levelPath, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var name = map.GetProperty("displayName").GetString() ?? "?";
                string? image = null;
                if (map.GetProperty("displayIcon").GetString() is { } iconUrl)
                {
                    var file = Path.Combine(cacheFolder, levelPath.Split('/')[^1] + ".png");
                    if (!File.Exists(file))
                    {
                        File.WriteAllBytes(file, Get(iconUrl, http => http.GetByteArrayAsync(iconUrl)));
                    }

                    image = "data:image/png;base64," + Convert.ToBase64String(File.ReadAllBytes(file));
                }

                return new Minimap(name, image,
                    map.GetProperty("xMultiplier").GetDouble(), map.GetProperty("yMultiplier").GetDouble(),
                    map.GetProperty("xScalarToAdd").GetDouble(), map.GetProperty("yScalarToAdd").GetDouble());
            }
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException or JsonException or TaskCanceledException or KeyNotFoundException)
        {
            Console.Error.WriteLine($"Minimap unavailable ({exception.Message}); the viewer will draw without it.");
        }

        return null;
    }

    private static T Get<T>(string url, Func<HttpClient, Task<T>> fetch)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("ValorantReplayParser-Viewer/1.0");
        Console.Error.WriteLine($"Downloading {url}");
        return fetch(http).GetAwaiter().GetResult();
    }
}
