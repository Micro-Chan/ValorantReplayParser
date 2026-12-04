using System.Text.Json;

namespace CliReader.Viewer;

/// <summary>
/// Fetches the agents' in-game minimap icons (64×64 PNG) from the public valorant-api.com agent list once and caches
/// them (list and PNGs) in a local folder. Sends no replay or player data.
/// </summary>
internal static class AgentIcons
{
    private const string AgentsUrl = "https://valorant-api.com/v1/agents?isPlayableCharacter=true";

    /// <summary>
    /// A PNG data URI per agent display name in <paramref name="agents"/> (as <see cref="Replay.Valorant.ValorantAgentNames"/>
    /// names them); agents without an icon, or every agent when offline, are left out.
    /// </summary>
    public static Dictionary<string, string> Find(IEnumerable<string> agents, string cacheFolder)
    {
        var icons = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            Directory.CreateDirectory(cacheFolder);
            var listPath = Path.Combine(cacheFolder, "agents.json");
            if (!File.Exists(listPath))
            {
                File.WriteAllText(listPath, Get(AgentsUrl, http => http.GetStringAsync(AgentsUrl)));
            }

            using var list = JsonDocument.Parse(File.ReadAllText(listPath));
            var urls = list.RootElement.GetProperty("data").EnumerateArray()
                .Where(a => a.GetProperty("minimapPortrait").ValueKind == JsonValueKind.String)
                .ToDictionary(a => Key(a.GetProperty("displayName").GetString()), a => a.GetProperty("minimapPortrait").GetString()!);
            foreach (var agent in agents.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (!urls.TryGetValue(Key(agent), out var url))
                {
                    continue;
                }

                var file = Path.Combine(cacheFolder, Key(agent) + ".png");
                if (!File.Exists(file))
                {
                    File.WriteAllBytes(file, Get(url, http => http.GetByteArrayAsync(url)));
                }

                icons[agent] = "data:image/png;base64," + Convert.ToBase64String(File.ReadAllBytes(file));
            }
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException or JsonException or TaskCanceledException or KeyNotFoundException or ArgumentException)
        {
            Console.Error.WriteLine($"Agent icons unavailable ({exception.Message}); the viewer will draw initials.");
        }

        return icons;
    }

    /// <summary>Letters only, lower case: "KAY/O" and "Kayo" match.</summary>
    private static string Key(string? name) => new((name ?? "").Where(char.IsLetter).Select(char.ToLowerInvariant).ToArray());

    private static T Get<T>(string url, Func<HttpClient, Task<T>> fetch)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("ValorantReplayParser-Viewer/1.0");
        Console.Error.WriteLine($"Downloading {url}");
        return fetch(http).GetAwaiter().GetResult();
    }
}
