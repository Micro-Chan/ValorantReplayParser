using Replay.Valorant.Events.Economy;

namespace Replay.Valorant.Events.Combat;

/// <summary>An agent's health at one moment.</summary>
/// <param name="Health">Health (100 at full).</param>
/// <param name="Armor">
/// Armor left (Light Armor and Regen Shield 25, Heavy Armor 50 when full). Exact from the last hit the player took;
/// before any hit, the full value of the armor in the player's barrier-drop loadout. A Regen Shield refill (the game's
/// <c>Buff_PlasmaArmor_Regening</c> effect) adds 20 per second while it runs.
/// </param>
/// <param name="TempHealth">Temporary health on top (Clove's Pick-Me-Up overheal); decays.</param>
/// <param name="RegenPending">
/// Armor a Regen Shield still gives back if the player takes no damage for 3 s: what is missing up to 25, limited by
/// the shield's 50-point reserve for the round. 0 without a Regen Shield.
/// </param>
public sealed record ValorantVitals(float Health, float Armor, float TempHealth, float RegenPending = 0)
{
    /// <summary>Damage the player can take before dying: health, armor and temporary health.</summary>
    public float Total => Health + Armor + TempHealth;
}

/// <summary>Which pool a damage section of an agent holds.</summary>
internal enum ValorantVitalsPool
{
    Health,
    Armor,
    TempHealth,
}

/// <summary>One damage section's value in a damage, heal or life-change RPC.</summary>
internal readonly record struct ValorantSectionChange(uint Section, ValorantVitalsPool Pool, float Before, float After)
{
    /// <summary>
    /// The pool behind a damage-section class: <c>HealthDamageSection</c>, armor (<c>AttachedDamageSection</c> of the
    /// armor item; <c>ShieldDamageSection</c>, always 0 on 13.11), <c>OverhealDamageSection</c>; null for others.
    /// </summary>
    public static ValorantVitalsPool? PoolOf(string? sectionClass) => sectionClass switch
    {
        null => null,
        "HealthDamageSection" => ValorantVitalsPool.Health,
        _ when sectionClass.Contains("Overheal", StringComparison.Ordinal) => ValorantVitalsPool.TempHealth,
        _ when sectionClass.Contains("Attached", StringComparison.Ordinal) ||
               sectionClass.Contains("Shield", StringComparison.Ordinal) => ValorantVitalsPool.Armor,
        _ => null,
    };

    /// <summary>Health, armor and temporary health before (or after) the change; null without a health section.</summary>
    public static ValorantVitals? Sum(IReadOnlyCollection<ValorantSectionChange> changes, bool before)
    {
        if (!changes.Any(change => change.Pool == ValorantVitalsPool.Health))
        {
            return null;
        }

        float Pool(ValorantVitalsPool pool) => changes.Where(c => c.Pool == pool).Sum(c => Math.Max(0, before ? c.Before : c.After));
        return new ValorantVitals(Pool(ValorantVitalsPool.Health), Pool(ValorantVitalsPool.Armor), Pool(ValorantVitalsPool.TempHealth));
    }

    /// <summary><paramref name="current"/> with the pools the changes list replaced by their values before (or after).</summary>
    public static ValorantVitals Overlay(ValorantVitals current, IReadOnlyCollection<ValorantSectionChange> changes, bool before)
    {
        float Pool(ValorantVitalsPool pool, float known) => changes.Any(c => c.Pool == pool)
            ? changes.Where(c => c.Pool == pool).Sum(c => Math.Max(0, before ? c.Before : c.After))
            : known;
        return new ValorantVitals(Pool(ValorantVitalsPool.Health, current.Health), Pool(ValorantVitalsPool.Armor, current.Armor),
            Pool(ValorantVitalsPool.TempHealth, current.TempHealth));
    }
}

/// <summary>
/// Each agent's current health, armor and temporary health. Damage RPCs list every section of the victim; heals,
/// overheal decay and <c>MulticastSectionLifeChange</c> (round start, revive) list the ones they change. Armor sections
/// only appear in hits, so until the first hit armor comes from the loadout at barrier drop; armor kept from the
/// previous round keeps its last value (docs/REVERSE_ENGINEERING_NOTES.md "Health and armor"). A Regen Shield starts
/// every round full with a 50-point reserve; each refill (<see cref="StartRefill"/>, <see cref="EndRefill"/>) adds 20
/// armor per second up to 25 and draws on the reserve.
/// </summary>
internal sealed class ValorantVitalsTracker
{
    /// <summary>Regen Shield armor when full.</summary>
    internal const float RegenShieldArmor = 25;

    /// <summary>Armor a Regen Shield can refill per round (patch 9.10; no round in 17 demos refilled more).</summary>
    internal const float RegenShieldReserve = 50;

    /// <summary>Refill speed: 25 armor in 1.24-1.25 s in the replays.</summary>
    internal const float RegenShieldPerSecond = 20;

    private readonly Dictionary<uint, State> _characters = [];
    private float _now;

    /// <summary>The replay time <see cref="Current"/> reads a running refill at.</summary>
    public void SetTime(float timeSeconds) => _now = Math.Max(_now, timeSeconds);

    /// <summary>Applies a change. A hit lists every armor section, so it replaces the armor the tracker knew.</summary>
    public void Apply(uint character, IReadOnlyCollection<ValorantSectionChange> changes, bool isHit)
    {
        var state = Get(character);
        if (isHit && changes.Any(change => change.Pool == ValorantVitalsPool.Armor))
        {
            // The hit's armor already holds whatever a running refill had given.
            if (state.RefillStartedAt is { } started)
            {
                state.Reserve = Math.Max(0, state.Reserve - Refilled(state, _now - started));
                state.RefillStartedAt = null;
            }

            state.RefillBonus = 0;
            foreach (var armor in state.Sections.Where(s => s.Value.Pool == ValorantVitalsPool.Armor).Select(s => s.Key).ToList())
            {
                state.Sections.Remove(armor);
            }

            state.LoadoutArmor = null;
        }

        foreach (var change in changes)
        {
            state.Sections[change.Section] = (change.Pool, Math.Max(0, change.After));
        }
    }

    /// <summary>
    /// The armor a player holds at barrier drop: newly bought armor is full; none means none. A Regen Shield, bought
    /// or kept, is full with a fresh reserve (98 of 98 kept shields were at 25 on their first hit of the next round).
    /// </summary>
    public void OnLoadout(uint character, ValorantLoadoutItem? armor)
    {
        var state = Get(character);
        state.RefillBonus = 0;
        state.RefillStartedAt = null;
        state.HasRegenShield = armor?.Item.ItemClass == RegenShieldClass;
        state.Reserve = state.HasRegenShield ? RegenShieldReserve : 0;
        var known = state.Sections.Where(s => s.Value.Pool == ValorantVitalsPool.Armor).ToList();
        if (armor is not null && !armor.BoughtThisRound && !state.HasRegenShield && known.Sum(s => s.Value.Value) > 0)
        {
            return; // kept from last round, at its last value
        }

        foreach (var section in known)
        {
            state.Sections.Remove(section.Key);
        }

        state.LoadoutArmor = armor?.Item.ArmorPoints ?? 0;
    }

    /// <summary>The game's <c>Buff_PlasmaArmor_Regening</c> started on the agent: the Regen Shield is refilling.</summary>
    public void StartRefill(uint character, float timeSeconds)
    {
        var state = Get(character);
        if (state.HasRegenShield && state.RefillStartedAt is null)
        {
            state.RefillStartedAt = timeSeconds;
        }
    }

    /// <summary>The refill effect ended: full, out of reserve, or cut short (a hit then gives the exact armor).</summary>
    public void EndRefill(uint character, float timeSeconds)
    {
        var state = Get(character);
        if (state.RefillStartedAt is not { } started)
        {
            return;
        }

        var refilled = Refilled(state, timeSeconds - started);
        state.RefillBonus += refilled;
        state.Reserve = Math.Max(0, state.Reserve - refilled);
        state.RefillStartedAt = null;
    }

    /// <summary>Current vitals of an agent; health is 100 (spawn) until a section of it is seen.</summary>
    public ValorantVitals Current(uint character)
    {
        var state = Get(character);
        float Pool(ValorantVitalsPool pool) => state.Sections.Values.Where(s => s.Pool == pool).Sum(s => s.Value);
        var armor = Armor(state);
        if (state.RefillStartedAt is { } started)
        {
            armor += Refilled(state, _now - started);
        }

        var health = state.Sections.Values.Any(s => s.Pool == ValorantVitalsPool.Health) ? Pool(ValorantVitalsPool.Health) : 100;
        var pending = state.HasRegenShield
            ? Math.Max(0, Math.Min(RegenShieldArmor - armor, state.Reserve - (state.RefillStartedAt is { } s ? Refilled(state, _now - s) : 0)))
            : 0;
        return new ValorantVitals(health, armor, Pool(ValorantVitalsPool.TempHealth), pending);
    }

    private const string RegenShieldClass = "PlasmaArmorItem";

    /// <summary>Armor without a running refill: the last hit's armor sections plus finished refills, or the loadout's.</summary>
    private static float Armor(State state) => state.Sections.Values.Any(s => s.Pool == ValorantVitalsPool.Armor)
        ? state.Sections.Values.Where(s => s.Pool == ValorantVitalsPool.Armor).Sum(s => s.Value) + state.RefillBonus
        : (state.LoadoutArmor ?? 0) + state.RefillBonus;

    /// <summary>Armor a refill gives after <paramref name="seconds"/>: 20 per second, up to 25 and the reserve.</summary>
    private static float Refilled(State state, float seconds) =>
        Math.Max(0, Math.Min(Math.Min(RegenShieldPerSecond * seconds, RegenShieldArmor - Armor(state)), state.Reserve));

    private State Get(uint character)
    {
        if (!_characters.TryGetValue(character, out var state))
        {
            _characters[character] = state = new State();
        }

        return state;
    }

    private sealed class State
    {
        public Dictionary<uint, (ValorantVitalsPool Pool, float Value)> Sections { get; } = [];

        public float? LoadoutArmor { get; set; }

        public bool HasRegenShield { get; set; }

        /// <summary>Regen Shield reserve left this round.</summary>
        public float Reserve { get; set; }

        /// <summary>Armor finished refills added since the last hit that listed armor.</summary>
        public float RefillBonus { get; set; }

        public float? RefillStartedAt { get; set; }
    }
}
