using System.Reflection;
using System.Text;
using System.Text.Json;
using CliReader.Timeline;
using Replay.Models.Events;
using Replay.Valorant;
using Replay.Valorant.Combat;
using Replay.Valorant.Events;
using Replay.Valorant.Events.Abilities;
using Replay.Valorant.Events.Combat;
using Replay.Valorant.Events.Effects;
using Replay.Valorant.Events.Movement;
using Replay.Valorant.Events.Rounds;
using Replay.Valorant.Events.Vision;
using Replay.Valorant.Maps;
using Replay.Valorant.Maps.Geometry;
using Replay.Models.Unreal;

namespace CliReader.Viewer;

/// <param name="ReplayPath">The .vrf file.</param>
/// <param name="OutputPath">The HTML file to write (or the JSON file with <paramref name="JsonOnly"/>).</param>
/// <param name="MinimapCache">Where minimaps from valorant-api.com are cached.</param>
/// <param name="JsonOnly">Write only the replay data (for a viewer page that loads <c>replay.json</c>).</param>
/// <param name="MapsFolder">
/// Locally extracted map geometry (one folder per map codename). When the replay's map is there, view cones reach the
/// first wall instead of a fixed length.
/// </param>
internal sealed record ViewerOptions(string ReplayPath, string OutputPath, string MinimapCache, bool JsonOnly = false, string? MapsFolder = null);

/// <summary>
/// Writes a self-contained 2D replay page: the minimap with every player's position and view direction over time,
/// smokes, kills, plants and ability uses, with round navigation and playback speed. No player ids are included.
/// With map geometry, each position sample carries a fan of view rays (<see cref="Rays"/> across the 103° field of
/// view, at eye height) cut at the first sight-blocking surface, so the page draws what the player could see up to the
/// walls (smokes are cut on the page). Only these distances are written, never the geometry.
/// </summary>
internal sealed class ViewerRunner
{
    /// <summary>Position samples per second kept per player (the page interpolates between them).</summary>
    private const int SamplesPerSecond = 8;

    /// <summary>View rays per sample, spread evenly across the horizontal field of view.</summary>
    internal const int Rays = 25;

    /// <summary>Ray length unit in cm: one byte per ray, so rays reach 255 × 25 cm = 63.75 m.</summary>
    internal const int RayUnitCm = 25;

    public int Run(ViewerOptions options)
    {
        var events = new List<ReplayEvent>();
        var enricher = new ValorantEventEnricher(new CollectingSink(events));
        ValorantReplayReadResult result;
        using (var stream = File.OpenRead(options.ReplayPath))
        {
            result = new ValorantReplayReader(eventSink: enricher).Read(stream);
        }

        enricher.Complete();
        var level = result.Metadata.ReplayHeader.LevelNamesAndTimes.Select(entry => entry.LevelName).FirstOrDefault();
        var geometry = options.MapsFolder is { } folder && level is not null ? new ValorantMapGeometryLibrary(folder).Get(level) : null;
        Console.WriteLine(geometry is null ? "No map geometry for this map: view cones keep a fixed length." : $"Map geometry: {geometry.TriangleCount:N0} triangles.");
        var minimap = Minimaps.Find(level, options.MinimapCache);
        var json = BuildJson(result, events, minimap, level, geometry,
            agents => AgentIcons.Find(agents, Path.Combine(Path.GetDirectoryName(options.MinimapCache) ?? options.MinimapCache, "agents")));
        if (options.JsonOnly)
        {
            File.WriteAllText(options.OutputPath, json);
        }
        else
        {
            // Inside a <script> element: keep "</" from closing it.
            var page = Template().Replace("/*REPLAY_DATA*/null", json.Replace("</", "<\\/", StringComparison.Ordinal), StringComparison.Ordinal);
            File.WriteAllText(options.OutputPath, page);
        }

        Console.WriteLine($"Viewer written to {Path.GetFullPath(options.OutputPath)} ({new FileInfo(options.OutputPath).Length / 1024} KB)");
        return 0;
    }

    internal static string Template()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("CliReader.Viewer.viewer.html")
                           ?? throw new InvalidOperationException("viewer.html resource missing");
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }

    internal static string BuildJson(
        ValorantReplayReadResult result,
        IReadOnlyList<ReplayEvent> events,
        Minimap? minimap,
        string? level,
        ValorantMapGeometry? geometry = null,
        Func<IEnumerable<string>, Dictionary<string, string>>? icons = null)
    {
        var teams = TeamSplit.FromGame(events) ??
                    TeamSplit.FromKills(events.OfType<ValorantKill>())
                        .LabelAttackersAsB(events.OfType<ValorantSpikePlanted>().FirstOrDefault()?.Planter?.Subject);

        // Players in team order; the page refers to them by index.
        var subjects = teams.Players.OrderBy(p => p.Value.Team).ThenBy(p => p.Value.Agent, StringComparer.Ordinal).Select(p => p.Key).ToList();
        var index = subjects.Select((subject, i) => (subject, i)).ToDictionary(x => x.subject, x => x.i);
        int Player(ValorantActorRef? actor) => actor?.Subject is { } s && index.TryGetValue(s, out var i) ? i : -1;

        var tracks = subjects.Select(_ => new List<int>()).ToList();
        var lastTick = new int[subjects.Count];
        Array.Fill(lastTick, -1);
        var lastAbsoluteTick = new int[subjects.Count];
        var eyes = subjects.Select(_ => new List<(FVector Eye, double Yaw)>()).ToList();
        var rounds = new List<Dictionary<string, object?>>();
        var kills = new List<object[]>();
        var smokes = new List<object[]>();
        var smokeEnds = events.OfType<ValorantSmokeEnded>()
            .GroupBy(e => (e.Smoke.ActorNetGuid, e.DeployedAtSeconds)).ToDictionary(g => g.Key, g => g.First().TimeSeconds);
        var plants = new List<object[]>();
        var uses = new List<object[]>();
        ValorantRoundPhase? lastPhase = null;
        var lastPhaseTime = float.MinValue;
        Dictionary<string, object?>? round = null;

        foreach (var replayEvent in events)
        {
            switch (replayEvent)
            {
                case ValorantPlayerMovement { Player.IsPlayerCharacter: true } move when Player(move.Player) is var p and >= 0:
                    var tick = (int)MathF.Round(move.TimeSeconds * SamplesPerSecond);
                    if (tick == lastTick[p])
                    {
                        break;
                    }

                    // Flat [tick delta, x, y, yaw] with x/y in 10 cm units; a Clove post-death body flags yaw + 1000.
                    var dead = move.Player.ClassName?.Contains("PostDeath", StringComparison.Ordinal) == true;
                    tracks[p].AddRange([lastTick[p] < 0 ? tick : tick - lastAbsoluteTick[p],
                        (int)Math.Round(move.Position.X / 10), (int)Math.Round(move.Position.Y / 10),
                        (int)Math.Round(move.ViewYaw) % 360 + (dead ? 1000 : 0)]);
                    eyes[p].Add((ValorantSightlines.Eye(move.Position, move.CrouchAmount), move.ViewYaw));
                    lastTick[p] = tick;
                    lastAbsoluteTick[p] = tick;
                    break;

                case ValorantRoundPhaseChanged phase:
                    if (phase.Phase == lastPhase && phase.TimeSeconds - lastPhaseTime < 5)
                    {
                        break;
                    }

                    lastPhase = phase.Phase;
                    lastPhaseTime = phase.TimeSeconds;
                    switch (phase.Phase)
                    {
                        case ValorantRoundPhase.BuyPhaseStarted:
                            if (round is not null)
                            {
                                round["end"] ??= T(phase.TimeSeconds);
                            }

                            round = new Dictionary<string, object?> { ["n"] = rounds.Count + 1, ["buy"] = T(phase.TimeSeconds) };
                            rounds.Add(round);
                            break;
                        case ValorantRoundPhase.RoundLive when round is not null:
                            round["live"] = T(phase.TimeSeconds);
                            break;
                        case ValorantRoundPhase.RoundEnded when round is not null:
                            round["end"] = T(phase.TimeSeconds);
                            break;
                    }

                    break;

                case ValorantRoundDecided decided when round is not null:
                    round["win"] = decided.WinningTeamNetGuid is { } team && teams.TeamLetters.TryGetValue(team, out var letter)
                        ? letter.ToString()
                        : null;
                    round["how"] = TimelineRunner.Outcome(decided.Outcome);
                    break;

                case ValorantKill kill:
                    var self = kill.Killer?.ActorNetGuid == kill.Victim.ActorNetGuid;
                    kills.Add([T(kill.TimeSeconds), self ? -1 : Player(kill.Killer), Player(kill.Victim),
                        kill.FinalHit.Region == EAresRegionalDamage.RegionalDamage_Headshot ? 1 : 0,
                        kill.Assists.Select(a => Player(a.Player)).Where(i => i >= 0).Distinct().ToArray()]);
                    break;

                case ValorantSmokeDeployed smoke:
                    var ended = smokeEnds.TryGetValue((smoke.Smoke.ActorNetGuid, smoke.TimeSeconds), out var end) ? end : smoke.TimeSeconds + 20;
                    smokes.Add([T(smoke.TimeSeconds), T(ended), (int)Math.Round(smoke.Location.X / 10), (int)Math.Round(smoke.Location.Y / 10),
                        (int)Math.Round(smoke.Info.RadiusCm / 10), Player(smoke.Smoke), smoke.Info.Ability,
                        T((float)smoke.Info.DelaySeconds), T((float)smoke.Info.ExpandSeconds)]);
                    break;

                case ValorantSpikePlanted plant when plant.Location is { } at:
                    plants.Add([T(plant.TimeSeconds), (int)Math.Round(at.X / 10), (int)Math.Round(at.Y / 10), Player(plant.Planter)]);
                    break;

                case ValorantUtilityUsed used:
                    uses.Add([T(used.TimeSeconds), Player(used.Utility), used.Ability.Label + (used.Note is { } note ? " - " + note : "")]);
                    break;
            }
        }

        var agentIcons = icons?.Invoke(subjects.Select(s => teams.Players[s].Agent)) ?? [];
        var data = new Dictionary<string, object?>
        {
            ["version"] = 1,
            ["map"] = new Dictionary<string, object?>
            {
                ["name"] = minimap?.Name ?? ValorantMapObjects.MapName(level) ?? level,
                ["image"] = minimap?.ImageDataUri,
                ["xm"] = minimap?.XMultiplier,
                ["ym"] = minimap?.YMultiplier,
                ["xa"] = minimap?.XScalarToAdd,
                ["ya"] = minimap?.YScalarToAdd,
            },
            ["patch"] = result.Metadata.ReplayVersion.Branch,
            ["length"] = T(result.Metadata.ReplayInfo.LengthInMs / 1000f),
            ["rate"] = SamplesPerSecond,
            ["players"] = subjects.Select(s => new Dictionary<string, object?>
            {
                ["agent"] = teams.Players[s].Agent,
                ["team"] = teams.Players[s].Team.ToString(),
                ["icon"] = agentIcons.GetValueOrDefault(teams.Players[s].Agent),
            }),
            ["tracks"] = tracks,
            ["rounds"] = rounds,
            ["kills"] = kills,
            ["smokes"] = smokes,
            ["plants"] = plants,
            ["uses"] = uses,
            ["view"] = geometry is null ? null : new Dictionary<string, object?>
            {
                ["rays"] = Rays,
                ["fov"] = ValorantSightlines.HorizontalFieldOfView,
                ["unit"] = RayUnitCm,
                // Per player, base64 of Rays bytes per track sample (left to right), in RayUnitCm units.
                ["players"] = eyes.Select(samples => Convert.ToBase64String(ViewRays(geometry, samples))),
            },
        };
        return JsonSerializer.Serialize(data);
    }

    /// <summary>
    /// For each sample, the distance to the first sight-blocking surface along <see cref="Rays"/> level rays from the
    /// eye, spread across the field of view from the left edge (yaw − 51.5°) to the right (yaw + 51.5°).
    /// </summary>
    internal static byte[] ViewRays(ValorantMapGeometry geometry, IReadOnlyList<(FVector Eye, double Yaw)> samples)
    {
        var rays = new byte[samples.Count * Rays];
        const double range = 255.0 * RayUnitCm;
        Parallel.For(0, samples.Count, k =>
        {
            var (eye, yaw) = samples[k];
            for (var j = 0; j < Rays; j++)
            {
                var angle = (yaw + ValorantSightlines.HorizontalFieldOfView * (j / (Rays - 1.0) - 0.5)) * Math.PI / 180;
                var end = new FVector(eye.X + Math.Cos(angle) * range, eye.Y + Math.Sin(angle) * range, eye.Z);
                var hit = geometry.Raycast(eye, end, c => c.BlocksSight);
                rays[k * Rays + j] = hit is null ? (byte)255 : (byte)Math.Clamp((int)Math.Round(hit.Distance / RayUnitCm), 0, 255);
            }
        });
        return rays;
    }

    /// <summary>Seconds rounded to 0.01 s.</summary>
    private static double T(float seconds) => Math.Round(seconds, 2);

    private sealed class CollectingSink(List<ReplayEvent> events) : IReplayEventSink
    {
        public void Emit(ReplayEvent replayEvent) => events.Add(replayEvent);
    }
}
