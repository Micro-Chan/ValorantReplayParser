using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using Replay.Models.Events;
using Replay.Models.Unreal;
using Replay.Valorant;
using Replay.Valorant.Events;
using Replay.Valorant.Events.Combat;
using Replay.Valorant.Events.Footsteps;
using Replay.Valorant.Events.Movement;
using Replay.Valorant.Events.Rounds;
using Replay.Valorant.Events.Vision;
using Replay.Valorant.Maps;

namespace CliReader.Timeline;

internal sealed record RoundInfo(int Round, float Start, float? Live, float End, float? Plant, string? Outcome, int Kills);
internal sealed record MatchIndex(string? Map, string? Level, long Diagnostics, string[] Players, RoundInfo[] Rounds,
    JsonElement Scoreboard, TimelineJsonWriter.Moment[] Moments);
internal sealed record Life(float Time, string Player, bool Alive);
internal sealed record Effects(ValorantSmokeDeployed[] Smoke, ValorantSmokeEnded[] End,
    ValorantWallSegmentAdded[] Segments, ValorantWallToggled[] Toggles, ValorantWallRemoved[] Removed)
{
    public ReplayEvent[] Ordered() => Smoke.Cast<ReplayEvent>().Concat(End).Concat(Segments).Concat(Toggles)
        .Concat(Removed).OrderBy(e => e.TimeSeconds).ThenBy(e => e.PacketId).ToArray();
}
internal sealed record RoundData(JsonElement[] Events, Life[] Lives, Effects Effects);
internal readonly record struct Sample(float T, FVector Position, FVector? Velocity, double Yaw, double Pitch,
    double Crouch, bool Walk, bool Crouching, ValorantMovementKeys Keys);

/// <summary>Content-addressed local archive. Only one round of native movement stays resident.</summary>
internal sealed class CoachStore : IDisposable
{
    private readonly ZipArchive _zip;
    public MatchIndex Index { get; }
    private CoachRound? _loaded;
    private readonly string _folder;
    public string FileId { get; }
    public MatchProfile Profile { get; }

    public IEnumerable<(string FileId, MatchProfile Profile)> History()
    {
        yield return (FileId, Profile);
        foreach (var path in Directory.EnumerateFiles(_folder, "*.zip").OrderByDescending(File.GetLastWriteTimeUtc))
        {
            var name = Path.GetFileNameWithoutExtension(path);
            if (name.Length != 101 || name[64] != '-' || name.StartsWith(FileId, StringComparison.Ordinal) ||
                !Guid.TryParse(name[65..], out _) || !name[..64].All(Uri.IsHexDigit)) continue;
            using var archive = ZipFile.OpenRead(path);
            if (archive.GetEntry(MatchProfile.Entry) is not { } entry) continue;
            using var data = entry.Open();
            yield return (name[..64], JsonSerializer.Deserialize<MatchProfile>(data)!);
        }
    }

    public CoachStore(string path, string? folder)
    {
        folder ??= Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ValorantReplayParser", "coach");
        Directory.CreateDirectory(folder);
        _folder = folder;
        using var input = File.OpenRead(path);
        var hash = Convert.ToHexString(SHA256.HashData(input));
        FileId = hash;
        var version = typeof(CoachStore).Module.ModuleVersionId;
        var file = Path.Combine(folder, $"{hash}-{version}.zip");
        if (!File.Exists(file))
        {
            var temp = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                input.Position = 0;
                using (var zip = ZipFile.Open(temp, ZipArchiveMode.Create))
                    TimelineJsonWriter.BuildIndex(input, zip);
                try { File.Move(temp, file); }
                catch (IOException) when (File.Exists(file)) { }
            }
            finally { File.Delete(temp); }
        }
        _zip = ZipFile.OpenRead(file);
        try
        {
            Index = Read<MatchIndex>("index");
            Profile = Read<MatchProfile>(MatchProfile.Entry);
        }
        catch { _zip.Dispose(); throw; }
    }

    private T Read<T>(string name)
    {
        using var stream = _zip.GetEntry(name)!.Open();
        return JsonSerializer.Deserialize<T>(stream)!;
    }

    public CoachRound Load(int number)
    {
        if (_loaded?.Info.Round == number) return _loaded;
        var info = Index.Rounds.SingleOrDefault(r => r.Round == number) ?? throw new ArgumentException("Unknown round.");
        var data = Read<RoundData>($"{number}/events");
        using var reader = new BinaryReader(_zip.GetEntry($"{number}/movement")!.Open());
        Dictionary<string, Sample[]> tracks = [];
        int count = reader.ReadInt32();
        FVector Vector() => new(reader.ReadDouble(), reader.ReadDouble(), reader.ReadDouble());
        for (int i = 0; i < count; i++)
        {
            var name = reader.ReadString();
            var track = new Sample[reader.ReadInt32()];
            for (int j = 0; j < track.Length; j++)
                track[j] = new(reader.ReadSingle(), Vector(), reader.ReadBoolean() ? Vector() : null,
                    reader.ReadDouble(), reader.ReadDouble(), reader.ReadDouble(), reader.ReadBoolean(),
                    reader.ReadBoolean(), (ValorantMovementKeys)reader.ReadInt32());
            tracks.Add(name, track);
        }
        return _loaded = new CoachRound(info, data, tracks);
    }

    public void Dispose() => _zip.Dispose();
}

internal sealed partial class TimelineJsonWriter
{
    internal static void BuildIndex(Stream input, ZipArchive zip)
    {
        List<ReplayEvent> events = [];
        var sink = new ValorantEventEnricher(new Sink(events));
        var result = new ValorantReplayReader(eventSink: sink).Read(input);
        sink.Complete();
        using var timeline = new MemoryStream();
        var writer = new TimelineJsonWriter(timeline, result, events, false) { _preciseTime = true };
        writer.Write();
        timeline.Position = 0;
        using var reader = new StreamReader(timeline);
        writer.Archive(zip, reader);
    }

    private void Archive(ZipArchive zip, StreamReader reader)
    {
        void Save(string key, object data)
        {
            using var stream = zip.CreateEntry(key, CompressionLevel.Fastest).Open();
            JsonSerializer.Serialize(stream, data);
        }
        List<JsonElement> rows = [];
        JsonElement scoreboard = JsonSerializer.SerializeToElement<object?>(null);
        while (reader.ReadLine() is { } line)
        {
            var row = JsonSerializer.Deserialize<JsonElement>(line);
            if (row.TryGetProperty("t", out _)) rows.Add(row);
            else if (row.GetProperty("type").GetString() == "scoreboard") scoreboard = row;
        }
        var rounds = _events.OfType<ValorantRoundSummary>().ToArray();
        var players = _teams.Players.Values.Select(Name)
            .Concat(_events.OfType<ValorantPlayerMovement>().Where(m => m.Player.IsPlayerCharacter &&
                m.Player.ClassName?.Contains("PostDeath", StringComparison.Ordinal) != true).Select(m => Name(m.Player)))
            .Where(name => name != "?").Distinct().Order(StringComparer.Ordinal).ToArray();
        var attempts = _events.OfType<ValorantSpikeAttempt>().ToArray();
        var duels = _events.OfType<ValorantDuel>().ToArray();
        Save(MatchProfile.Entry, Profile(rounds));
        Save("index", new MatchIndex(ValorantMapObjects.MapName(_level), _level, _result.TotalDiagnosticCount,
            players, rounds.Select(r => new RoundInfo(r.Round, r.BuyPhaseSeconds, r.LiveSeconds, r.TimeSeconds,
                r.Plant?.TimeSeconds, r.Result?.Outcome?.ToString(), r.Kills.Count)).ToArray(), scoreboard,
            rounds.SelectMany(r => Candidates(r, null, attempts, duels))
                .Select(m => m with { Source = JsonSerializer.SerializeToElement(m.Source, CoachJson) }).ToArray()));

        var state = _events.OfType<ValorantPlayerTeamAssigned>()
            .Where(a => a.Subject != null && _teams.Players.ContainsKey(a.Subject))
            .GroupBy(a => a.PlayerStateNetGuid).ToDictionary(g => g.Key, g => Name(_teams.Players[g.Last().Subject!]));
        foreach (var p in rounds.SelectMany(r => r.Players))
            if (p.Player.PlayerStateNetGuid is uint id) state.TryAdd(id, Name(p.Player));

        void Add(object data) => rows.Add(JsonSerializer.SerializeToElement(data, CoachJson));
        foreach (var e in _events)
        {
            if (e is ValorantWeaponChanged w)
                Add(new { type = "weapon", t = w.TimeSeconds, player = Name(w.Player), w.Item, w.Weapon,
                    w.Action, w.Magazine, w.Reserve, w.BeganAtSeconds });
            else if (e is ValorantFootstepReceived f)
                Add(new { type = "sound", t = f.TimeSeconds, player = state.GetValueOrDefault(f.PlayerStateNetGuid ?? 0),
                    f.Kind, f.Location, f.Intensity, f.Surface });
            else if (e is ValorantPlayerRevealEnded { IsTeleport: false } reveal)
                Add(new { type = "reveal_end", t = reveal.TimeSeconds, target = Name(reveal.Target),
                    reveal.StartedAtSeconds, viewers = reveal.Viewers.Select(Name) });
        }
        foreach (var s in ResolveShots(_events))
            Add(new { type = "shot", t = s.Time, player = state.GetValueOrDefault(s.State), weapon = s.Shot.Equippable?.Name,
                s.Shot.AmmoRemaining, s.Shot.FireMode, s.Shot.BurstShotNumber, s.Shot.Location, s.Shot.Rotation,
                s.Shot.AttackVectors, s.Outcome, hits = s.Hits.Select(h => new { victim = Name(h.Victim),
                    h.Victim.IsPlayerCharacter, h.Region, h.DamageTaken, h.Killed }) });
        foreach (var effect in rounds.SelectMany(r => r.UtilityEffects))
            Add(new { type = "utility_effect", t = effect.TimeSeconds, player = effect.Caster == null ? null : Name(effect.Caster),
                target = Name(effect.Target), ability = effect.Ability?.Name, effect.Outcome, effect.Seconds });

        var vision = _events.Where(e => e is ValorantSmokeDeployed or ValorantSmokeEnded or ValorantWallSegmentAdded
            or ValorantWallToggled or ValorantWallRemoved).ToArray();
        var moves = _events.OfType<ValorantPlayerMovement>().Where(m => m.Player.IsPlayerCharacter &&
            m.Player.ClassName?.Contains("PostDeath", StringComparison.Ordinal) != true).ToArray();
        for (int i = 0; i < rounds.Length; i++)
        {
            var r = rounds[i];
            bool Inside(float t) => t >= r.BuyPhaseSeconds && t <= r.TimeSeconds &&
                (i + 1 == rounds.Length || t < rounds[i + 1].BuyPhaseSeconds);
            var block = vision.Where(e => Inside(e.TimeSeconds)).ToList();
            var data = new RoundData(rows.Where(e => e.TryGetProperty("round", out var n)
                    ? n.GetInt32() == r.Round && CoachRound.Time(e) >= r.BuyPhaseSeconds && CoachRound.Time(e) <= r.TimeSeconds
                    : Inside(CoachRound.Time(e)))
                .OrderBy(e => e.GetProperty("t").GetSingle()).ToArray(),
                r.Kills.Select(k => new Life(k.Kill.TimeSeconds, Name(k.Kill.Victim), false))
                    .Concat(r.Revives.Select(v => new Life(v.TimeSeconds, Name(v.Player), true))).OrderBy(x => x.Time).ToArray(),
                new Effects(block.OfType<ValorantSmokeDeployed>().ToArray(), block.OfType<ValorantSmokeEnded>().ToArray(),
                    block.OfType<ValorantWallSegmentAdded>().ToArray(), block.OfType<ValorantWallToggled>().ToArray(),
                    block.OfType<ValorantWallRemoved>().ToArray()));
            Save($"{r.Round}/events", data);
            var tracks = moves.Where(m => Inside(m.TimeSeconds)).GroupBy(m => Name(m.Player)).ToArray();
            using var writer = new BinaryWriter(new BufferedStream(
                zip.CreateEntry($"{r.Round}/movement", CompressionLevel.Fastest).Open(), 65536));
            void Vector(FVector v) { writer.Write(v.X); writer.Write(v.Y); writer.Write(v.Z); }
            writer.Write(tracks.Length);
            foreach (var track in tracks)
            {
                writer.Write(track.Key);
                // Some clips pair a placeholder at world origin with the actual sample at the same time.
                // Keep the origin when it is the only observation. Use the same pose for paging and lookups.
                var samples = new SortedDictionary<float, ValorantPlayerMovement>();
                foreach (var m in track)
                    if (m.Position.X != 0 || m.Position.Y != 0 || m.Position.Z != 0 || !samples.ContainsKey(m.TimeSeconds))
                        samples[m.TimeSeconds] = m;
                writer.Write(samples.Count);
                foreach (var m in samples.Values)
                {
                    writer.Write(m.TimeSeconds);
                    Vector(m.Position);
                    writer.Write(m.Velocity.HasValue);
                    if (m.Velocity is { } v) Vector(v);
                    writer.Write(m.ViewYaw);
                    writer.Write(m.ViewPitch);
                    writer.Write(m.CrouchAmount);
                    writer.Write(m.IsWalking);
                    writer.Write(m.IsCrouching);
                    writer.Write((int)m.Keys);
                }
            }
        }
    }
}
