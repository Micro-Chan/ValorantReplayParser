using Replay.Models.Events;
using Replay.Models.Unreal;
using Replay.Valorant.Abilities;
using Replay.Valorant.Events.Abilities;
using Replay.Valorant.Events.Combat;
using Replay.Valorant.Events.Economy;
using Replay.Valorant.Events.Effects;
using Replay.Valorant.GameState;

namespace Replay.Valorant.Events.Rounds;

/// <summary>What one use of utility did to one other agent.</summary>
/// <param name="TimeSeconds">Replay time the effect started (or the flash hit).</param>
/// <param name="Caster">The agent whose utility it was, when known.</param>
/// <param name="Ability">The ability, when known.</param>
/// <param name="Target">The agent affected.</param>
/// <param name="Outcome">
/// What happened to them: <c>blinded</c>, <c>turned away</c> (a flash hit them while it was beside or behind their view,
/// so the game gave under <see cref="ValorantUtilityEffect.TurnedAwayBelowSeconds"/> of blind), <c>concussed</c>, <c>slowed</c>, <c>nearsighted</c>, <c>decayed</c>,
/// <c>suppressed</c>, <c>deafened</c>, <c>displaced</c>, <c>made vulnerable</c>, <c>burned</c>, <c>healed</c>,
/// <c>given temporary health</c>, <c>sped up</c>, <c>revived</c>.
/// </param>
/// <param name="OnEnemy">True when the target is on the other team; false for teammates (heals, stims, own flashes).</param>
/// <param name="Seconds">
/// How long it lasted: the effect's active time, or the blind time the game gave on a flash hit
/// (<c>InitialDurationSeconds</c>: full when the flash went off in front of the player, falling to 0 between about 60
/// and 90 degrees off their view); null for <c>turned away</c> and when only the game's assist marker shows it (its own
/// length is fixed, not the effect's).
/// </param>
/// <param name="Use">The <see cref="ValorantUtilityUsed"/> it came from; null when no use was seen (abilities that spawn nothing).</param>
public sealed record ValorantUtilityEffect(
    float TimeSeconds,
    ValorantActorRef? Caster,
    ValorantAbility? Ability,
    ValorantActorRef Target,
    string Outcome,
    bool OnEnemy,
    float? Seconds,
    ValorantUtilityUsed? Use)
{
    /// <summary>
    /// A flash hit with less blind than this is <c>turned away</c>: flashes beside or behind the view give 0 or
    /// 0.04-0.06 s, ones in view 1-2.25 s (503 hits, 17 demos).
    /// </summary>
    public const float TurnedAwayBelowSeconds = 0.1f;
}

/// <summary>A kill in a round, with what it meant for the round.</summary>
/// <param name="Kill">The kill.</param>
/// <param name="FirstBlood">The round's first kill of an enemy.</param>
/// <param name="TradedBy">
/// The kill that traded this one: a teammate of the victim killed the killer within
/// <see cref="ValorantRoundSummary.TradeWindowSeconds"/>; null when untraded.
/// </param>
/// <param name="IsTrade">This kill traded a teammate's death.</param>
/// <param name="AttackersAlive">Attackers alive after the kill.</param>
/// <param name="DefendersAlive">Defenders alive after the kill.</param>
/// <param name="AfterRoundDecided">The kill came after the round result (hunting down or saving players).</param>
public sealed record ValorantRoundKill(
    ValorantKill Kill,
    bool FirstBlood,
    ValorantKill? TradedBy,
    bool IsTrade,
    int AttackersAlive,
    int DefendersAlive,
    bool AfterRoundDecided);

/// <summary>One player's round.</summary>
/// <param name="Player">The agent.</param>
/// <param name="Role">Attacker or defender this round.</param>
/// <param name="Kills">Enemies killed, as the game credited them.</param>
/// <param name="Deaths">Times killed, revived deaths included and spike detonations left out, as the scoreboard counts.</param>
/// <param name="Died">Dead at the end of the round (not revived).</param>
/// <param name="DeathTraded">The death was traded.</param>
/// <param name="DamageDealt">Health and armor removed from enemy agents.</param>
/// <param name="DamageTaken">Health and armor lost to enemy agents.</param>
/// <param name="Utility">Ability labels of every utility use, in order (buy phase included).</param>
/// <param name="Loadout">Credits, guns and armor at barrier drop.</param>
public sealed record ValorantRoundPlayer(
    ValorantActorRef Player,
    AresTeamRole? Role,
    int Kills,
    int Deaths,
    bool Died,
    bool DeathTraded,
    float DamageDealt,
    float DamageTaken,
    IReadOnlyList<string> Utility,
    ValorantPlayerLoadout? Loadout);

/// <summary>A dead player was brought back (Sage's Resurrection, Clove's Not Dead Yet, custom-game respawns).</summary>
/// <param name="TimeSeconds">Replay time the player was alive again on the server.</param>
/// <param name="Player">The agent.</param>
public sealed record ValorantRevive(float TimeSeconds, ValorantActorRef Player);

/// <summary>Where one player was at a moment of the round.</summary>
/// <param name="Player">The agent.</param>
/// <param name="Role">Attacker or defender.</param>
/// <param name="Callout">The game's callout region, when the player is in one.</param>
/// <param name="Position">World position.</param>
public sealed record ValorantPlayerPlace(ValorantActorRef Player, AresTeamRole? Role, string? Callout, FVector? Position);

/// <summary>Where every living player was at a key moment.</summary>
/// <param name="Moment"><c>15s after barrier drop</c>, <c>first contact</c> or <c>spike planted</c>.</param>
/// <param name="TimeSeconds">Replay time of the moment.</param>
/// <param name="Places">The living players.</param>
public sealed record ValorantRoundSnapshot(string Moment, float TimeSeconds, IReadOnlyList<ValorantPlayerPlace> Places);

/// <summary>
/// One round, summed up for a coach: result, kills with first blood, trades and players alive, plant and defuse,
/// each player's kills, damage, utility and loadout, what each utility did, and where everyone was at key moments.
/// Emitted just before the next buy phase starts (or when the replay ends).
/// </summary>
/// <param name="TimeSeconds">Replay time the summary was made.</param>
/// <param name="PacketId">Packet of the event that closed the round.</param>
/// <param name="Round">Round number, starting at 1.</param>
/// <param name="BuyPhaseSeconds">Replay time the buy phase started.</param>
/// <param name="LiveSeconds">Replay time the barriers dropped; null when they never did.</param>
/// <param name="Result">The round result, when the game sent one.</param>
/// <param name="Kills">Kills in order.</param>
/// <param name="Revives">Players brought back (Sage's Resurrection, Clove's Not Dead Yet) and when.</param>
/// <param name="Plant">The spike plant, if any.</param>
/// <param name="Defuser">Who defused, if the spike was defused.</param>
/// <param name="Players">Every player of both teams.</param>
/// <param name="UtilityEffects">What utility did to other agents, in order.</param>
/// <param name="Snapshots">Where everyone was at key moments.</param>
public sealed record ValorantRoundSummary(
    float TimeSeconds,
    int PacketId,
    int Round,
    float BuyPhaseSeconds,
    float? LiveSeconds,
    ValorantRoundDecided? Result,
    IReadOnlyList<ValorantRoundKill> Kills,
    IReadOnlyList<ValorantRevive> Revives,
    ValorantSpikePlanted? Plant,
    ValorantActorRef? Defuser,
    IReadOnlyList<ValorantRoundPlayer> Players,
    IReadOnlyList<ValorantUtilityEffect> UtilityEffects,
    IReadOnlyList<ValorantRoundSnapshot> Snapshots)
    : ReplayEvent(TimeSeconds, PacketId)
{
    /// <summary>A death is traded when the killer dies to the victim's team within this many seconds.</summary>
    public const float TradeWindowSeconds = 3;

    /// <summary>The round's first kill of an enemy.</summary>
    public ValorantRoundKill? FirstBlood => Kills.FirstOrDefault(kill => kill.FirstBlood);
}
