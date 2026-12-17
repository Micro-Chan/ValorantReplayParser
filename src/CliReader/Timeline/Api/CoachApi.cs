using System.Text.Json;
using System.Text.Json.Serialization;
using Replay.Models.Unreal;
using Replay.Valorant.Maps.Geometry;

namespace CliReader.Timeline;

/// <summary>One local JSON request per line. Replay and cache paths are fixed by the host at startup.</summary>
internal sealed class CoachApi(CoachStore store, ValorantMapGeometryLibrary? maps)
{
    private readonly VisualMemory _visuals = new();
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
    };

    internal sealed record Request(string Method, string? Id = null, int? Round = null, string? Player = null,
        string? Target = null, float? T = null, float? From = null, float? To = null, string[]? Types = null,
        int Limit = 20, int Cursor = 0, int Hz = 16, double[]? Point = null, string? View = null,
        string? Frame = null, string? Ability = null);

    internal static int Run(string path, string? folder, string? cache)
    {
        try
        {
            using var store = new CoachStore(path, cache);
            var api = new CoachApi(store, folder == null ? null : new ValorantMapGeometryLibrary(folder));
            while (Console.ReadLine() is { } line) Console.WriteLine(api.Reply(line));
            return 0;
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or JsonException)
        {
            Console.Error.WriteLine(ex.Message);
            return 1;
        }
    }

    internal string Reply(string line)
    {
        string? id = null;
        try
        {
            if (line.Length > 16384) throw new ArgumentException("Request too large.");
            var q = JsonSerializer.Deserialize<Request>(line, Json) ?? throw new ArgumentException("Expected request.");
            id = q.Id;
            using var request = JsonDocument.Parse(line);
            CoachTools.Validate(request.RootElement, q.Method);
            return JsonSerializer.Serialize(new { id, result = Query(q) }, Json);
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            return JsonSerializer.Serialize(new { id, error = "Could not read local evidence. Check the cache and map files." }, Json);
        }
        catch (Exception ex) when (ex is JsonException or ArgumentException or InvalidOperationException)
        {
            return JsonSerializer.Serialize(new { id, error = ex.Message }, Json);
        }
    }

    private static object Page(IEnumerable<object> source, Request q)
    {
        var items = source.Skip(q.Cursor).Take(q.Limit + 1).ToList();
        int? next = null;
        if (items.Count > q.Limit)
        {
            next = q.Cursor + q.Limit;
            items.RemoveAt(q.Limit);
        }
        return new { items, next };
    }

    private object Query(Request q)
    {
        var index = store.Index;
        if (q.Limit is < 1 or > 100 || q.Cursor < 0 || q.Hz is < 1 or > 128)
            throw new ArgumentException("Use limit 1-100, cursor >= 0 and hz 1-128.");
        string Player(string? name) => index.Players.FirstOrDefault(p => p.Equals(name, StringComparison.OrdinalIgnoreCase))
            ?? throw new ArgumentException("Use a player label from overview.");
        var focus = q.Player == null ? null : Player(q.Player);
        if (q.Round != null && !index.Rounds.Any(r => r.Round == q.Round)) throw new ArgumentException("Unknown round.");
        switch (q.Method)
        {
            case "tools":
                return new
                {
                    version = 1, time = "absolute replay seconds", coordinates = "Unreal cm, Z up, degrees",
                    scope = "retrospective", paging = "cursor, limit (1-100), next=null ends list",
                    methods = CoachTools.Describe(),
                };
            case "recall":
                return _visuals.Recall(q.Frame!);
            case "patterns":
            case "inventory":
                var label = Player(focus);
                var profile = store.Profile.Players.SingleOrDefault(p => p.Label == label)
                    ?? throw new ArgumentException("No unambiguous account identity.");
                if (q.Method == "patterns")
                    return Page(MatchProfile.Compare(store.History(), profile, q.Ability), q);
                return Page(profile.Rounds.Where(r => q.Round == null || r.Round == q.Round)
                    .Select(r => new { r.Round, r.Side, r.Death, charges = r.Charges.Where(c => q.Ability == null ||
                        c.Ability.Equals(q.Ability, StringComparison.OrdinalIgnoreCase)) }), q);
            case "overview":
                return new { match = store.FileId[..12], index.Map, index.Diagnostics, index.Players, index.Rounds };
            case "scoreboard":
                return index.Scoreboard;
            case "brief":
                var subject = Player(focus);
                return Page(index.Rounds.Where(r => q.Round == null || r.Round == q.Round).Select(r =>
                {
                    var actions = index.Moments.Where(m => m.Round == r.Round &&
                        (m.Player == subject || m.Other == subject)).ToArray();
                    return new
                    {
                        r.Round, r.Outcome, r.Plant,
                        moments = actions.OrderBy(m => m.Time).Select(m => new
                        {
                            t = m.Time, m.Kind, other = m.Player == subject ? m.Other : m.Player,
                            role = m.Kind is "opening" or "trade" or "traded_death" or "elimination"
                                ? (m.Player == subject ? "victim" : "killer") : null,
                        }),
                    };
                }), q);
            case "moments":
                return Page(index.Moments.Where(m => (q.Round == null || m.Round == q.Round) &&
                    (focus == null || m.Player == focus || m.Other == focus) &&
                    (q.Types == null || q.Types.Contains(m.Kind))).OrderBy(m => m.Time)
                    .Select(m => new { m.Round, t = m.Time, m.Kind, m.Player, m.Other, m.Began, m.Source }), q);
        }
        var round = store.Load(q.Round ?? throw new ArgumentException("Specify round."));
        var start = q.From ?? round.Info.Start;
        var end = q.To ?? round.Info.End;
        bool Inside(float time) => float.IsFinite(time) && time >= round.Info.Start && time <= round.Info.End;
        if (!Inside(start) || !Inside(end) || start > end) throw new ArgumentException("Window outside round or reversed.");
        if (q.Method == "actions")
            return Page(CoachActions.Read(round, index.Players, Player(focus))
                .Where(e => e.T >= start && e.T <= end && (q.Types == null || q.Types.Contains(e.Type))), q);
        if (q.Method == "catalog") return round.Catalog();
        if (q.Method == "digest") return Page(CoachEvidence.Digest(round, start, end, focus, q.Types), q);
        if (q.Method == "events") return Page(round.Events(start, end, focus, q.Types), q);
        if (q.Method == "movement") return Page(round.Movement(Player(focus), start, end), q);
        var t = q.T ?? (q.Method is "history" or "exchange" or "shots" or "intervals" ? start : throw new ArgumentException("Specify t."));
        if (!Inside(t)) throw new ArgumentException("Time outside round.");
        if (q.Method == "state") return round.PlayerState(Player(focus), t);
        var map = index.Level == null ? null : maps?.Get(index.Level);
        if (q.Method is "exchange" or "shots")
        {
            if (Player(focus) == Player(q.Target)) throw new ArgumentException("Choose another target.");
            return Page(round.Exchange(Player(focus), Player(q.Target), start, end, map, q.Method == "shots"), q);
        }
        if (q.Method is "history" or "intervals")
        {
            if (q.From == null || q.To == null) throw new ArgumentException("Specify from and to.");
            var observer = Player(focus);
            var target = Player(q.Target);
            if (observer == target) throw new ArgumentException("Choose another target.");
            if (q.Method == "intervals")
                return Page(CoachEvidence.Intervals(round, map, observer, target, start, end, q.Hz), q);
            IEnumerable<object> Samples()
            {
                for (int i = 0; start + i / (float)q.Hz <= end; i++)
                {
                    var time = start + i / (float)q.Hz;
                    if (i < q.Cursor) continue;
                    var f = round.Frame(time, map);
                    if (!f.Players.ContainsKey(observer) || !f.Players.ContainsKey(target))
                        yield return new { t = time, status = "missing_pose" };
                    else yield return f.Sight(observer, target);
                }
            }
            var samples = Samples().Take(q.Limit + 1).ToArray();
            return new { items = samples.Take(q.Limit), next = samples.Length > q.Limit ? q.Cursor + q.Limit : (int?)null };
        }
        var frame = round.Frame(t, map);
        if (q.Method == "scene") return frame.Describe(index.Level);
        var name = Player(focus);
        return q.Method switch
        {
            "sight" when Player(q.Target) != name => frame.Sight(name, Player(q.Target)),
            "project" when q.Point is [var x, var y, var z] && q.Point.All(v => double.IsFinite(v) && Math.Abs(v) <= 1e7)
                => frame.Project(frame.Require(name), new FVector(x, y, z)),
            "cone" => frame.Cone(name, 24),
            "visual" => _visuals.Capture(frame, round.Info.Round, name, q.View!),
            "render" => CoachRenderer.Render(frame, name, q.View),
            _ => throw new ArgumentException("Unknown method or invalid parameters. See tools."),
        };
    }
}
