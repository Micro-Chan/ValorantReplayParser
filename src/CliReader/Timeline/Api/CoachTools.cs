using System.Text.Json;

namespace CliReader.Timeline;

internal static class CoachTools
{
    private sealed record Tool(string Name, string Description, string Required = "", string Optional = "")
    {
        internal string[] Keys => (Required + " " + Optional).Split(' ', StringSplitOptions.RemoveEmptyEntries);
    }

    private const string Page = "cursor limit";
    private static readonly Tool[] Tools =
    [
        new("actions", "All players, counts from focus side, trades within three seconds and individual damage events.", "round player", "from to types " + Page),
        new("digest", "Compact timeline. Retains team kills and objective context with player focus.", "round", "player from to types " + Page),
        new("inventory", "Opening balances, uses and first-death balances.", "player", "round ability " + Page),
        new("patterns", "Same account and agent across locally indexed matches, by round side.", "player", "ability " + Page),
        new("intervals", "Compress consecutive directional sight samples by status.", "round player target from to", "hz " + Page),
        new("shots", "Compact paired shots with contact and matched player damage.", "round player target", "from to " + Page),
        new("visual", "First call attaches a PNG. Repeated requests return facts only.", "round t player view"),
        new("recall", "Reuse structured image findings without pixels.", "frame"),
        new("overview", "Map, roster, diagnostics and round time bounds."),
        new("scoreboard", "Final scoreboard if available."),
        new("brief", "Compact player perspective and timestamps across rounds.", "player", "round " + Page),
        new("moments", "Find related review candidates by kind across the match.", "", "round player types " + Page),
        new("catalog", "Count available event types, including detailed streams.", "round"),
        new("events", "Chronological timeline. Request explicit types for high volume data.", "round", "player from to types " + Page),
        new("state", "Latest player pose, equipment, ability observations and timed effects.", "round player t"),
        new("movement", "Native pose samples in a replay window.", "round player", "from to " + Page),
        new("exchange", "Shots by either player with paired sightlines. Does not imply intended target.",
            "round player target", "from to " + Page),
        new("scene", "Omniscient player positions, approximate callouts and dynamic vision blockers.", "round t"),
        new("sight", "Geometric head and chest visibility from player to target.", "round t player target"),
        new("history", "Sample directional visibility over a time window.", "round player target from to", "hz " + Page),
        new("project", "Project one world point onto the standard camera and test sight.", "round t player point"),
        new("cone", "Clipped horizontal field of view at eye height.", "round t player"),
        new("render", "Return a PNG reconstruction as an image attachment.", "round t player view"),
    ];

    private static object Property(string key) => key switch
    {
        "ability" or "frame" => new { type = "string" },
        "player" or "target" => new { type = "string", description = "Label from overview, including team suffix" },
        "round" => new { type = "integer", minimum = 1 },
        "t" or "from" or "to" => new { type = "number", minimum = 0, description = "Absolute replay seconds" },
        "cursor" => new { type = "integer", minimum = 0 },
        "limit" => new { type = "integer", minimum = 1, maximum = 100 },
        "hz" => new { type = "integer", minimum = 1, maximum = 128 },
        "view" => new { type = "string", @enum = new[] { "pov", "overhead" } },
        "point" => JsonSerializer.SerializeToElement(new { type = "array",
            items = new { type = "number", minimum = -1e7, maximum = 1e7 }, minItems = 3, maxItems = 3 }),
        "types" => new { type = "array", items = new { type = "string" } },
        _ => throw new InvalidOperationException("Unknown tool parameter."),
    };

    public static object Describe() => Tools.Select(tool => new
    {
        tool.Name, tool.Description,
        parameters = new Dictionary<string, object>
        {
            ["type"] = "object",
            ["properties"] = tool.Keys.ToDictionary(k => k, Property),
            ["required"] = tool.Required.Split(' ', StringSplitOptions.RemoveEmptyEntries),
            ["additionalProperties"] = false,
        },
    });

    public static void Validate(JsonElement request, string method)
    {
        var tool = method == "tools" ? new Tool("tools", "") : Tools.FirstOrDefault(t => t.Name == method)
            ?? throw new ArgumentException("Unknown method. See tools.");
        var keys = tool.Keys;
        foreach (var p in request.EnumerateObject())
            if (p.Name is not ("id" or "method") && !keys.Contains(p.Name))
                throw new ArgumentException($"Unsupported parameter {p.Name} for {method}.");
        foreach (var key in tool.Required.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            if (!request.TryGetProperty(key, out var v) || v.ValueKind == JsonValueKind.Null)
                throw new ArgumentException($"Missing {key}.");
    }
}
