using System.Text.Encodings.Web;
using System.Text.Json;
using Replay.Models.Events;
using Replay.Models.Unreal;
using Replay.Valorant;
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

namespace CliReader.Timeline;

/// <summary>
/// The coach view of the timeline as JSON lines: one object per line, in replay order. The first line
/// (<c>match</c>) names the map and every player once (<c>"Jett A"</c> with team and PUUID); later lines refer to
/// players by that name. Every event line carries <c>t</c> (replay seconds), <c>round</c>, <c>phase</c>
/// (<c>buy</c>, <c>live</c>, <c>spike</c>) and <c>clock</c> (the round timer, or the spike timer after a plant).
/// </summary>
internal sealed partial class TimelineJsonWriter
{
    private static readonly JsonWriterOptions WriterOptions = new()
    {
        Indented = false,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping, // a file for programs and LLMs, never embedded in HTML
    };

    private readonly Stream _stream;
    private readonly ValorantReplayReadResult _result;
    private readonly IReadOnlyList<ReplayEvent> _events;
    private readonly bool _includeAll;
    private readonly TeamSplit _teams;
    private readonly string? _level;
    private readonly Dictionary<uint, string?> _callouts = [];
    private readonly Dictionary<uint, ValorantPlayerMovement> _lastMovement = [];
    private readonly Dictionary<uint, float> _tabletOpened = [];

    private int _round;
    private float? _live;
    private float? _planted;

    private TimelineJsonWriter(Stream stream, ValorantReplayReadResult result, IReadOnlyList<ReplayEvent> events, bool includeAll)
    {
        _stream = stream;
        _result = result;
        _events = events;
        _includeAll = includeAll;
        _teams = TeamSplit.FromGame(events) ??
                 TeamSplit.FromKills(events.OfType<ValorantKill>())
                     .LabelAttackersAsB(events.OfType<ValorantSpikePlanted>().FirstOrDefault()?.Planter?.Subject);
        _level = result.Metadata.ReplayHeader.LevelNamesAndTimes.Select(entry => entry.LevelName).FirstOrDefault();
    }

    /// <summary>Writes the match as JSON lines to <paramref name="stream"/>.</summary>
    public static void Write(Stream stream, ValorantReplayReadResult result, IReadOnlyList<ReplayEvent> events, bool includeAll) =>
        new TimelineJsonWriter(stream, result, events, includeAll).Write();

    private void Write()
    {
        WriteMatch();
        var subjectByPlayerState = _events.OfType<ValorantPlayerTeamAssigned>()
            .Where(assigned => assigned.Subject is not null)
            .GroupBy(assigned => assigned.PlayerStateNetGuid)
            .ToDictionary(group => group.Key, group => group.Last().Subject!);
        var ultPoints = new Dictionary<uint, int>();
        var loadoutsByTime = _events.OfType<ValorantPlayerLoadout>().ToLookup(loadout => loadout.TimeSeconds);
        var sightByKill = _events.OfType<ValorantKillSightlines>().ToDictionary(sight => sight.Kill);
        var smokeEnds = _events.OfType<ValorantSmokeEnded>().ToDictionary(ended => ended.Smoke.ActorNetGuid + ":" + ended.DeployedAtSeconds);
        var walls = _events.OfType<ValorantWallSegmentAdded>().GroupBy(w => (w.Wall.ActorNetGuid, w.WallNumber))
            .ToDictionary(g => g.First(), g => g.ToList());
        var duelByKill = new Dictionary<ValorantKill, ValorantDuel>(ReferenceEqualityComparer.Instance);
        foreach (var duel in _events.OfType<ValorantDuel>())
        {
            if (duel.Kill is { } duelKill)
            {
                duelByKill.TryAdd(duelKill, duel);
            }
        }

        var openFights = _events.OfType<ValorantDuel>().Where(duel => duel.Kill is null)
            .GroupBy(duel => TimelineRunner.FightKey(duel.TimeSeconds, duel.Opener.Player.ActorNetGuid, duel.Other.Player.ActorNetGuid))
            .ToDictionary(group => group.Key, group => group.ToList());
        var outcomesByUse = new Dictionary<ValorantUtilityUsed, List<ValorantUtilityEffect>>(ReferenceEqualityComparer.Instance);
        var looseEffects = new List<ValorantUtilityEffect>();
        foreach (var utilityEffect in _events.OfType<ValorantRoundSummary>().SelectMany(summary => summary.UtilityEffects))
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
        void FlushLooseEffects(float until)
        {
            while (nextLoose < looseEffects.Count && looseEffects[nextLoose].TimeSeconds <= until)
            {
                var first = looseEffects[nextLoose];
                var group = looseEffects.Skip(nextLoose).TakeWhile(effect =>
                    effect.TimeSeconds - first.TimeSeconds <= 1 &&
                    effect.Caster?.ActorNetGuid == first.Caster?.ActorNetGuid && effect.Ability?.Name == first.Ability?.Name).ToList();
                nextLoose += group.Count;
                Line("effect", first.TimeSeconds, json =>
                {
                    Player(json, "player", first.Caster);
                    Ability(json, first.Ability);
                    Effects(json, group);
                });
            }
        }

        ValorantRoundPhase? lastPhase = null;
        var lastPhaseTime = float.NegativeInfinity;
        foreach (var replayEvent in _events)
        {
            FlushLooseEffects(replayEvent.TimeSeconds);
            switch (replayEvent)
            {
                case ValorantRoundSummary summary:
                    WriteSummary(summary);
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
                            _live = null;
                            _planted = null;
                            Line("buy_phase", phase.TimeSeconds, _ => { });
                            break;
                        case ValorantRoundPhase.RoundLive:
                            _round++;
                            _live = phase.TimeSeconds;
                            Line("barrier_drop", phase.TimeSeconds, json =>
                            {
                                json.WriteStartObject("ult_points");
                                foreach (var (state, subject) in subjectByPlayerState)
                                {
                                    if (_teams.Players.TryGetValue(subject, out var player))
                                    {
                                        json.WriteNumber(Name(player), ultPoints.GetValueOrDefault(state));
                                    }
                                }

                                json.WriteEndObject();
                                Economy(json, loadoutsByTime[phase.TimeSeconds]);
                            });
                            break;
                        case ValorantRoundPhase.RoundEnded:
                            Line("round_transition", phase.TimeSeconds, _ => { });
                            break;
                    }

                    break;

                case ValorantPlayerRegionChanged regionChanged:
                    _callouts[regionChanged.Player.ActorNetGuid] = regionChanged.Callout;
                    if (_includeAll)
                    {
                        Line("place", regionChanged.TimeSeconds, json =>
                        {
                            Player(json, "player", regionChanged.Player);
                            json.WriteString("callout", regionChanged.Callout);
                        });
                    }

                    break;

                case ValorantPlayerMovement movement:
                    _lastMovement[movement.Player.ActorNetGuid] = movement;
                    break;

                case ValorantPlayerRevealed { IsTeleport: false } revealed:
                    Line("reveal", revealed.TimeSeconds, json =>
                    {
                        Player(json, "target", revealed.Target);
                        var viewerTeams = revealed.Viewers.Select(TeamOf).Distinct().ToList();
                        json.WriteString("shown_to", viewerTeams is [{ } only] ? $"team {only}" : "everyone");
                        json.WriteNumber("viewers", revealed.Viewers.Count);
                        if (revealed.Cause is { } cause)
                        {
                            Player(json, "by", cause.Instigator);
                            Ability(json, cause.Ability);
                        }
                    });
                    break;

                case ValorantSmokeDeployed smoke:
                    Line("smoke", smoke.TimeSeconds, json =>
                    {
                        Player(json, "player", smoke.Smoke);
                        json.WriteString("ability", $"{smoke.Info.Ability} ({smoke.Info.Key})");
                        if (smoke.Info.IsFake)
                        {
                            json.WriteBoolean("fake", true);
                        }

                        if (smoke.Info.IsPostDeath)
                        {
                            json.WriteBoolean("cast_while_dead", true);
                        }

                        Location(json, "at", smoke.Location);
                        Number(json, "radius_m", smoke.Info.RadiusCm / 100, 2);
                        if (smokeEnds.TryGetValue(smoke.Smoke.ActorNetGuid + ":" + smoke.TimeSeconds, out var smokeEnd))
                        {
                            Number(json, "lasted_s", smokeEnd.DurationSeconds, 1);
                        }
                    });
                    break;

                case ValorantWallSegmentAdded segment when walls.TryGetValue(segment, out var wallSegments):
                    Line("wall", segment.TimeSeconds, json =>
                    {
                        var length = segment.Info.SegmentLengthCm + wallSegments.Zip(wallSegments.Skip(1),
                                (a, b) => Math.Sqrt(Math.Pow(b.Center.X - a.Center.X, 2) + Math.Pow(b.Center.Y - a.Center.Y, 2)))
                            .Where(step => step <= 2 * segment.Info.SegmentLengthCm).Sum();
                        Player(json, "player", segment.Wall);
                        json.WriteString("ability", $"{segment.Info.Ability} ({segment.Info.Key})");
                        Location(json, "from", segment.Center);
                        Location(json, "to", wallSegments[^1].Center);
                        Number(json, "length_m", length / 100, 1);
                        Number(json, "built_in_s", wallSegments[^1].TimeSeconds - segment.TimeSeconds, 1);
                        if (segment.Info.DurationSeconds is { } stands)
                        {
                            Number(json, "stands_s", stands, 0);
                        }
                        else
                        {
                            json.WriteBoolean("switched_by_caster", true);
                        }
                    });
                    break;

                case ValorantWallToggled toggled:
                    Line("wall_switch", toggled.TimeSeconds, json =>
                    {
                        Player(json, "player", toggled.Wall);
                        json.WriteString("ability", $"{toggled.Info.Ability} ({toggled.Info.Key})");
                        json.WriteBoolean("up", toggled.Up);
                        Number(json, toggled.Up ? "blocks_sight_after_s" : "blocks_sight_until_s",
                            toggled.Up ? toggled.Info.UpDelaySeconds : toggled.Info.DownDelaySeconds, 1);
                    });
                    break;

                case ValorantLastSeenSnapshot { Location: { } seenAt } lastSeen:
                    Line("last_seen_marker", lastSeen.TimeSeconds, json =>
                    {
                        Player(json, "player", lastSeen.Player);
                        Location(json, "at", seenAt);
                        if (lastSeen.Facing is { } f)
                        {
                            Number(json, "facing_deg", (Math.Atan2(f.Y, f.X) * 180 / Math.PI + 360) % 360, 0);
                        }
                    });
                    break;

                case ValorantKill kill:
                    WriteKill(kill, subjectByPlayerState, duelByKill.GetValueOrDefault(kill), sightByKill.GetValueOrDefault(kill));
                    break;

                case ValorantRoundDecided decided:
                    Line("round_decided", decided.TimeSeconds, json => Result(json, decided));
                    break;

                case ValorantMapObjectBroken broken:
                    Line("map_object_broken", broken.TimeSeconds, json =>
                    {
                        json.WriteString("object", ValorantMapObjects.Describe(_level, broken.MapObject.ClassName ?? "?"));
                        Player(json, "by", broken.Breaker);
                        if (ValorantMapObjects.Find(_level, broken.MapObject.ClassName)?.WhenBroken is { } dropped)
                        {
                            json.WriteString("result", dropped);
                        }
                    });
                    break;

                case ValorantDamageDealt { Killed: true, Victim.IsPlayerCharacter: false } destroyed:
                    Line("utility_destroyed", destroyed.TimeSeconds, json =>
                    {
                        Player(json, "owner", destroyed.Victim);
                        json.WriteString("object", TimelineRunner.Thing(destroyed.Victim.ClassName));
                        Player(json, "by", destroyed.Attacker);
                        Source(json, destroyed.Source);
                    });
                    break;

                case ValorantDamageDealt hit when !hit.Killed:
                    if (_includeAll)
                    {
                        Line("hit", hit.TimeSeconds, json =>
                        {
                            Player(json, "attacker", hit.Attacker);
                            Player(json, "victim", hit.Victim);
                            Number(json, "damage", hit.DamageTaken, 1);
                            Source(json, hit.Source);
                            Region(json, hit.Region);
                            Vitals(json, "victim_before", hit.VictimBefore);
                            Vitals(json, "victim_after", hit.VictimAfter);
                        });
                    }

                    // Duels without a kill are written at their last hit, so they sit in clock order.
                    if (hit.Attacker?.PlayerCharacterNetGuid is { } hitter &&
                        openFights.Remove(TimelineRunner.FightKey(hit.TimeSeconds, hitter, hit.Victim.ActorNetGuid), out var fights))
                    {
                        foreach (var duel in fights)
                        {
                            Line("fight", duel.TimeSeconds, json =>
                            {
                                json.WriteString("ending", duel.Loser is { } loser ? $"{Name(loser.Player)} died to someone else" : "no kill");
                                Fight(json, duel);
                            });
                        }
                    }

                    break;


                case ValorantSignatureProgressChanged progress:
                    Line("signature_progress", progress.TimeSeconds, json =>
                    {
                        json.WriteString("player", Name(progress.Utility));
                        Ability(json, progress.Ability);
                        json.WriteNumber("actor", progress.Utility.ActorNetGuid);
                        json.WriteNumber("progress", progress.Progress);
                    });
                    break;

                case ValorantAbilityCooldownChanged cooldown:
                    Line("ability_cooldown", cooldown.TimeSeconds, json =>
                    {
                        json.WriteString("player", Name(cooldown.Utility));
                        Ability(json, cooldown.Ability);
                        json.WriteNumber("actor", cooldown.Utility.ActorNetGuid);
                        json.WriteBoolean("active", cooldown.Active);
                        if (cooldown.Restarted) json.WriteBoolean("restarted", true);
                        if (cooldown.DurationSeconds is { } seconds) json.WriteNumber("duration", seconds);
                    });
                    break;

                case ValorantAbilitySnapshot snapshot:
                    Line("ability_snapshot", snapshot.TimeSeconds, json =>
                    {
                        json.WriteString("player", Name(snapshot.Player));
                        json.WriteString("agent", snapshot.Player.Agent);
                        json.WriteString("moment", snapshot.Moment switch
                        {
                            ValorantAbilityMoment.BarrierDrop => "barrier_drop",
                            ValorantAbilityMoment.Death => "death",
                            _ => "round_end",
                        });
                        json.WriteStartArray("abilities");
                        foreach (var balance in snapshot.Abilities)
                        {
                            json.WriteStartObject();
                            json.WriteString("ability", balance.Ability.Label);
                            if (balance.Ability.Name == "Devour") json.WriteString("shared_with", "Dismiss (E)");
                            json.WriteNumber("actor", balance.ActorNetGuid);
                            if (balance.Remaining is int count) json.WriteNumber("remaining", count);
                            if (balance.InferredInitialZero) json.WriteBoolean("inferred", true);
                            if (balance.CooldownActive is bool active) json.WriteBoolean("cooldown_active", active);
                            if (balance.CooldownStartedAt is float start) Number(json, "cooldown_start", start, 2);
                            if (balance.CooldownSeconds is double duration) json.WriteNumber("duration", duration);
                            if (balance.SignatureProgress is int value) json.WriteNumber("signature_progress", value);
                            if (balance.Fuel is double fuel) json.WriteNumber("fuel", Math.Round(fuel, 4));
                            json.WriteEndObject();
                        }
                        json.WriteEndArray();
                    });
                    break;

                case ValorantAbilityChargesChanged charges:
                    Line("ability_charges", charges.TimeSeconds, json =>
                    {
                        Player(json, "player", charges.Utility);
                        Ability(json, charges.Ability);
                        if (charges.Ability.Name == "Devour") json.WriteString("shared_with", "Dismiss (E)");
                        json.WriteNumber("actor", charges.Utility.ActorNetGuid);
                        if (charges.Previous is int previous)
                        {
                            json.WriteNumber("previous", previous);
                        }
                        json.WriteNumber("remaining", charges.Remaining);
                        if (charges.InferredInitialZero) json.WriteBoolean("inferred", true);
                        if (charges.TemporaryChargeGranted) json.WriteBoolean("temporary_grant", true);
                        if (charges.ChargesBoughtThisRound is int bought) json.WriteNumber("bought_this_round", bought);
                    });
                    break;

                case ValorantUtilityUsed used:
                    Line("use", used.TimeSeconds, json =>
                    {
                        Player(json, "player", used.Utility);
                        Ability(json, used.Ability);
                        if (used.Note is { } note)
                        {
                            json.WriteString("note", note);
                        }

                        if (used.Location is { } at)
                        {
                            Location(json, "at", at);
                        }

                        if (outcomesByUse.TryGetValue(used, out var outcomes))
                        {
                            Effects(json, outcomes);
                        }
                    });
                    break;

                case ValorantTabletUsed tablet:
                    WriteTablet(tablet);
                    break;

                case ValorantUltPointsChanged ult:
                    ultPoints[ult.PlayerStateNetGuid] = ult.Points;
                    if (_includeAll && subjectByPlayerState.TryGetValue(ult.PlayerStateNetGuid, out var ultSubject) &&
                        _teams.Players.TryGetValue(ultSubject, out var ultPlayer))
                    {
                        Line("ult_points", ult.TimeSeconds, json =>
                        {
                            json.WriteString("player", Name(ultPlayer));
                            json.WriteNumber("from", ult.PreviousPoints);
                            json.WriteNumber("to", ult.Points);
                            json.WriteString("cause", TimelineRunner.UltCause(ult.Cause));
                        });
                    }

                    break;

                case ValorantUltOrbTaken orb:
                    Line("ult_orb", orb.TimeSeconds, json => Player(json, "player", orb.Player));
                    break;

                case ValorantSpikePlanted plant:
                    Line("spike_planted", plant.TimeSeconds, json =>
                    {
                        Player(json, "player", plant.Planter);
                        if (plant.Location is { } at)
                        {
                            Location(json, "at", at);
                        }

                        if (plant.InteractionSeconds is { } hold)
                        {
                            Number(json, "hold_s", hold, 1);
                        }
                    });
                    _planted = plant.TimeSeconds;
                    break;

                case ValorantSpikeEvent spike:
                    WriteSpike(spike);
                    break;

                case ValorantSpikeAttempt attempt:
                    Line(attempt.IsDefuse ? "defuse_attempt" : "plant_attempt", attempt.TimeSeconds, json =>
                    {
                        Player(json, "player", attempt.Actor);
                        if (attempt.Actor.Agent is { } agent) json.WriteString("agent", agent);
                        Number(json, "started_at", attempt.StartedAtSeconds, 4);
                        Number(json, "ended_at", attempt.TimeSeconds, 4);
                        Number(json, "held_s", attempt.HeldSeconds, 4);
                        json.WriteString("outcome", TimelineRunner.SpikeOutcome(attempt));
                        if (attempt.Location is { } location) Location(json, "at", location);
                        if (attempt.Site is byte site) json.WriteNumber("site_index", site);
                        if (attempt.IsDefuse)
                        {
                            json.WriteBoolean("started_from_half", attempt.StartedFromHalf);
                            json.WriteBoolean("half_saved", attempt.HalfSaved);
                            if (attempt.HalfSavedAtSeconds is float half) Number(json, "half_at", half, 4);
                            if (attempt.ProgressSeconds is double progress) Number(json, "last_progress_s", progress, 4);
                        }
                    });
                    break;
            }
        }

        FlushLooseEffects(float.PositiveInfinity);
        WriteScoreboard();
    }

    private void WriteMatch()
    {
        var metadata = _result.Metadata;
        WriteObject(json =>
        {
            json.WriteString("type", "match");
            json.WriteString("map", ValorantMapObjects.MapName(_level));
            json.WriteString("level", _level);
            json.WriteString("version", metadata.ReplayVersion.Branch);
            Number(json, "length_s", metadata.ReplayInfo.LengthInMs / 1000.0, 0);
            json.WriteNumber("diagnostics", _result.TotalDiagnosticCount);
            json.WriteString("teams_from", _teams.FromGameState ? "game" : "kills");
            json.WriteString("team_a", "started on defence");
            json.WriteString("team_b", "started on attack");
            json.WriteString("clock", "round timer counting down from 1:40 at barrier drop; after a plant, the spike timer from 0:45");
            json.WriteStartArray("players");
            foreach (var (subject, player) in _teams.Players.OrderBy(p => p.Value.Team).ThenBy(p => p.Value.Agent, StringComparer.Ordinal))
            {
                json.WriteStartObject();
                json.WriteString("name", Name(player));
                json.WriteString("agent", player.Agent);
                json.WriteString("team", player.Team.ToString());
                json.WriteString("puuid", subject);
                json.WriteEndObject();
            }

            json.WriteEndArray();
        });
    }

    private void WriteKill(ValorantKill kill, IReadOnlyDictionary<uint, string> subjectByPlayerState, ValorantDuel? duel, ValorantKillSightlines? sight)
    {
        var credited = kill.KillCreditPlayerStateNetGuid is { } creditState &&
                       subjectByPlayerState.TryGetValue(creditState, out var creditSubject) &&
                       creditSubject != kill.Killer?.Subject &&
                       _teams.Players.TryGetValue(creditSubject, out var creditPlayer)
            ? Name(creditPlayer)
            : null;
        var detonation = kill.FinalHit.Source?.Kind == ValorantDamageSourceKind.Spike ||
                         (kill.Killer?.ActorNetGuid == kill.Victim.ActorNetGuid && credited is null &&
                          _planted is { } plantTime && kill.TimeSeconds - plantTime >= TimelineRunner.SpikeSeconds - 0.5f);
        Line("kill", kill.TimeSeconds, json =>
        {
            if (detonation)
            {
                json.WriteBoolean("spike_detonation", true);
            }
            else
            {
                Player(json, "killer", kill.Killer);
            }

            Player(json, "victim", kill.Victim);
            if (!detonation)
            {
                Source(json, kill.FinalHit.Source);
                Region(json, kill.FinalHit.Region);
            }

            if (credited is not null)
            {
                json.WriteString("credited_to", credited);
            }

            if (kill.Assists.Count > 0)
            {
                json.WriteStartArray("assists");
                foreach (var assist in kill.Assists)
                {
                    json.WriteStartObject();
                    json.WriteString("player", Name(assist.Player));
                    if (assist.Kind is not (ValorantAssistKind.Damage or ValorantAssistKind.Unknown))
                    {
                        json.WriteString("kind", assist.Kind.ToString().ToLowerInvariant());
                    }

                    if (assist.AssistingEquippable is { } via)
                    {
                        json.WriteString("via", TimelineRunner.Thing(TimelineRunner.ShortName(via.Path)));
                    }

                    json.WriteEndObject();
                }

                json.WriteEndArray();
            }

            Vitals(json, "killer_left", detonation ? null : kill.KillerVitals);
            if (duel is not null)
            {
                json.WriteStartObject("fight");
                Fight(json, duel);
                json.WriteEndObject();
            }

            if (!detonation && kill.Killer?.PlayerCharacterNetGuid is { } killerCharacter &&
                killerCharacter != kill.Victim.ActorNetGuid &&
                _lastMovement.TryGetValue(killerCharacter, out var killerMove) &&
                _lastMovement.TryGetValue(kill.Victim.ActorNetGuid, out var victimMove))
            {
                Motion(json, "killer_movement", killerCharacter, killerMove);
                Motion(json, "victim_movement", kill.Victim.ActorNetGuid, victimMove);
            }

            if (sight is not null)
            {
                Sight(json, sight);
            }
        });
    }

    private void WriteTablet(ValorantTabletUsed tablet)
    {
        switch (tablet.Action)
        {
            case ValorantTabletAction.Opened:
                _tabletOpened[tablet.Player.ActorNetGuid] = tablet.TimeSeconds;
                return;
            case ValorantTabletAction.Confirmed:
            case ValorantTabletAction.Cancelled:
                var opened = _tabletOpened.Remove(tablet.Player.ActorNetGuid, out var openedAt) ? openedAt : (float?)null;
                Line("tablet", tablet.TimeSeconds, json =>
                {
                    Player(json, "player", tablet.Player);
                    Ability(json, tablet.Ability);
                    json.WriteString("action", tablet.Action == ValorantTabletAction.Confirmed ? "confirmed" : "cancelled");
                    if (tablet.Action == ValorantTabletAction.Confirmed)
                    {
                        json.WriteStartArray("targets");
                        foreach (var location in tablet.Locations)
                        {
                            Location(json, null, location);
                        }

                        json.WriteEndArray();
                    }

                    if (opened is { } start)
                    {
                        Number(json, "seconds_on_map", tablet.TimeSeconds - start, 1);
                    }
                });
                return;
        }
    }

    /// <summary>Defusing: 3.5 s saves half; after that, another 3.5 s finishes. Only the non-planting team can defuse.</summary>
    private void WriteSpike(ValorantSpikeEvent spike)
    {
        var type = spike.Action switch
        {
            ValorantSpikeAction.OnGround => "spike_ground",
            ValorantSpikeAction.PickedUp => "spike_pickup",
            ValorantSpikeAction.Dropped => "spike_drop",
            ValorantSpikeAction.PlantStarted => "plant_start",
            ValorantSpikeAction.DefuseStarted => "defuse_start",
            ValorantSpikeAction.HalfSaved => "defuse_half",
            ValorantSpikeAction.Exploded => "spike_exploded",
            _ => throw new ArgumentOutOfRangeException(nameof(spike)),
        };
        Line(type, spike.TimeSeconds, json =>
        {
            Player(json, "player", spike.Actor);
            if (spike.Actor?.Agent is { } agent) json.WriteString("agent", agent);
            Number(json, "replay_s", spike.TimeSeconds, 4);
            if (spike.Location is { } at) Location(json, "at", at);
            if (spike.Site is byte site) json.WriteNumber("site_index", site);
            if (spike.CarrierKilled) json.WriteBoolean("carrier_killed", true);
            if (spike.ProgressSeconds is double progress)
            {
                Number(json, "progress_s", progress, 4);
                json.WriteBoolean("half_saved", spike.HalfSaved);
            }
        });
    }

    private void WriteSummary(ValorantRoundSummary summary)
    {
        Line("round_summary", summary.TimeSeconds, json =>
        {
            json.WriteNumber("summary_of_round", summary.Round);
            if (summary.Result is { } decided)
            {
                json.WriteStartObject("result");
                Result(json, decided);
                json.WriteEndObject();
            }

            json.WriteStartArray("kills");
            foreach (var kill in summary.Kills)
            {
                json.WriteStartObject();
                json.WriteString("clock", RoundClock(summary, kill.Kill.TimeSeconds));
                Player(json, "killer", kill.Kill.Killer);
                Player(json, "victim", kill.Kill.Victim);
                if (kill.FirstBlood)
                {
                    json.WriteBoolean("first_blood", true);
                }

                if (kill.TradedBy is { } trade)
                {
                    json.WriteStartObject("traded_by");
                    Player(json, "player", trade.Killer);
                    Number(json, "after_s", trade.TimeSeconds - kill.Kill.TimeSeconds, 1);
                    json.WriteEndObject();
                }

                if (kill.IsTrade)
                {
                    json.WriteBoolean("is_trade", true);
                }

                if (kill.AfterRoundDecided)
                {
                    json.WriteBoolean("after_result", true);
                }

                var aAttacks = summary.Players.FirstOrDefault(p => TeamOf(p.Player) == 'A')?.Role == AresTeamRole.Attacker;
                json.WriteString("alive_a_v_b", aAttacks
                    ? $"{kill.AttackersAlive}v{kill.DefendersAlive}"
                    : $"{kill.DefendersAlive}v{kill.AttackersAlive}");
                json.WriteEndObject();
            }

            json.WriteEndArray();
            if (summary.Revives.Count > 0)
            {
                json.WriteStartArray("revives");
                foreach (var revive in summary.Revives)
                {
                    json.WriteStartObject();
                    Player(json, "player", revive.Player);
                    json.WriteString("clock", RoundClock(summary, revive.TimeSeconds));
                    json.WriteEndObject();
                }

                json.WriteEndArray();
            }

            if (summary.Plant is { } plant)
            {
                json.WriteStartObject("spike");
                Player(json, "planted_by", plant.Planter);
                json.WriteString("clock", RoundClock(summary, plant.TimeSeconds));
                if (plant.Location is { } at)
                {
                    Location(json, "at", at);
                }

                Player(json, "defused_by", summary.Defuser);
                json.WriteEndObject();
            }

            json.WriteStartArray("players");
            foreach (var player in summary.Players.OrderBy(p => TeamOf(p.Player)))
            {
                json.WriteStartObject();
                Player(json, "player", player.Player);
                json.WriteString("side", TimelineRunner.Side(player.Role));
                json.WriteNumber("kills", player.Kills);
                json.WriteNumber("deaths", player.Deaths);
                json.WriteString("end", player.Died ? player.DeathTraded ? "died, traded" : "died" : player.Deaths > 0 ? "revived" : "alive");
                Number(json, "damage_dealt", player.DamageDealt, 0);
                Number(json, "damage_taken", player.DamageTaken, 0);
                if (player.Loadout is { } loadout)
                {
                    json.WriteNumber("loadout_value", loadout.LoadoutValue);
                }

                json.WriteStartArray("utility");
                foreach (var label in player.Utility)
                {
                    json.WriteStringValue(label);
                }

                json.WriteEndArray();
                json.WriteEndObject();
            }

            json.WriteEndArray();
            json.WriteStartArray("positions");
            foreach (var snapshot in summary.Snapshots)
            {
                json.WriteStartObject();
                json.WriteString("moment", snapshot.Moment);
                json.WriteString("clock", RoundClock(summary, snapshot.TimeSeconds));
                json.WriteStartObject("places");
                foreach (var place in snapshot.Places.OrderBy(p => TeamOf(p.Player)))
                {
                    json.WriteString(Name(place.Player), place.Callout ??
                        (place.Position is { } position && ValorantCallouts.Nearest(_level, position) is { } near ? "~" + near.Name : null));
                }

                json.WriteEndObject();
                json.WriteEndObject();
            }

            json.WriteEndArray();
        });
    }

    private void WriteScoreboard()
    {
        var lines = _events.OfType<ValorantScoreboardUpdated>()
            .Where(line => line.Subject is not null && _teams.Players.ContainsKey(line.Subject))
            .GroupBy(line => line.Subject!)
            .Select(group => group.Last())
            .ToList();
        if (lines.Count == 0)
        {
            return;
        }

        var rounds = Math.Max(1, _events.OfType<ValorantRoundDecided>().Select(decided => decided.RoundNumber).DefaultIfEmpty().Max());
        var wins = _events.OfType<ValorantTeamUpdated>()
            .GroupBy(update => update.Team.TeamNetGuid)
            .ToDictionary(group => group.Key, group => group.Last().Team.Wins);
        WriteObject(json =>
        {
            json.WriteString("type", "scoreboard");
            json.WriteNumber("rounds", rounds);
            json.WriteStartObject("rounds_won");
            foreach (var letter in new[] { 'A', 'B' })
            {
                json.WriteNumber(letter.ToString(), _teams.TeamLetters.Where(team => team.Value == letter)
                    .Select(team => wins.GetValueOrDefault(team.Key)).FirstOrDefault());
            }

            json.WriteEndObject();
            json.WriteStartArray("players");
            foreach (var line in lines.OrderBy(line => _teams.Players[line.Subject!].Team).ThenByDescending(line => line.Score))
            {
                json.WriteStartObject();
                json.WriteString("player", Name(_teams.Players[line.Subject!]));
                json.WriteNumber("kills", line.Kills);
                json.WriteNumber("deaths", line.Deaths);
                json.WriteNumber("assists", line.Assists);
                json.WriteNumber("score", line.Score);
                Number(json, "acs", line.Score / (double)rounds, 0);
                json.WriteEndObject();
            }

            json.WriteEndArray();
        });
    }

    private void Economy(Utf8JsonWriter json, IEnumerable<ValorantPlayerLoadout> loadouts)
    {
        var players = loadouts
            .Where(loadout => loadout.Player.Subject is { } subject && _teams.Players.ContainsKey(subject))
            .Select(loadout => (Loadout: loadout, Player: _teams.Players[loadout.Player.Subject!]))
            .ToList();
        json.WriteStartArray("economy");
        foreach (var team in new[] { 'A', 'B' })
        {
            var members = players.Where(p => p.Player.Team == team).ToList();
            if (members.Count == 0)
            {
                continue;
            }

            var value = members.Sum(p => p.Loadout.LoadoutValue);
            json.WriteStartObject();
            json.WriteString("team", team.ToString());
            json.WriteString("buy", _round is 1 or 13 ? "pistol round" : ValorantBuyTypes.FromTeamLoadoutValue(value).Label());
            json.WriteNumber("loadout_value", value);
            json.WriteNumber("credits_left", members.Sum(p => p.Loadout.CreditsLeft ?? 0));
            json.WriteStartArray("players");
            foreach (var (loadout, player) in members)
            {
                json.WriteStartObject();
                json.WriteString("player", Name(player));
                Item(json, "primary", loadout.Primary, loadout.Player);
                Item(json, "sidearm", loadout.Sidearm, loadout.Player);
                Item(json, "armor", loadout.Armor, loadout.Player);
                if (loadout.CreditsAtRoundStart is { } start)
                {
                    json.WriteNumber("credits_start", start);
                }

                if (loadout.CreditsLeft is { } left)
                {
                    json.WriteNumber("credits_left", left);
                }

                json.WriteEndObject();
            }

            json.WriteEndArray();
            json.WriteEndObject();
        }

        json.WriteEndArray();
    }

    private void Item(Utf8JsonWriter json, string name, ValorantLoadoutItem? item, ValorantActorRef holder)
    {
        if (item is null)
        {
            return;
        }

        json.WriteStartObject(name);
        json.WriteString("name", item.Item.Name);
        json.WriteNumber("cost", item.Item.Cost);
        if (item.Item.Cost > 0 && !item.BoughtThisRound)
        {
            json.WriteBoolean("kept", true);
        }
        else if (item.Item.Cost > 0 && item.BoughtBy?.Subject is { } buyer && buyer != holder.Subject &&
                 _teams.Players.TryGetValue(buyer, out var payer))
        {
            json.WriteString("dropped_by", Name(payer));
        }

        json.WriteEndObject();
    }

    private void Fight(Utf8JsonWriter json, ValorantDuel duel)
    {
        Number(json, "length_s", duel.TimeSeconds - duel.StartSeconds, 1);
        Side(json, "opener", duel.Opener);
        Side(json, "other", duel.Other);

        void Side(Utf8JsonWriter writer, string name, ValorantDuelSide side)
        {
            writer.WriteStartObject(name);
            writer.WriteString("player", Name(side.Player));
            writer.WriteNumber("hits", side.Hits);
            if (side.Hits > 0)
            {
                writer.WriteNumber("headshots", side.Headshots);
                Number(writer, "damage", side.Damage, 0);
                writer.WriteStartArray("with");
                foreach (var source in side.Sources)
                {
                    writer.WriteStringValue(source);
                }

                writer.WriteEndArray();
            }

            Vitals(writer, "start", side.Start);
            if (side.Died)
            {
                writer.WriteBoolean("died", true);
            }
            else
            {
                Vitals(writer, "end", side.End);
            }
            writer.WriteEndObject();
        }
    }

    private void Sight(Utf8JsonWriter json, ValorantKillSightlines sight)
    {
        var victimTeam = TeamOf(sight.Kill.Victim);
        json.WriteStartObject("sight");
        Number(json, "trade_window_s", ValorantKillSightlines.TradeWindowSeconds, 0);
        json.WriteStartArray("victim_teammates");
        foreach (var p in sight.Players.Where(p => TeamOf(p.Player) == victimTeam))
        {
            json.WriteStartObject();
            json.WriteString("player", Name(p.Player));
            if (p.FirstSawKillerAfterSeconds is { } after)
            {
                json.WriteString("killer", after <= 0 ? "in sight" : "came into sight");
                if (after > 0)
                {
                    Number(json, "after_s", after, 1);
                }
            }
            else
            {
                json.WriteString("killer", p.HasLineToKiller ? "clear line, not looking" : "no sight");
                if (!p.HasLineToKiller)
                {
                    var blocker = p.KillerSmoke is { } smoke ? $"{Name(smoke.Smoke)}'s {smoke.Info.Ability} smoke"
                        : p.KillerWall is { } wall ? $"{Name(wall.Wall)}'s {wall.Info.Ability} wall"
                        : p.KillerBlocker;
                    if (blocker is not null)
                    {
                        json.WriteString("blocked_by", blocker);
                    }
                }
            }

            if (p.HasLineToKiller)
            {
                Number(json, "looking_away_deg", p.KillerOffCentreDegrees, 0);
            }

            json.WriteEndObject();
        }

        json.WriteEndArray();
        json.WriteStartArray("victim_seen_by");
        foreach (var p in sight.Players.Where(p => TeamOf(p.Player) != victimTeam && p.SeesVictim))
        {
            json.WriteStringValue(Name(p.Player));
        }

        json.WriteEndArray();
        json.WriteEndObject();
    }

    private void Motion(Utf8JsonWriter json, string name, uint character, ValorantPlayerMovement move)
    {
        json.WriteStartObject(name);
        json.WriteString("place", _callouts.GetValueOrDefault(character) ??
                                  (ValorantCallouts.Nearest(_level, move.Position) is { } near ? "~" + near.Name : null));
        var speed = move.Velocity is { } v ? Math.Sqrt(v.X * v.X + v.Y * v.Y) : 0;
        Number(json, "speed", speed < 10 ? 0 : speed, 0);
        if (move.Keys != ValorantMovementKeys.None)
        {
            json.WriteString("keys", TimelineRunner.Keys(move.Keys));
        }

        if (move.Velocity is { Z: not 0 })
        {
            json.WriteBoolean("in_air", true);
        }

        if (move.IsCrouching)
        {
            json.WriteBoolean("crouched", true);
        }
        else if (move.IsWalking)
        {
            json.WriteBoolean("walking", true);
        }

        json.WriteEndObject();
    }

    private void Effects(Utf8JsonWriter json, IEnumerable<ValorantUtilityEffect> effects)
    {
        json.WriteStartArray("effects");
        foreach (var effect in effects)
        {
            json.WriteStartObject();
            json.WriteString("outcome", effect.Outcome);
            json.WriteString("target", Name(effect.Target));
            if (effect.Seconds is { } seconds)
            {
                Number(json, "seconds", seconds, 1);
            }

            if (!effect.OnEnemy)
            {
                json.WriteBoolean("own_team", true);
            }

            json.WriteEndObject();
        }

        json.WriteEndArray();
    }

    private static void Result(Utf8JsonWriter json, ValorantRoundDecided decided, TeamSplit teams)
    {
        json.WriteNumber("round_number", decided.RoundNumber);
        json.WriteString("winner", decided.WinningTeamNetGuid is { } team && teams.TeamLetters.TryGetValue(team, out var letter)
            ? letter.ToString()
            : decided.WinningTeamName);
        json.WriteString("winner_side", TimelineRunner.Side(decided.WinningRole));
        json.WriteString("by", TimelineRunner.Outcome(decided.Outcome));
    }

    private void Result(Utf8JsonWriter json, ValorantRoundDecided decided) => Result(json, decided, _teams);

    private static void Ability(Utf8JsonWriter json, Replay.Valorant.Abilities.ValorantAbility? ability)
    {
        if (ability is not null)
        {
            json.WriteString("ability", ability.Label);
            json.WriteString("ability_agent", ability.Agent);
        }
    }

    private static void Source(Utf8JsonWriter json, ValorantDamageSource? source)
    {
        if (source is not null)
        {
            json.WriteString("with", source.Label);
            json.WriteString("with_kind", source.Kind.ToString().ToLowerInvariant());
        }
    }

    private static void Region(Utf8JsonWriter json, EAresRegionalDamage? region)
    {
        var name = region switch
        {
            EAresRegionalDamage.RegionalDamage_Headshot => "head",
            EAresRegionalDamage.RegionalDamage_Legshot => "legs",
            EAresRegionalDamage.RegionalDamage_Normal => "body",
            _ => null,
        };
        if (name is not null)
        {
            json.WriteString("hit", name);
        }
    }

    private static void Vitals(Utf8JsonWriter json, string name, ValorantVitals? vitals)
    {
        if (vitals is null)
        {
            return;
        }

        json.WriteStartObject(name);
        Number(json, "hp", vitals.Health, 0);
        Number(json, "armor", vitals.Armor, 0);
        if (vitals.TempHealth >= 0.5)
        {
            Number(json, "temp", vitals.TempHealth, 0);
        }

        if (vitals.RegenPending >= 0.5 && vitals.Health > 0)
        {
            Number(json, "regen_pending", vitals.RegenPending, 0);
        }

        json.WriteEndObject();
    }

    private void Location(Utf8JsonWriter json, string? name, FVector location)
    {
        if (name is null)
        {
            json.WriteStartObject();
        }
        else
        {
            json.WriteStartObject(name);
        }

        if (ValorantCallouts.Nearest(_level, location) is { } near)
        {
            json.WriteString("near", near.Name);
        }

        Number(json, "x", location.X, 0);
        Number(json, "y", location.Y, 0);
        Number(json, "z", location.Z, 0);
        json.WriteEndObject();
    }

    /// <summary>
    /// A player by name (<c>"Jett A"</c>); for an actor that is not the agent itself (utility, the dead form), the
    /// owner's name and an <c>{name}_object</c> field saying what it was.
    /// </summary>
    private void Player(Utf8JsonWriter json, string name, ValorantActorRef? actor)
    {
        if (actor is null)
        {
            return;
        }

        if (actor.IsMapObject)
        {
            json.WriteString(name, "map object " + ValorantMapObjects.Describe(_level, actor.ClassName ?? "?"));
            return;
        }

        json.WriteString(name, Name(actor));
        if (!actor.IsPlayerCharacter)
        {
            json.WriteString(name + "_object", TimelineRunner.Thing(actor.ClassName));
        }
        else if (actor.ClassName?.Contains("PostDeath", StringComparison.Ordinal) == true)
        {
            json.WriteString(name + "_object", "dead form");
        }
    }

    private string Name(ValorantActorRef actor) =>
        actor.Subject is { } subject && _teams.Players.TryGetValue(subject, out var player) ? Name(player) : actor.Agent ?? "?";

    private static string Name((char Team, string Agent) player) => $"{player.Agent} {player.Team}";

    private char? TeamOf(ValorantActorRef? actor) =>
        actor?.Subject is { } subject && _teams.Players.TryGetValue(subject, out var player) ? player.Team : null;

    private static string RoundClock(ValorantRoundSummary summary, float time) =>
        summary.Plant is { } plant && time >= plant.TimeSeconds ? "spike " + TimelineRunner.Format(TimelineRunner.SpikeSeconds - (time - plant.TimeSeconds))
        : summary.LiveSeconds is { } start && time >= start ? TimelineRunner.Format(TimelineRunner.RoundSeconds - (time - start))
        : "buy";

    private static void Number(Utf8JsonWriter json, string name, double value, int decimals) =>
        json.WriteNumber(name, Math.Round(value, decimals));

    /// <summary>One event line: type, replay time, round, phase and clock, then the event's own fields.</summary>
    private void Line(string type, float time, Action<Utf8JsonWriter> fields) => WriteObject(json =>
    {
        json.WriteString("type", type);
        if (_preciseTime) json.WriteNumber("t", time);
        else Number(json, "t", time, 2);
        string phase;
        string? clock;
        if (_live is not { } start || time < start)
        {
            json.WriteNumber("round", _round + (_live is null ? 1 : 0));
            phase = "buy";
            clock = null;
        }
        else
        {
            json.WriteNumber("round", _round);
            (phase, clock) = _planted is { } plant && time >= plant
                ? ("spike", TimelineRunner.Format(TimelineRunner.SpikeSeconds - (time - plant)))
                : ("live", TimelineRunner.Format(TimelineRunner.RoundSeconds - (time - start)));
        }

        json.WriteString("phase", phase);
        if (clock is not null)
        {
            json.WriteString("clock", clock);
        }

        fields(json);
    });

    private void WriteObject(Action<Utf8JsonWriter> fields)
    {
        using (var json = new Utf8JsonWriter(_stream, WriterOptions))
        {
            json.WriteStartObject();
            fields(json);
            json.WriteEndObject();
        }

        _stream.WriteByte((byte)'\n');
    }
}
