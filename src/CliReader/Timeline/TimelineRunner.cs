using System.Globalization;
using System.Text;
using Replay.Models.Events;
using Replay.Models.Unreal;
using Replay.Valorant;
using Replay.Valorant.Abilities;
using Replay.Valorant.Combat;
using Replay.Valorant.Economy;
using Replay.Valorant.Events;
using Replay.Valorant.Events.Abilities;
using Replay.Valorant.Events.Combat;
using Replay.Valorant.Events.Economy;
using Replay.Valorant.Events.Effects;
using Replay.Valorant.Events.Maps;
using Replay.Valorant.Events.Movement;
using Replay.Valorant.Events.Rounds;
using Replay.Valorant.Events.Sight;
using Replay.Valorant.Events.Vision;
using Replay.Valorant.GameState;
using Replay.Valorant.Maps;
using Replay.Valorant.Maps.Geometry;

namespace CliReader.Timeline;

internal sealed record TimelineOptions(string ReplayPath, string? OutputPath, bool IncludeAll, string? MapsFolder = null, bool Json = false);

/// <summary>
/// Prints a human-readable, round-by-round match timeline for checking parser output against the replay viewer:
/// kills and assists, spike plants, utility destroyed, and buffs/debuffs with who caused them.
/// </summary>
internal sealed class TimelineRunner
{
    /// <summary>Round clock in seconds after the barriers drop.</summary>
    internal const float RoundSeconds = 100;

    /// <summary>Spike timer in seconds after a plant.</summary>
    internal const float SpikeSeconds = 45;

    /// <summary>Effects tagged Internal (per-hit heal block, utility actor properties) are hidden unless --all is given.</summary>
    private static bool IsNoisy(ValorantGameplayEffect effect) => effect.Info?.Category == ValorantEffectCategory.Internal;

    /// <summary>Outcomes that hurt the target; on a teammate they are worth flagging.</summary>
    internal static bool IsHarmful(string outcome) =>
        outcome is not ("healed" or "given temporary health" or "sped up" or "revived" or "turned away");

    /// <summary>A duel's last hit: time and the two agents in either order.</summary>
    internal static (float, uint, uint) FightKey(float time, uint a, uint b) => (time, Math.Min(a, b), Math.Max(a, b));

    /// <summary><c>100 hp + 50 armor</c>; armor and temporary health only when there is some.</summary>
    private static string Vitals(ValorantVitals vitals) => string.Create(CultureInfo.InvariantCulture,
        $"{vitals.Health:0} hp{(vitals.Armor >= 0.5 ? $" + {vitals.Armor:0} armor" : "")}{(vitals.TempHealth >= 0.5 ? $" + {vitals.TempHealth:0} temp" : "")}");

    private static string Balance(ValorantAbilityBalance balance)
    {
        var name = balance.Ability.Name == "Devour" ? "Devour/Dismiss" : balance.Ability.Name;
        var text = new StringBuilder(name).Append(' ').Append(balance.Remaining?.ToString(CultureInfo.InvariantCulture) ?? "?");
        if (balance.InferredInitialZero) text.Append(" inferred");
        if (balance.CooldownActive == true) text.Append(" cooling down");
        if (balance.SignatureProgress is int progress) text.Append(CultureInfo.InvariantCulture, $" progress {progress}");
        if (balance.Fuel is double fuel) text.Append(CultureInfo.InvariantCulture, $" fuel {fuel:P0}");
        return text.ToString();
    }

    public int Run(TimelineOptions options)
    {
        var events = new List<ReplayEvent>();
        var maps = options.MapsFolder is { } folder ? new ValorantMapGeometryLibrary(folder) : null;
        var enricher = new ValorantEventEnricher(new CollectingSink(events), maps);
        ValorantReplayReadResult result;
        using (var stream = File.OpenRead(options.ReplayPath))
        {
            result = new ValorantReplayReader(eventSink: enricher).Read(stream);
        }

        enricher.Complete();
        if (options.Json)
        {
            using (var stream = options.OutputPath is { } jsonPath ? File.Create(jsonPath) : Console.OpenStandardOutput())
            {
                TimelineJsonWriter.Write(stream, result, events, options.IncludeAll);
            }

            if (options.OutputPath is { } written)
            {
                Console.WriteLine($"Timeline written to {Path.GetFullPath(written)}");
            }

            return 0;
        }

        var text = Render(result, events, options.IncludeAll);
        if (options.OutputPath is { } output)
        {
            File.WriteAllText(output, text);
            Console.WriteLine($"Timeline written to {Path.GetFullPath(output)}");
        }
        else
        {
            Console.Write(text);
        }

        return 0;
    }

    internal static string Render(ValorantReplayReadResult result, IReadOnlyList<ReplayEvent> events, bool includeAll)
    {
        var teams = TeamSplit.FromGame(events) ??
                    TeamSplit.FromKills(events.OfType<ValorantKill>())
                        .LabelAttackersAsB(events.OfType<ValorantSpikePlanted>().FirstOrDefault()?.Planter?.Subject);
        var decidedByGame = events.OfType<ValorantRoundDecided>().Any();
        var subjectByPlayerState = events.OfType<ValorantPlayerTeamAssigned>()
            .Where(assigned => assigned.Subject is not null)
            .GroupBy(assigned => assigned.PlayerStateNetGuid)
            .ToDictionary(group => group.Key, group => group.Last().Subject!);
        var score = new Dictionary<char, int> { ['A'] = 0, ['B'] = 0 };
        var output = new StringBuilder();
        var metadata = result.Metadata;
        var level = metadata.ReplayHeader.LevelNamesAndTimes.Select(entry => entry.LevelName).FirstOrDefault();
        output.AppendLine(CultureInfo.InvariantCulture,
            $"Map {string.Join(",", metadata.ReplayHeader.LevelNamesAndTimes.Select(entry => entry.LevelName))}   " +
            $"length {TimeSpan.FromMilliseconds(metadata.ReplayInfo.LengthInMs):hh\\:mm\\:ss}   " +
            $"version {metadata.ReplayVersion.Branch}   diagnostics {result.TotalDiagnosticCount}   ({ValorantMapObjects.MapName(level)})");
        output.AppendLine(teams.FromGameState
            ? "Teams from the game's team states. A started on defence, B on attack:"
            : FormattableString.Invariant($"Teams inferred from kills ({teams.Agreeing} kills fit, {teams.Contradicting} contradict). A started on defence, B on attack (from the first spike plant):"));
        foreach (var team in new[] { 'A', 'B' })
        {
            output.AppendLine(CultureInfo.InvariantCulture,
                $"  Team {team}: {string.Join(", ", teams.Players.Where(p => p.Value.Team == team).Select(p => $"{p.Value.Agent} ({p.Key[..8]})"))}");
        }

        output.AppendLine("Clock: round timer from barrier drop (1:40); after a plant, 'spike m:ss' counts down 0:45. Last column: replay time.");

        var ultPoints = new Dictionary<uint, int>();
        var lastMovement = new Dictionary<uint, ValorantPlayerMovement>();
        var tabletOpened = new Dictionary<uint, float>();
        var calloutByCharacter = new Dictionary<uint, string?>();
        // Where a player is: the game's own callout region, else the nearest callout point (marked ~, an estimate).
        string Place(uint character, ValorantPlayerMovement move) =>
            calloutByCharacter.GetValueOrDefault(character) ??
            (ValorantCallouts.Nearest(level, move.Position) is { } near ? "~" + near.Name : "?");
        var sightByKill = events.OfType<ValorantKillSightlines>().ToDictionary(sight => sight.Kill);
        var smokeEnds = events.OfType<ValorantSmokeEnded>().ToDictionary(ended => ended.Smoke.ActorNetGuid + ":" + ended.DeployedAtSeconds);
        var walls = events.OfType<ValorantWallSegmentAdded>().GroupBy(w => (w.Wall.ActorNetGuid, w.WallNumber))
            .ToDictionary(g => g.First(), g => g.ToList());
        var orbHolds = events.OfType<ValorantUltOrbTaken>().Select(orb => (orb.Player.ActorNetGuid, orb.TimeSeconds)).ToList();
        var round = 0;
        float? live = null;
        float? planted = null;
        char? plantingTeam = null;
        var defuseHalfSaved = false;
        ValorantRoundPhase? lastPhase = null;
        var lastPhaseTime = float.NegativeInfinity;

        string Clock(float time)
        {
            var replay = $" | {FormatReplay(time),7}";
            if (live is not { } start || time < start)
            {
                return $"R{round + (live is null ? 1 : 0),2}  buy        {replay}";
            }

            return planted is { } plant && time >= plant
                ? $"R{round,2} spike {Format(SpikeSeconds - (time - plant)),6}{replay}"
                : $"R{round,2}       {Format(RoundSeconds - (time - start)),6}{replay}";
        }

        string Owner(ValorantActorRef actor)
        {
            var team = actor.Subject is { } subject && teams.Players.TryGetValue(subject, out var player) ? $" {player.Team}" : "";
            return $"{actor.Agent ?? "?"}{team}";
        }

        string Who(ValorantActorRef? actor)
        {
            if (actor is null)
            {
                return "?";
            }

            if (actor.IsMapObject)
            {
                return $"map object '{ValorantMapObjects.Describe(level, actor.ClassName ?? "?")}'";
            }

            var owner = Owner(actor);
            return actor.IsPlayerCharacter
                ? owner + (actor.ClassName?.Contains("PostDeath", StringComparison.Ordinal) == true ? " (dead form)" : "")
                : $"{owner}'s {Thing(actor.ClassName)}";
        }

        var loadoutsByTime = events.OfType<ValorantPlayerLoadout>().ToLookup(loadout => loadout.TimeSeconds);
        var duelByKill = new Dictionary<ValorantKill, ValorantDuel>(ReferenceEqualityComparer.Instance);
        foreach (var duel in events.OfType<ValorantDuel>())
        {
            if (duel.Kill is { } duelKill)
            {
                duelByKill.TryAdd(duelKill, duel);
            }
        }

        // Duels without a kill print at their last hit, so the line sits in clock order.
        var openFights = events.OfType<ValorantDuel>().Where(duel => duel.Kill is null)
            .GroupBy(duel => FightKey(duel.TimeSeconds, duel.Opener.Player.ActorNetGuid, duel.Other.Player.ActorNetGuid))
            .ToDictionary(group => group.Key, group => group.ToList());

        string DuelSide(ValorantDuelSide side)
        {
            var hits = side.Hits == 0
                ? "no hits"
                : string.Create(CultureInfo.InvariantCulture,
                    $"{side.Hits} hit{(side.Hits == 1 ? "" : "s")}{(side.Headshots > 0 ? $" ({side.Headshots} head)" : "")} for {side.Damage:0}{(side.Sources.Count > 0 ? " with " + string.Join(", ", side.Sources) : "")}");
            var start = Vitals(side.Start);
            var health = side.Died ? $"{start} -> dead" : Vitals(side.End) == start ? $"at {start}" : $"{start} -> {Vitals(side.End)}";
            if (!side.Died && side.End.RegenPending >= 0.5)
            {
                health += string.Create(CultureInfo.InvariantCulture, $" (Regen Shield refills {side.End.RegenPending:0} after 3 s unhurt)");
            }

            return $"{Owner(side.Player)} {hits}, {health}";
        }

        // "0.4s: Chamber B opened, 2 hits for 80 with Vandal, 100 hp + 25 armor -> 85 hp; Fade A 1 hit ..."
        string Fight(ValorantDuel duel)
        {
            var length = duel.TimeSeconds - duel.StartSeconds;
            var opener = DuelSide(duel.Opener);
            var name = Owner(duel.Opener.Player);
            return string.Create(CultureInfo.InvariantCulture,
                $"{(length < 0.05 ? "instant" : $"{length:0.0}s")}: {name} opened, {opener[(name.Length + 1)..]}; {DuelSide(duel.Other)}");
        }

        // What each use of utility did (from the round summaries); effects with no use print as EFFECT lines.
        var outcomesByUse = new Dictionary<ValorantUtilityUsed, List<ValorantUtilityEffect>>(ReferenceEqualityComparer.Instance);
        var looseEffects = new List<ValorantUtilityEffect>();
        foreach (var utilityEffect in events.OfType<ValorantRoundSummary>().SelectMany(summary => summary.UtilityEffects))
        {
            if (utilityEffect.Use is { } use)
            {
                if (!outcomesByUse.TryGetValue(use, out var list))
                {
                    outcomesByUse[use] = list = [];
                }

                list.Add(utilityEffect);
            }
            else
            {
                looseEffects.Add(utilityEffect);
            }
        }

        var nextLoose = 0;

        // "blinded Jett B 1.6s, Sova B; healed Sage A"
        string Outcomes(IEnumerable<ValorantUtilityEffect> effects) => string.Join("; ", effects
            .GroupBy(effect => effect.Outcome)
            .Select(group => group.Key + " " + string.Join(", ", group.Select(effect =>
                Owner(effect.Target) +
                (effect.Seconds is { } seconds ? string.Create(CultureInfo.InvariantCulture, $" {seconds:0.0}s") : "") +
                (!effect.OnEnemy && IsHarmful(effect.Outcome) ? " (own team)" : "")))));

        void FlushLooseEffects(float until)
        {
            while (nextLoose < looseEffects.Count && looseEffects[nextLoose].TimeSeconds <= until)
            {
                var first = looseEffects[nextLoose];
                var group = looseEffects.Skip(nextLoose).TakeWhile(effect =>
                    effect.TimeSeconds - first.TimeSeconds <= 1 &&
                    effect.Caster?.ActorNetGuid == first.Caster?.ActorNetGuid && effect.Ability?.Name == first.Ability?.Name).ToList();
                nextLoose += group.Count;
                output.AppendLine(CultureInfo.InvariantCulture,
                    $"[{Clock(first.TimeSeconds)}] EFFECT {(first.Caster is { } caster ? Owner(caster) : "?")} {first.Ability?.Label ?? "?"}: {Outcomes(group)}");
            }
        }

        foreach (var replayEvent in events)
        {
            FlushLooseEffects(replayEvent.TimeSeconds);
            switch (replayEvent)
            {
                case ValorantRoundSummary summary:
                    AppendSummary(summary);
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
                            live = null;
                            planted = null;
                            plantingTeam = null;
                            defuseHalfSaved = false;
                            output.AppendLine().AppendLine(CultureInfo.InvariantCulture,
                                $"===== ROUND {round + 1} buy phase (replay {Format(phase.TimeSeconds)}) =====");
                            break;
                        case ValorantRoundPhase.RoundLive:
                            round++;
                            live = phase.TimeSeconds;
                            output.AppendLine(CultureInfo.InvariantCulture,
                                $"----- barriers drop (replay {Format(phase.TimeSeconds)}) -----");
                            AppendUltPoints(output, ultPoints, subjectByPlayerState, teams);
                            AppendEconomy(output, loadoutsByTime[phase.TimeSeconds], teams, round);
                            break;
                        case ValorantRoundPhase.RoundEnded:
                            output.AppendLine(decidedByGame
                                ? $"----- round transition (replay {Format(phase.TimeSeconds)}) -----"
                                : $"----- round transition (replay {Format(phase.TimeSeconds)}; the deciding moment is ~6-7 s earlier) -----");
                            break;
                    }

                    break;

                case ValorantPlayerRegionChanged regionChanged:
                    calloutByCharacter[regionChanged.Player.ActorNetGuid] = regionChanged.Callout;
                    if (includeAll)
                    {
                        var place = regionChanged.RegionActor is null
                            ? "(no region)"
                            : regionChanged.Callout ?? $"? ({regionChanged.RegionActor})";
                        output.AppendLine(CultureInfo.InvariantCulture,
                            $"[{Clock(regionChanged.TimeSeconds)}] place {Owner(regionChanged.Player)} -> {place}");
                    }

                    break;

                case ValorantPlayerRevealed { IsTeleport: true } teleported when includeAll:
                    output.AppendLine(CultureInfo.InvariantCulture,
                        $"[{Clock(teleported.TimeSeconds)}] teleport {Who(teleported.Target)} shown to {Audience(teleported.Viewers)} (Rendezvous)");
                    break;

                case ValorantPlayerRevealed { IsTeleport: false } revealed:
                    var revealCause = revealed.Cause is { } cause ? By(cause) : "";
                    output.AppendLine(CultureInfo.InvariantCulture,
                        $"[{Clock(revealed.TimeSeconds)}] REVEAL {Who(revealed.Target)} shown to {Audience(revealed.Viewers)}{revealCause}");
                    break;

                case ValorantPlayerRevealEnded { IsTeleport: false } revealEnded when includeAll:
                    var closedNote = revealEnded.EndedByClose ? " (actor closed)" : "";
                    output.AppendLine(CultureInfo.InvariantCulture,
                        $"[{Clock(revealEnded.TimeSeconds)}] reveal of {Who(revealEnded.Target)} ended after {revealEnded.DurationSeconds:0.00}s{closedNote}");
                    break;

                case ValorantSmokeDeployed smoke:
                    var smokeFor = smokeEnds.TryGetValue(smoke.Smoke.ActorNetGuid + ":" + smoke.TimeSeconds, out var smokeEnd)
                        ? string.Create(CultureInfo.InvariantCulture, $" for {smokeEnd.DurationSeconds:0.0}s") : "";
                    var smokeKind = smoke.Info.IsFake ? " (fake)" : smoke.Info.IsPostDeath ? " (cast while dead)" : "";
                    output.AppendLine(CultureInfo.InvariantCulture,
                        $"[{Clock(smoke.TimeSeconds)}] SMOKE {Owner(smoke.Smoke)} {smoke.Info.Ability}{smokeKind} {Where(level, smoke.Location)}, {smoke.Info.RadiusCm / 100:0.0#} m{smokeFor}");
                    break;

                case ValorantWallSegmentAdded segment when walls.TryGetValue(segment, out var wallSegments):
                    var wallLength = segment.Info.SegmentLengthCm + wallSegments.Zip(wallSegments.Skip(1),
                        (a, b) => Math.Sqrt(Math.Pow(b.Center.X - a.Center.X, 2) + Math.Pow(b.Center.Y - a.Center.Y, 2)))
                        .Where(step => step <= 2 * segment.Info.SegmentLengthCm).Sum(); // a gap in the points is not wall
                    output.AppendLine(CultureInfo.InvariantCulture,
                        $"[{Clock(segment.TimeSeconds)}] WALL {Owner(segment.Wall)} {segment.Info.Ability} from {Where(level, segment.Center)} to {Where(level, wallSegments[^1].Center)}, {wallLength / 100:0.0} m, built in {wallSegments[^1].TimeSeconds - segment.TimeSeconds:0.0}s, {(segment.Info.DurationSeconds is { } stands ? $"stands {stands:0}s" : "switched on/off by its caster")}");
                    break;

                case ValorantWallToggled toggled:
                    output.AppendLine(CultureInfo.InvariantCulture,
                        $"[{Clock(toggled.TimeSeconds)}] WALL {(toggled.Up ? "UP  " : "DOWN")} {Owner(toggled.Wall)} {toggled.Info.Ability} (blocks sight {(toggled.Up ? $"from {toggled.Info.UpDelaySeconds:0.0}s" : $"until {toggled.Info.DownDelaySeconds:0.0}s")} later)");
                    break;

                case ValorantLastSeenSnapshot lastSeen when lastSeen.Location is { } seenAt:
                    var facing = lastSeen.Facing is { } f ? $", facing {(Math.Atan2(f.Y, f.X) * 180 / Math.PI + 360) % 360:0}°" : "";
                    output.AppendLine(CultureInfo.InvariantCulture,
                        $"[{Clock(lastSeen.TimeSeconds)}] LAST SEEN marker of {Who(lastSeen.Player)} left on the enemy minimap at {Where(level, seenAt)}{facing}");
                    break;

                case ValorantPlayerMovement movement:
                    lastMovement[movement.Player.ActorNetGuid] = movement;
                    break;

                case ValorantKill kill:
                    var assists = kill.Assists.Count == 0
                        ? ""
                        : "  assists: " + string.Join(", ", kill.Assists.Select(assist =>
                            Who(assist.Player) + (assist.AssistingEquippable is { } via ? $" via {Thing(ShortName(via.Path))}" : "") +
                            (assist.Kind is ValorantAssistKind.Damage or ValorantAssistKind.Unknown
                                ? ""
                                : $" [{assist.Kind.ToString().ToLowerInvariant()}]")));
                    // The game credits the kill to a player state; it differs from the killer for self-inflicted deaths
                    // after enemy damage, and is absent for spike detonations.
                    var credited = kill.KillCreditPlayerStateNetGuid is { } creditState &&
                                   subjectByPlayerState.TryGetValue(creditState, out var creditSubject) &&
                                   creditSubject != kill.Killer?.Subject &&
                                   teams.Players.TryGetValue(creditSubject, out var creditPlayer)
                        ? $"  (kill credited to {creditPlayer.Agent} {creditPlayer.Team})"
                        : "";
                    // A spike detonation death arrives as a self-kill with no credit; the scoreboard does not count it.
                    var detonation = kill.Killer?.ActorNetGuid == kill.Victim.ActorNetGuid && credited.Length == 0 &&
                                     planted is { } plantTime && kill.TimeSeconds - plantTime >= SpikeSeconds - 0.5f;
                    var killer = detonation ? "spike detonation" : Who(kill.Killer);
                    var region = detonation ? "" : Region(kill.FinalHit.Region);
                    var with = detonation ? "" : With(kill.FinalHit.Source);
                    output.AppendLine(CultureInfo.InvariantCulture,
                        $"[{Clock(kill.TimeSeconds)}] KILL  {killer} killed {Who(kill.Victim)}{with}{region}{assists}{credited}");
                    if (duelByKill.TryGetValue(kill, out var fight))
                    {
                        output.AppendLine(CultureInfo.InvariantCulture, $"      fight     {Fight(fight)}");
                    }

                    if (!detonation && kill.Killer?.PlayerCharacterNetGuid is { } killerCharacter &&
                        killerCharacter != kill.Victim.ActorNetGuid &&
                        lastMovement.TryGetValue(killerCharacter, out var killerMove) &&
                        lastMovement.TryGetValue(kill.Victim.ActorNetGuid, out var victimMove))
                    {
                        output.AppendLine(CultureInfo.InvariantCulture,
                            $"      movement  {Owner(kill.Killer)}: {Place(killerCharacter, killerMove)}, {Motion(killerMove)}   " +
                            $"{Owner(kill.Victim)}: {Place(kill.Victim.ActorNetGuid, victimMove)}, {Motion(victimMove)}");
                    }

                    if (sightByKill.TryGetValue(kill, out var sight))
                    {
                        output.AppendLine(CultureInfo.InvariantCulture, $"      sight     {Sight(sight)}");
                    }

                    break;

                case ValorantRoundDecided decided:
                    var winner = decided.WinningTeamNetGuid is { } winningTeam && teams.TeamLetters.TryGetValue(winningTeam, out var letter)
                        ? letter
                        : (char?)null;
                    if (winner is { } won)
                    {
                        score[won]++;
                    }

                    output.AppendLine(
                        $"[{Clock(decided.TimeSeconds)}] ROUND {decided.RoundNumber} DECIDED: " +
                        $"{(winner is { } w ? $"Team {w}" : decided.WinningTeamName ?? "?")} ({Side(decided.WinningRole)}) wins by {Outcome(decided.Outcome)}" +
                        $"   score A {score['A']} : {score['B']} B");
                    break;

                                case ValorantMapObjectBroken broken:
                    var effect = ValorantMapObjects.Find(level, broken.MapObject.ClassName)?.WhenBroken is { } dropped
                        ? $": {dropped}"
                        : "";
                    output.AppendLine(CultureInfo.InvariantCulture,
                        $"[{Clock(broken.TimeSeconds)}] BROKEN {Who(broken.MapObject)} by {Who(broken.Breaker)}{effect}");
                    break;

                case ValorantDamageDealt { Killed: true, Victim.IsPlayerCharacter: false } destroyed:
                    output.AppendLine(CultureInfo.InvariantCulture,
                        $"[{Clock(destroyed.TimeSeconds)}] DESTROYED {Who(destroyed.Victim)} by {Who(destroyed.Attacker)}{With(destroyed.Source)}");
                    break;

                case ValorantDamageDealt hit when !hit.Killed:
                    if (includeAll)
                    {
                        var hp = hit.VictimBefore is { } was && hit.VictimAfter is { } now ? $" ({Vitals(was)} -> {Vitals(now)})" : "";
                        output.AppendLine(CultureInfo.InvariantCulture,
                            $"[{Clock(hit.TimeSeconds)}] hit   {Who(hit.Attacker)} -> {Who(hit.Victim)} {hit.DamageTaken:0.#} dmg{With(hit.Source)}{Region(hit.Region)}{hp}");
                    }

                    if (hit.Attacker?.PlayerCharacterNetGuid is { } hitter &&
                        openFights.Remove(FightKey(hit.TimeSeconds, hitter, hit.Victim.ActorNetGuid), out var fights))
                    {
                        foreach (var duel in fights)
                        {
                            var ending = duel.Loser is { } loser ? $"{Owner(loser.Player)} died to someone else" : "no kill";
                            output.AppendLine(CultureInfo.InvariantCulture,
                                $"[{Clock(duel.TimeSeconds)}] FIGHT {ending}, {Fight(duel)}");
                        }
                    }

                    break;

                case ValorantSignatureProgressChanged progress when includeAll:
                    output.AppendLine(CultureInfo.InvariantCulture,
                        $"[{Clock(progress.TimeSeconds)}] RECHARGE {Owner(progress.Utility)} {progress.Ability.Label} progress {progress.Progress}");
                    break;

                case ValorantAbilityCooldownChanged cooldown when includeAll:
                    var status = cooldown.Restarted ? "restarted" : cooldown.Active ? "active" : "inactive";
                    var duration = cooldown.DurationSeconds is double seconds
                        ? FormattableString.Invariant($" ({seconds:0.##} s)") : "";
                    output.AppendLine($"[{Clock(cooldown.TimeSeconds)}] COOLDOWN {Owner(cooldown.Utility)} {cooldown.Ability.Label} {status}{duration}");
                    break;

                case ValorantAbilitySnapshot snapshot when includeAll:
                    var balances = snapshot.Abilities.Select(Balance);
                    output.AppendLine($"[{Clock(snapshot.TimeSeconds)}] KIT {Owner(snapshot.Player)} {snapshot.Moment} {string.Join(", ", balances)}");
                    break;

                case ValorantAbilityChargesChanged charges when includeAll:
                    output.AppendLine(CultureInfo.InvariantCulture,
                        $"[{Clock(charges.TimeSeconds)}] CHARGES {Owner(charges.Utility)} {charges.Ability.Label} {charges.Previous?.ToString(CultureInfo.InvariantCulture) ?? "?"} -> {charges.Remaining}{(charges.InferredInitialZero ? " inferred" : "")}{(charges.TemporaryChargeGranted ? " temporary grant" : "")}");
                    break;

                case ValorantUtilityUsed used:
                    var useOutcome = outcomesByUse.TryGetValue(used, out var outcomes) ? $" -> {Outcomes(outcomes)}" : "";
                    output.AppendLine(CultureInfo.InvariantCulture,
                        $"[{Clock(used.TimeSeconds)}] USE   {Owner(used.Utility)} {used.Ability.Label}{(used.Note is { } note ? $" - {note}" : "")}{useOutcome}");
                    break;

                case ValorantTabletUsed tablet:
                    var tabletName = tablet.Ability?.Label ?? "tablet";
                    switch (tablet.Action)
                    {
                        case ValorantTabletAction.Opened:
                            tabletOpened[tablet.Player.ActorNetGuid] = tablet.TimeSeconds;
                            if (includeAll)
                                output.AppendLine(CultureInfo.InvariantCulture,
                                    $"[{Clock(tablet.TimeSeconds)}] tablet {Owner(tablet.Player)} {tabletName} opened");
                            break;
                        case ValorantTabletAction.MarkerPlaced when includeAll:
                            output.AppendLine(CultureInfo.InvariantCulture,
                                $"[{Clock(tablet.TimeSeconds)}] tablet {Owner(tablet.Player)} {tabletName} marker at {Where(level, tablet.Locations[0])}");
                            break;
                        case ValorantTabletAction.Confirmed:
                        case ValorantTabletAction.Cancelled:
                            var onMap = tabletOpened.Remove(tablet.Player.ActorNetGuid, out var opened)
                                ? $" after {tablet.TimeSeconds - opened:0.0} s on the map"
                                : "";
                            var what = tablet.Action == ValorantTabletAction.Confirmed
                                ? "-> " + string.Join(", ", tablet.Locations.Select(location => Where(level, location)))
                                : "cancelled";
                            output.AppendLine(CultureInfo.InvariantCulture,
                                $"[{Clock(tablet.TimeSeconds)}] TABLET {Owner(tablet.Player)} {tabletName} {what}{onMap}");
                            break;
                    }

                    break;

                case ValorantUltPointsChanged ult:
                    ultPoints[ult.PlayerStateNetGuid] = ult.Points;
                    if (includeAll && subjectByPlayerState.TryGetValue(ult.PlayerStateNetGuid, out var ultSubject) &&
                        teams.Players.TryGetValue(ultSubject, out var ultPlayer))
                    {
                        output.AppendLine(CultureInfo.InvariantCulture,
                            $"[{Clock(ult.TimeSeconds)}] ult   {ultPlayer.Agent} {ultPlayer.Team} {ult.PreviousPoints} -> {ult.Points} ({UltCause(ult.Cause)})");
                    }

                    break;

                case ValorantUltOrbTaken orb:
                    output.AppendLine(CultureInfo.InvariantCulture,
                        $"[{Clock(orb.TimeSeconds)}] ULT ORB taken by {Who(orb.Player)}");
                    break;

                case ValorantSpikePlanted plant:
                    output.AppendLine(CultureInfo.InvariantCulture,
                        $"[{Clock(plant.TimeSeconds)}] SPIKE PLANTED by {Who(plant.Planter)} ({plant.InteractionSeconds:0.0}s hold)");
                    planted = plant.TimeSeconds;
                    plantingTeam = TeamOf(plant.Planter);
                    break;

                case ValorantGameplayEffectStarted started when includeAll:
                    if (started.Effect.Kind is ValorantGameplayEffectKind.SpikePlantInteraction or ValorantGameplayEffectKind.Interaction)
                    {
                        break; // reported on end, with its outcome
                    }

                    output.AppendLine(CultureInfo.InvariantCulture,
                        $"[{Clock(started.TimeSeconds)}]   + {Describe(started.Effect)} on {Who(started.Effect.Target)}" +
                        $"{By(started.Effect)}{Duration(started.Effect.DeclaredDuration)}{(started.Effect.TargetWasDead ? "  (target already dead)" : "")}");
                    break;

                // The coach view keeps plants and defuses; other effect lines are behind --all (what utility did to
                // others is on its USE line).
                case ValorantGameplayEffectEnded ended when includeAll ||
                                                            ended.Effect.Kind is ValorantGameplayEffectKind.SpikePlantInteraction or ValorantGameplayEffectKind.Interaction:
                    if (ended.Effect.Kind == ValorantGameplayEffectKind.SpikePlantInteraction)
                    {
                        var outcome = ended.Reason == ValorantGameplayEffectEndReason.RoundTransition
                            ? "cut off by round transition"
                            : ended.ActiveSeconds >= 3.9f ? "full plant" : "cancelled";
                        output.AppendLine(CultureInfo.InvariantCulture,
                            $"[{Clock(ended.TimeSeconds)}] plant key held {ended.ActiveSeconds:0.0}s by {Who(ended.Effect.Target)} ({outcome})");
                        break;
                    }

                    if (ended.Effect.Kind == ValorantGameplayEffectKind.Interaction &&
                        orbHolds.Any(orb => orb.ActorNetGuid == ended.Effect.Target.ActorNetGuid && Math.Abs(orb.TimeSeconds - ended.TimeSeconds) < 0.35f))
                    {
                        break; // printed as ULT ORB
                    }

                    if (ended.Effect.Kind == ValorantGameplayEffectKind.Interaction)
                    {
                        var interaction = Interaction(ended);
                        if (includeAll || !interaction.StartsWith("interact key", StringComparison.Ordinal))
                        {
                            output.AppendLine(CultureInfo.InvariantCulture, $"[{Clock(ended.TimeSeconds)}] {interaction}");
                        }

                        break;
                    }

                    var reason = ended.Reason == ValorantGameplayEffectEndReason.Removed ? "" : $" ({ended.Reason})";
                    output.AppendLine(CultureInfo.InvariantCulture,
                        $"[{Clock(ended.TimeSeconds)}]   - {Describe(ended.Effect)} on {Who(ended.Effect.Target)} after {ended.ActiveSeconds:0.0}s{reason}");
                    break;
            }
        }

        FlushLooseEffects(float.PositiveInfinity);
        AppendScoreboard(output, events, teams);
        return output.ToString();

        // Round clock of a moment in a summarised round: "1:32.1", "spike 0:41.2", or "buy".
        string RoundClock(ValorantRoundSummary summary, float time) =>
            summary.Plant is { } plant && time >= plant.TimeSeconds ? "spike " + Format(SpikeSeconds - (time - plant.TimeSeconds))
            : summary.LiveSeconds is { } start && time >= start ? Format(RoundSeconds - (time - start))
            : "buy";

        string PlaceOf(ValorantPlayerPlace place) =>
            place.Callout ?? (place.Position is { } position && ValorantCallouts.Nearest(level, position) is { } near ? "~" + near.Name : "?");

        void AppendSummary(ValorantRoundSummary summary)
        {
            var result = summary.Result is { } decided
                ? $"{(decided.WinningTeamNetGuid is { } winnerTeam && teams.TeamLetters.TryGetValue(winnerTeam, out var won) ? $"Team {won}" : decided.WinningTeamName ?? "?")} ({Side(decided.WinningRole)}) won by {Outcome(decided.Outcome)}"
                : "no result sent";
            output.AppendLine(CultureInfo.InvariantCulture, $"===== ROUND {summary.Round} SUMMARY: {result} =====");
            string KillText(ValorantKill kill) => $"{(kill.Killer is { } k ? Owner(k) : "?")} killed {Owner(kill.Victim)} ({RoundClock(summary, kill.TimeSeconds)})";
            if (summary.FirstBlood is { } first)
            {
                output.AppendLine(CultureInfo.InvariantCulture,
                    $"  first blood    {KillText(first.Kill)}{(first.TradedBy is { } trade ? $", traded by {Owner(trade.Killer!)} {trade.TimeSeconds - first.Kill.TimeSeconds:0.0}s later" : ", untraded")}");
            }

            // Players alive from team A's side: "5v5 -> 4v5 (1:32.1) -> ...".
            var aIsAttack = summary.Players.FirstOrDefault(p => TeamOf(p.Player) == 'A')?.Role == AresTeamRole.Attacker;
            string Count(ValorantRoundKill kill) => aIsAttack ? $"{kill.AttackersAlive}v{kill.DefendersAlive}" : $"{kill.DefendersAlive}v{kill.AttackersAlive}";
            var steps = summary.Kills.Where(kill => !kill.AfterRoundDecided).Select(kill => $"{Count(kill)} ({RoundClock(summary, kill.Kill.TimeSeconds)})").ToList();
            if (steps.Count > 0)
            {
                output.AppendLine(CultureInfo.InvariantCulture, $"  alive A v B    start -> {string.Join(" -> ", steps)}");
            }

            var trades = summary.Kills.Where(kill => kill.TradedBy is not null).Select(kill =>
                string.Create(CultureInfo.InvariantCulture, $"{Owner(kill.TradedBy!.Killer!)} traded {Owner(kill.Kill.Victim)} ({kill.TradedBy.TimeSeconds - kill.Kill.TimeSeconds:0.0}s)")).ToList();
            var untraded = summary.Kills.Where(kill => kill.TradedBy is null && !kill.AfterRoundDecided && kill.Kill.Killer?.Subject != kill.Kill.Victim.Subject)
                .Select(kill => $"{Owner(kill.Kill.Victim)} ({RoundClock(summary, kill.Kill.TimeSeconds)})").ToList();
            output.AppendLine($"  trades         {(trades.Count == 0 ? "none" : string.Join(", ", trades))}");
            output.AppendLine($"  untraded       {(untraded.Count == 0 ? "none" : string.Join(", ", untraded))}");
            foreach (var late in summary.Kills.Where(kill => kill.AfterRoundDecided))
            {
                output.AppendLine($"  after result   {KillText(late.Kill)}");
            }

            foreach (var revive in summary.Revives)
            {
                output.AppendLine($"  revived        {Owner(revive.Player)} ({RoundClock(summary, revive.TimeSeconds)})");
            }

            output.AppendLine(summary.Plant is { } plant
                ? $"  spike          planted {(plant.Location is { } at ? Where(level, at) : "?")} by {(plant.Planter is { } planter ? Owner(planter) : "?")} at {RoundClock(summary, plant.TimeSeconds)}" +
                  (summary.Defuser is { } defuser ? $", defused by {Owner(defuser)}" : "")
                : "  spike          not planted");
            foreach (var team in new[] { 'A', 'B' })
            {
                var members = summary.Players.Where(p => TeamOf(p.Player) == team).ToList();
                if (members.Count == 0)
                {
                    continue;
                }

                output.AppendLine(CultureInfo.InvariantCulture, $"  Team {team} ({Side(members[0].Role)})  kills  died      damage  utility");
                foreach (var player in members)
                {
                    var died = player.Died ? player.DeathTraded ? "traded" : "yes" : player.Deaths > 0 ? "revived" : "";
                    var utility = string.Join(", ", player.Utility.GroupBy(label => label).Select(g => g.Count() > 1 ? $"{g.Key} x{g.Count()}" : g.Key));
                    output.AppendLine(CultureInfo.InvariantCulture,
                        $"    {player.Player.Agent ?? "?",-12} {player.Kills,5}  {died,-8} {player.DamageDealt,6:0}  {utility}");
                }
            }

            foreach (var snapshot in summary.Snapshots)
            {
                var places = new[] { 'A', 'B' }.Select(team => $"{team}: " + string.Join(", ",
                    snapshot.Places.Where(place => TeamOf(place.Player) == team).Select(place => $"{place.Player.Agent} {PlaceOf(place)}")));
                output.AppendLine(CultureInfo.InvariantCulture,
                    $"  at {snapshot.Moment} ({RoundClock(summary, snapshot.TimeSeconds)}): {string.Join(" | ", places)}");
            }
        }

        // "B (5)" when every viewer is on one team, else "everyone (10)".
        string Audience(IReadOnlyList<ValorantActorRef> viewers)
        {
            var viewerTeams = viewers.Select(TeamOf).Distinct().ToList();
            return viewerTeams is [{ } only] ? $"{only} ({viewers.Count})" : $"everyone ({viewers.Count})";
        }

        // Victim's teammates: could they trade (the killer on screen with a clear line, at the kill or within the
        // window)? A clear line while looking elsewhere shows how far off they looked. Then who else saw the victim.
        string Sight(ValorantKillSightlines sight)
        {
            var victimTeam = TeamOf(sight.Kill.Victim);
            var trade = sight.Players.Where(p => TeamOf(p.Player) == victimTeam).Select(p =>
                Owner(p.Player) + (p.FirstSawKillerAfterSeconds is { } after
                    ? after <= 0 ? " (had sight)" : string.Create(CultureInfo.InvariantCulture, $" (after {after:0.0}s)")
                    : p.HasLineToKiller ? string.Create(CultureInfo.InvariantCulture, $" (clear line, looking {p.KillerOffCentreDegrees:0}° away)")
                    : p.KillerSmoke is { } smoke ? $" (no sight: {Owner(smoke.Smoke)}'s {smoke.Info.Ability} smoke)"
                    : p.KillerWall is { } wall ? $" (no sight: {Owner(wall.Wall)}'s {wall.Info.Ability} wall)"
                    : p.KillerBlocker is { } blocker ? $" (no sight: {blocker})" : " (no sight)")
                + (p.HasLineToKiller && p.FirstSawKillerAfterSeconds is > 0
                    ? string.Create(CultureInfo.InvariantCulture, $" [line at kill, looking {p.KillerOffCentreDegrees:0}° away]") : "")).ToList();
            var killerSide = sight.Players.Where(p => TeamOf(p.Player) != victimTeam && p.SeesVictim).Select(p => Owner(p.Player)).ToList();
            return $"trade ({ValorantKillSightlines.TradeWindowSeconds:0}s): {(trade.Count == 0 ? "nobody alive" : string.Join(", ", trade))}" +
                   (killerSide.Count == 0 ? "" : $" | victim also in sight of: {string.Join(", ", killerSide)}");
        }

        char? TeamOf(ValorantActorRef? actor) =>
            actor?.Subject is { } subject && teams.Players.TryGetValue(subject, out var player) ? player.Team : null;

        // Defusing: 3.5 s saves half; after that, another 3.5 s finishes. Only the non-planting team can defuse.
        string Interaction(ValorantGameplayEffectEnded ended)
        {
            var who = Who(ended.Effect.Target);
            var held = ended.ActiveSeconds;
            var team = TeamOf(ended.Effect.Target);
            if (planted is null || team is null || team == plantingTeam)
            {
                return $"interact key held {held:0.0}s by {who}";
            }

            string outcome;
            if (ended.Reason == ValorantGameplayEffectEndReason.RoundTransition)
            {
                outcome = "cut off by round end";
            }
            else if (held >= 6.9f || (defuseHalfSaved && held >= 3.4f))
            {
                outcome = "full defuse";
            }
            else if (held >= 3.4f)
            {
                outcome = "half saved (50%)";
                defuseHalfSaved = true;
            }
            else
            {
                outcome = defuseHalfSaved ? "released, half still saved" : "released";
            }

            return $"defuse key held {held:0.0}s by {who} ({outcome}; started {FormatReplay(ended.Effect.StartedAtSeconds)})";
        }

        string By(ValorantGameplayEffect effect)
        {
            if (effect.Ability is { } ability)
            {
                return (effect.Instigator is { } caster ? $"  by {Who(caster)}" : "") + $" via {ability.Label}";
            }

            var via = new[] { effect.EffectCauser, effect.SourceObject }
                .Where(reference => reference is { NetGuid: > 0 })
                .Select(reference => Pretty(ShortName(reference!.Value.Path)))
                .Where(name => name.Length > 0)
                .Distinct()
                .ToArray();
            var by = effect.Instigator is { } instigator ? $"  by {Who(instigator)}" : "";
            return via.Length == 0 ? by : $"{by} via {string.Join(" / ", via)}";
        }
    }

    /// <summary>The game's final scoreboard: each player's last K/D/A and combat score, ACS over the rounds decided.</summary>
    private static void AppendScoreboard(StringBuilder output, IReadOnlyList<ReplayEvent> events, TeamSplit teams)
    {
        var lines = events.OfType<ValorantScoreboardUpdated>()
            .Where(line => line.Subject is not null)
            .GroupBy(line => line.Subject!)
            .Select(group => group.Last())
            .ToList();
        if (lines.Count == 0)
        {
            return;
        }

        var rounds = Math.Max(1, events.OfType<ValorantRoundDecided>().Select(decided => decided.RoundNumber).DefaultIfEmpty().Max());
        var wins = events.OfType<ValorantTeamUpdated>()
            .GroupBy(update => update.Team.TeamNetGuid)
            .ToDictionary(group => group.Key, group => group.Last().Team.Wins);
        output.AppendLine().AppendLine(CultureInfo.InvariantCulture,
            $"===== SCOREBOARD (the game's totals; ACS over {rounds} rounds) =====");
        foreach (var letter in new[] { 'A', 'B' })
        {
            var teamWins = teams.TeamLetters.Where(team => team.Value == letter).Select(team => wins.GetValueOrDefault(team.Key)).FirstOrDefault();
            output.AppendLine(CultureInfo.InvariantCulture, $"Team {letter}  {teamWins} rounds won");
            var players = lines
                .Where(line => teams.Players.TryGetValue(line.Subject!, out var player) && player.Team == letter)
                .OrderByDescending(line => line.Score);
            foreach (var line in players)
            {
                var agent = teams.Players[line.Subject!].Agent;
                output.AppendLine(CultureInfo.InvariantCulture,
                    $"  {agent,-10} ({line.Subject![..8]})  {line.Kills,2} / {line.Deaths,2} / {line.Assists,2}   score {line.Score,5}   ACS {line.Score / (float)rounds,5:0}");
            }
        }
    }

    /// <summary>
    /// Each team's buy at the barrier drop: buy type and loadout value, then per player the gear carried (who paid
    /// for a dropped item, which were kept from last round) and credits at buy start -> left.
    /// </summary>
    private static void AppendEconomy(StringBuilder output, IEnumerable<ValorantPlayerLoadout> loadouts, TeamSplit teams, int round)
    {
        var players = loadouts
            .Where(loadout => loadout.Player.Subject is { } subject && teams.Players.ContainsKey(subject))
            .Select(loadout => (Loadout: loadout, Player: teams.Players[loadout.Player.Subject!]))
            .ToList();
        foreach (var team in new[] { 'A', 'B' })
        {
            var members = players.Where(p => p.Player.Team == team).ToList();
            if (members.Count == 0)
            {
                continue;
            }

            var value = members.Sum(p => p.Loadout.LoadoutValue);
            var left = members.Sum(p => p.Loadout.CreditsLeft ?? 0);
            var type = round is 1 or 13 ? "pistol round" : ValorantBuyTypes.FromTeamLoadoutValue(value).Label();
            output.AppendLine(CultureInfo.InvariantCulture,
                $"      economy   Team {team}: {type} (loadout value {value:N0}, {left:N0} credits left)");
            foreach (var (loadout, player) in members)
            {
                var gear = new[] { loadout.Primary, loadout.Sidearm, loadout.Armor }
                    .Where(item => item is not null)
                    .Select(item => item!.Item.Name + Provenance(item!, loadout.Player))
                    .ToList();
                output.AppendLine(CultureInfo.InvariantCulture,
                    $"                {player.Agent,-10} {(gear.Count == 0 ? "nothing" : string.Join(", ", gear)),-58} " +
                    $"credits {loadout.CreditsAtRoundStart?.ToString("N0", CultureInfo.InvariantCulture) ?? "?"} -> " +
                    $"{loadout.CreditsLeft?.ToString("N0", CultureInfo.InvariantCulture) ?? "?"}");
            }
        }

        string Provenance(ValorantLoadoutItem item, ValorantActorRef holder)
        {
            if (item.Item.Cost == 0)
            {
                return "";
            }

            if (!item.BoughtThisRound)
            {
                return " (kept)";
            }

            return item.BoughtBy?.Subject is { } buyer && buyer != holder.Subject && teams.Players.TryGetValue(buyer, out var payer)
                ? $" (dropped by {payer.Agent} {payer.Team})"
                : "";
        }
    }

    /// <summary>Each player's ult points when the barriers drop, per team.</summary>
    private static void AppendUltPoints(StringBuilder output, IReadOnlyDictionary<uint, int> ultPoints,
        IReadOnlyDictionary<uint, string> subjectByPlayerState, TeamSplit teams)
    {
        var players = subjectByPlayerState
            .Where(entry => teams.Players.ContainsKey(entry.Value))
            .Select(entry => (Player: teams.Players[entry.Value], Points: ultPoints.GetValueOrDefault(entry.Key)))
            .ToList();
        if (players.Count == 0)
        {
            return;
        }

        var line = string.Join("   ", new[] { 'A', 'B' }.Select(team => $"{team}: " + string.Join(", ",
            players.Where(p => p.Player.Team == team).Select(p => $"{p.Player.Agent} {p.Points}"))));
        output.AppendLine(CultureInfo.InvariantCulture, $"      ult points  {line}");
    }

    /// <summary>A player's movement on their last tick, e.g. <c>moving 540 (W+D), crouched</c> or <c>still</c>.</summary>
    /// <summary>A map point by its nearest callout (an estimate: callouts are points) and its coordinates.</summary>
    internal static string Where(string? level, FVector location) =>
        string.Create(CultureInfo.InvariantCulture,
            $"{(ValorantCallouts.Nearest(level, location) is { } near ? $"near {near.Name} " : "")}({location.X:0}, {location.Y:0})");

    private static string Motion(ValorantPlayerMovement move)
    {
        var velocity = move.Velocity;
        var speed = velocity is { } v ? Math.Sqrt(v.X * v.X + v.Y * v.Y) : 0;
        var text = speed < 10 ? "still" : string.Create(CultureInfo.InvariantCulture, $"moving {speed:0}");
        if (move.Keys != ValorantMovementKeys.None)
        {
            text += $" ({Keys(move.Keys)})";
        }

        if (velocity is { Z: not 0 })
        {
            text += ", in the air";
        }

        if (move.IsCrouching)
        {
            text += ", crouched";
        }
        else if (move.IsWalking)
        {
            text += ", walking";
        }

        return text;
    }

    internal static string Keys(ValorantMovementKeys keys) => string.Join("+", new[]
    {
        (ValorantMovementKeys.Forward, "W"), (ValorantMovementKeys.Left, "A"), (ValorantMovementKeys.Back, "S"),
        (ValorantMovementKeys.Right, "D"),
    }.Where(key => keys.HasFlag(key.Item1)).Select(key => key.Item2));

    internal static string UltCause(ValorantUltPointCause cause) => cause switch
    {
        ValorantUltPointCause.Kill => "kill",
        ValorantUltPointCause.Death => "death",
        ValorantUltPointCause.UltOrb => "orb",
        ValorantUltPointCause.SpikePlanted => "plant",
        ValorantUltPointCause.SpikeDefused => "defuse",
        ValorantUltPointCause.UltUsed => "ult used",
        ValorantUltPointCause.LateDeathReward => "death point given at round start",
        ValorantUltPointCause.HalfTimeReset => "half-time reset",
        ValorantUltPointCause.OvertimeReset => "overtime: cost - 3",
        _ => "unknown cause",
    };

    internal static string Side(AresTeamRole? role) => role switch
    {
        AresTeamRole.Attacker => "attack",
        AresTeamRole.Defender => "defence",
        _ => "?",
    };

    internal static string Outcome(AresRoundOutcome? outcome) => outcome switch
    {
        AresRoundOutcome.Elimination => "elimination",
        AresRoundOutcome.Defuse => "defuse",
        AresRoundOutcome.Detonate => "detonation",
        AresRoundOutcome.TimeExpired => "time running out",
        AresRoundOutcome.Surrendered => "surrender",
        { } other => other.ToString(),
        null => "?",
    };

        private static string Describe(ValorantGameplayEffect effect) => effect.Kind switch
    {
        ValorantGameplayEffectKind.AssistEligible => $"assist-eligible [{effect.AssistCategory}]",
        ValorantGameplayEffectKind.AssistGraceWindow => $"assist grace window [{effect.AssistCategory}]",
        _ when effect.Info is { } info => $"{info.Label} [{effect.EffectName}]",
        _ => effect.EffectName,
    };

    private static string Duration(float? seconds) => seconds switch
    {
        null => "",
        < 0 => "",
        0 => "",
        { } value => $"  ({value:0.#}s)",
    };

    /// <summary>" with Vandal", " with Shock Bolt (Q)"; empty when the replay names no source.</summary>
    private static string With(ValorantDamageSource? source) => source is null ? "" : $" with {source.Label}";

    private static string Region(EAresRegionalDamage? region) => region switch
    {
        EAresRegionalDamage.RegionalDamage_Headshot => " (head)",
        EAresRegionalDamage.RegionalDamage_Legshot => " (legs)",
        EAresRegionalDamage.RegionalDamage_Normal => " (body)",
        _ => "",
    };

    /// <summary><c>/Game/X/Ability_Foo.Default__Ability_Foo_C</c> becomes <c>Ability_Foo</c>.</summary>
    internal static string ShortName(string? path)
    {
        if (string.IsNullOrEmpty(path))
        {
            return "";
        }

        var name = path[(path.LastIndexOfAny(['.', '/']) + 1)..].Replace("Default__", "", StringComparison.Ordinal);
        return name.EndsWith("_C", StringComparison.Ordinal) ? name[..^2] : name;
    }

    /// <summary>An ability object as its ability and role, e.g. <c>Shear (Q) wall raised</c>; other classes as <see cref="Pretty"/>.</summary>
    internal static string Thing(string? className) => ValorantAbilities.FindObject(className) is { } known
        ? known.Ability.Label + (known.Note is { } note ? $" {note}" : "")
        : Pretty(className);

    internal static string FormatReplay(float seconds)
    {
        var clamped = TimeSpan.FromSeconds(Math.Max(0, seconds));
        return clamped.TotalHours >= 1 ? clamped.ToString(@"h\:mm\:ss", CultureInfo.InvariantCulture) : clamped.ToString(@"m\:ss", CultureInfo.InvariantCulture);
    }

    internal static string Pretty(string? className) => className is null
        ? "?"
        : className.Replace("Default__", "", StringComparison.Ordinal).Replace("Pawn_", "", StringComparison.Ordinal);

    internal static string Format(float seconds)
    {
        var clamped = Math.Max(0, seconds);
        return string.Create(CultureInfo.InvariantCulture, $"{(int)clamped / 60}:{clamped % 60:00.0}");
    }

    private sealed class CollectingSink(List<ReplayEvent> events) : IReplayEventSink
    {
        public void Emit(ReplayEvent replayEvent) => events.Add(replayEvent);
    }
}

/// <summary>Splits players into two teams from who killed whom (kills are almost always between enemies).</summary>
internal sealed record TeamSplit(IReadOnlyDictionary<string, (char Team, string Agent)> Players, int Agreeing, int Contradicting)
{
    /// <summary>True when the teams come from the game's team states rather than from kills.</summary>
    public bool FromGameState { get; init; }

    /// <summary>Team actor to letter, when known from the game state.</summary>
    public IReadOnlyDictionary<uint, char> TeamLetters { get; init; } = new Dictionary<uint, char>();

    /// <summary>
    /// Teams from <see cref="ValorantPlayerTeamAssigned"/> and each team's starting side: A started on defence, B on
    /// attack. Null when the replay has no team states.
    /// </summary>
    public static TeamSplit? FromGame(IReadOnlyList<ReplayEvent> events)
    {
        var letters = new Dictionary<uint, char>();
        foreach (var team in events.OfType<ValorantTeamUpdated>().Select(update => update.Team))
        {
            if (team.InitialRole is AresTeamRole.Defender or AresTeamRole.Attacker)
            {
                letters[team.TeamNetGuid] = team.InitialRole == AresTeamRole.Defender ? 'A' : 'B';
            }
        }

        var agents = new Dictionary<string, string>();
        foreach (var actor in events.OfType<ValorantDamageDealt>().SelectMany(hit => new[] { hit.Attacker, hit.Victim }))
        {
            if (actor is { IsPlayerCharacter: true, Subject: { } subject, Agent: { } agent } &&
                !(actor.ClassName?.Contains("PostDeath", StringComparison.Ordinal) ?? false))
            {
                agents[subject] = agent;
            }
        }

        var players = new Dictionary<string, (char Team, string Agent)>();
        foreach (var assigned in events.OfType<ValorantPlayerTeamAssigned>())
        {
            if (assigned.Subject is { } subject && letters.TryGetValue(assigned.TeamNetGuid, out var letter))
            {
                players[subject] = (letter, agents.GetValueOrDefault(subject, "?"));
            }
        }

        return players.Count == 0 ? null : new TeamSplit(players, 0, 0) { FromGameState = true, TeamLetters = letters };
    }

    /// <summary>Swaps labels so the first planter's team (first-half attackers) is B and the other team is A.</summary>
    public TeamSplit LabelAttackersAsB(string? firstPlanterSubject)
    {
        if (firstPlanterSubject is null || !Players.TryGetValue(firstPlanterSubject, out var planter) || planter.Team == 'B')
        {
            return this;
        }

        return this with
        {
            Players = Players.ToDictionary(p => p.Key, p => (p.Value.Team == 'A' ? 'B' : 'A', p.Value.Agent)),
        };
    }

    public static TeamSplit FromKills(IEnumerable<ValorantKill> kills)
    {
        var edges = new Dictionary<(string, string), int>();
        var agents = new Dictionary<string, string>();
        foreach (var kill in kills)
        {
            if (kill.Killer?.Subject is not { } killer || kill.Victim.Subject is not { } victim || killer == victim)
            {
                continue;
            }

            agents[killer] = kill.Killer.Agent ?? "?";
            agents[victim] = kill.Victim.Agent ?? "?";
            edges[(killer, victim)] = edges.GetValueOrDefault((killer, victim)) + 1;
        }

        var neighbours = new Dictionary<string, List<string>>();
        foreach (var (a, b) in edges.Keys)
        {
            (neighbours.TryGetValue(a, out var la) ? la : neighbours[a] = []).Add(b);
            (neighbours.TryGetValue(b, out var lb) ? lb : neighbours[b] = []).Add(a);
        }

        var team = new Dictionary<string, char>();
        foreach (var start in neighbours.Keys.OrderBy(key => key, StringComparer.Ordinal))
        {
            if (team.ContainsKey(start))
            {
                continue;
            }

            team[start] = 'A';
            var queue = new Queue<string>([start]);
            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                foreach (var other in neighbours[current].Where(other => !team.ContainsKey(other)))
                {
                    team[other] = team[current] == 'A' ? 'B' : 'A';
                    queue.Enqueue(other);
                }
            }
        }

        var agreeing = edges.Where(edge => team[edge.Key.Item1] != team[edge.Key.Item2]).Sum(edge => edge.Value);
        // Kills alone cannot say which side is which; callers relabel with LabelAttackersAsB.
        var contradicting = edges.Sum(edge => edge.Value) - agreeing;
        return new TeamSplit(
            team.ToDictionary(entry => entry.Key, entry => (entry.Value, agents[entry.Key])),
            agreeing,
            contradicting);
    }
}
