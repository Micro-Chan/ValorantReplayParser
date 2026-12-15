using Replay.Models.Events;
using Replay.Models.Unreal;
using Replay.Valorant.Events.Combat;
using Replay.Valorant.Events.Footsteps;
using Replay.Valorant.Events.Movement;
using Replay.Valorant.Events.Rounds;
using Replay.Valorant.Events.Sight;
using Replay.Valorant.Events.Vision;
using Replay.Valorant.Maps.Geometry;

namespace CliReader.Timeline;

internal sealed partial class TimelineJsonWriter
{
    private static object Pose(ValorantPlayerMovement m) => new
    {
        sample = m.TimeSeconds, m.Position, m.Velocity, m.ViewYaw, m.ViewPitch, m.Keys,
        m.IsWalking, m.IsCrouching, m.CrouchAmount, m.MoveNumber,
        speed_cm_s = m.Velocity is { } v ? Math.Sqrt(v.X * v.X + v.Y * v.Y) : (double?)null,
    };

    // Compare the replicated projectile directions with the most recent view. This includes
    // recoil, motion between samples and spread. The replay does not separate these terms.
    internal static double?[] Deviations(ValorantPlayerMovement pose, IReadOnlyList<FVector> vectors) =>
        vectors.Select(v => v.X == 0 && v.Y == 0 && v.Z == 0 ? (double?)null :
            ValorantSightlines.ViewOffset(default, pose.ViewYaw, pose.ViewPitch, v).OffCentre).ToArray();

    private void Frames(ValorantRoundSummary round, float start, float end, string? focus, int hz,
        bool detail, ValorantMapGeometry? geometry, List<ShotRow> shots, List<(float Time, object Data)> rows)
    {
        bool Selected(string name) => focus == null || focus.Equals(name, StringComparison.OrdinalIgnoreCase);
        var names = _events.OfType<ValorantPlayerTeamAssigned>()
            .Where(a => a.Subject != null && _teams.Players.ContainsKey(a.Subject))
            .GroupBy(a => a.PlayerStateNetGuid).ToDictionary(g => g.Key, g => Name(_teams.Players[g.Last().Subject!]));
        foreach (var p in round.Players)
            if (p.Player.PlayerStateNetGuid is uint id) names.TryAdd(id, Name(p.Player));

        foreach (var effect in round.UtilityEffects.Where(e => e.Outcome is "blinded" or "nearsighted" or "deafened"))
        {
            if (effect.TimeSeconds > end || (effect.TimeSeconds < start &&
                (effect.Seconds == null || effect.TimeSeconds + effect.Seconds <= start))) continue;
            float t = Math.Max(start, effect.TimeSeconds);
            rows.Add((t, new { type = "perception_effect", t, round = round.Round, target = Name(effect.Target),
                effect.Outcome, began = effect.TimeSeconds, effect.Seconds, ability = effect.Ability?.Name }));
        }

        var reveals = new Dictionary<uint, ValorantPlayerRevealed>();
        var moves = new Dictionary<string, ValorantPlayerMovement>();
        var dead = new HashSet<string>();
        var vision = new ValorantVisionObstacles();
        var active = new Dictionary<string, ValorantWeaponChanged>();
        var requested = new Dictionary<string, ValorantWeaponChanged>();
        var ammo = new Dictionary<uint, ValorantWeaponChanged>();
        var contacts = new HashSet<(string Observer, string Target)>();
        var seen = new HashSet<(string Observer, string Target)>();
        var live = Math.Max(start, round.LiveSeconds ?? start);

        // At equal times apply movement and utility first, then shots, then deaths and contact samples.
        var work = new List<(float Time, int Order, object Data)>();
        foreach (var e in _events)
        {
            if (e.TimeSeconds < round.BuyPhaseSeconds || e.TimeSeconds > end) continue;
            if (e is ValorantPlayerMovement or ValorantWeaponChanged or ValorantFootstepReceived or
                ValorantSmokeDeployed or ValorantSmokeEnded or ValorantWallSegmentAdded or ValorantWallToggled or
                ValorantWallRemoved or ValorantPlayerRevealEnded or ValorantPlayerRevealed)
                work.Add((e.TimeSeconds, 0, e));
        }
        foreach (var k in round.Kills) work.Add((k.Kill.TimeSeconds, 2, k.Kill));
        foreach (var r in round.Revives) work.Add((r.TimeSeconds, 2, r));
        foreach (var shot in shots.Where(s => s.Time >= start && s.Time <= end)) work.Add((shot.Time, 1, shot));
        work.Add((start, -1, "snapshot"));
        if (round.LiveSeconds.HasValue && (geometry != null || detail))
            for (int i = 0; live + i / (float)hz <= end; i++) work.Add((live + i / (float)hz, 3, "sample"));

        foreach (var (t, _, data) in work.OrderBy(x => x.Time).ThenBy(x => x.Order))
        {
            if (t > end) break;
            void Add(object row)
            {
                if (t >= start) rows.Add((t, row));
            }
            bool Fresh(string name) => !dead.Contains(name) && moves.TryGetValue(name, out var m) && t - m.TimeSeconds <= 1;
            switch (data)
            {
                case ValorantPlayerMovement m:
                    if (!m.Player.IsPlayerCharacter || m.Player.ClassName?.Contains("PostDeath", StringComparison.Ordinal) == true) break;
                    var player = Name(m.Player);
                    moves[player] = m;
                    if (detail && t >= start && Selected(player) && !dead.Contains(player))
                        Add(new { type = "movement", t, round = round.Round, player, pose = Pose(m) });
                    break;
                case ValorantKill k:
                    dead.Add(Name(k.Victim));
                    active.Remove(Name(k.Victim));
                    requested.Remove(Name(k.Victim));
                    break;
                case ValorantRevive r:
                    dead.Remove(Name(r.Player));
                    moves.Remove(Name(r.Player));
                    break;
                case ValorantWeaponChanged w:
                    var owner = Name(w.Player);
                    ammo[w.Item] = w;
                    if (w.Action == ValorantWeaponAction.Selected && active.GetValueOrDefault(owner)?.Item != w.Item)
                        requested[owner] = w;
                    if (w.Action is ValorantWeaponAction.Equipping or ValorantWeaponAction.Ready or ValorantWeaponAction.ReloadStarted)
                    {
                        active[owner] = w;
                        requested.Remove(owner);
                    }
                    if (w.Action == ValorantWeaponAction.Stowed && active.GetValueOrDefault(owner)?.Item == w.Item)
                        active.Remove(owner);
                    if (Selected(owner)) Add(new { type = "weapon", t, round = round.Round, player = owner,
                        w.Weapon, w.Item, w.Action, w.Magazine, w.Reserve, w.BeganAtSeconds });
                    break;
                case "snapshot":
                    foreach (var prior in reveals.Values)
                        Add(new { type = "reveal_snapshot", t, round = round.Round, target = Name(prior.Target),
                            began = prior.TimeSeconds, initial_viewers = prior.Viewers.Select(Name).ToArray() });
                    foreach (var (name, request) in requested.Where(a => Selected(a.Key) && !dead.Contains(a.Key)))
                        if (active.GetValueOrDefault(name)?.Item != request.Item)
                            Add(new { type = "last_selection", t, round = round.Round, player = name, request.Item,
                                request.Weapon, observed = request.TimeSeconds });
                    foreach (var (name, item) in active.Where(a => Selected(a.Key) && !dead.Contains(a.Key)))
                        Add(new { type = "equipment_snapshot", t, round = round.Round, player = name, item.Item,
                            item.Weapon, ammo[item.Item].Magazine, ammo[item.Item].Reserve, observed = item.TimeSeconds });
                    break;
                case ValorantFootstepReceived f:
                    Add(new { type = "sound", t, round = round.Round, player = names.GetValueOrDefault(f.PlayerStateNetGuid ?? 0),
                        f.Kind, f.Location, f.Surface, f.Intensity });
                    break;
                case ValorantPlayerRevealed { IsTeleport: false } reveal:
                    reveals[reveal.Target.ActorNetGuid] = reveal;
                    Add(new { type = "reveal_viewers", t, round = round.Round, target = Name(reveal.Target),
                        viewers = reveal.Viewers.Select(Name).ToArray() });
                    break;
                case ValorantPlayerRevealEnded { IsTeleport: false } lost:
                    reveals.Remove(lost.Target.ActorNetGuid);
                    Add(new { type = "reveal_end", t, round = round.Round, target = Name(lost.Target),
                        viewers = lost.Viewers.Select(Name).ToArray(), lost.StartedAtSeconds, lost.EndedByClose });
                    break;
                case ReplayEvent e:
                    vision.Observe(e);
                    break;
                case ShotRow shot:
                    var shooter = names.GetValueOrDefault(shot.State, "?");
                    var s = shot.Shot;
                    if (!Selected(shooter))
                    {
                        Add(new { type = "sound", t, round = round.Round, player = shooter, kind = "shot", s.Location });
                        break;
                    }
                    var pose = Fresh(shooter) ? moves[shooter] : null;
                    Add(new { type = "shot", t, round = round.Round, player = shooter, weapon = s.Equippable?.Name,
                        item = s.Equippable?.NetGuid, s.FireMode, s.AmmoRemaining, s.BurstShotNumber, s.Location, s.Rotation,
                        s.AttackVectors, view_deviation_deg = pose == null ? null : Deviations(pose, s.AttackVectors),
                        shot.Outcome, hits = shot.Hits.Select(h => new { victim = Name(h.Victim),
                            h.Victim.IsPlayerCharacter, h.Victim.ActorNetGuid, h.Region, h.DamageTaken, h.Killed }).ToArray(),
                        pose = pose == null ? null : Pose(pose), enemies = pose == null ? null : Targets(pose, false).ToArray() });
                    break;
                case "sample":
                    var current = new HashSet<(string Observer, string Target)>();
                    foreach (var (observer, move) in moves)
                    {
                        if (!Selected(observer) || !Fresh(observer)) continue;
                        var targets = Targets(move, !detail).ToArray();
                        if (detail) Add(new { type = "aim", t, round = round.Round, observer, sample = move.TimeSeconds,
                            move.ViewYaw, move.ViewPitch, enemies = targets });
                        foreach (var target in targets)
                        {
                            if (!target.Offset.OnScreen || target.ClearLine != true) continue;
                            var pair = (observer, target.Player);
                            current.Add(pair);
                            if (!contacts.Contains(pair)) Add(new { type = "contact_start", t, round = round.Round,
                                observer, target = target.Player, target.Offset, first_in_query = seen.Add(pair), at_boundary = t == live });
                        }
                    }
                    foreach (var (observer, target) in contacts.Except(current))
                        Add(new { type = "contact_end", t, round = round.Round, observer, target,
                            reason = dead.Contains(observer) || dead.Contains(target) ? "death" :
                                !Fresh(observer) || !Fresh(target) ? "missing_pose" : "out_of_view" });
                    contacts = current;
                    break;
            }

            IEnumerable<TargetFrame> Targets(ValorantPlayerMovement me, bool contactsOnly)
            {
                if (TeamOf(me.Player) is not char team) yield break;
                var obstacles = vision.At(t);
                foreach (var (name, other) in moves)
                {
                    if (!Fresh(name) || TeamOf(other.Player) is not char enemy || enemy == team) continue;
                    var offset = ValorantSightlines.ViewOffset(me.Position, me.CrouchAmount, me.ViewYaw,
                        me.ViewPitch, other.Position, other.CrouchAmount);
                    if (contactsOnly && !offset.OnScreen) continue;
                    var check = geometry == null ? null : ValorantSightlines.Check(geometry, me.Position,
                        me.CrouchAmount, other.Position, other.CrouchAmount, obstacles);
                    if (contactsOnly && check?.Visible != true) continue;
                    yield return new(name, other.TimeSeconds, other.Position, offset, check?.Visible,
                        check?.Obstacle?.Tag switch
                        {
                            ValorantSmokeDeployed smoke => smoke.Info.Ability,
                            ValorantWallSegmentAdded wall => wall.Info.Ability,
                            _ => check?.Blocker?.Component.MeshPath,
                        });
                }
            }
        }
        foreach (var (observer, target) in contacts)
            rows.Add((end, new { type = "contact_end", t = end, round = round.Round, observer, target, reason = "query_boundary" }));
    }

    private sealed record TargetFrame(string Player, float Sample, FVector Position,
        ValorantViewOffset Offset, bool? ClearLine, string? Blocker);
}
