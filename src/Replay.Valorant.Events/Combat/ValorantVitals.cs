using Replay.Valorant.Events.Economy;

namespace Replay.Valorant.Events.Combat;

/// <summary>An agent's health at one moment.</summary>
/// <param name="Health">Health (100 at full).</param>
/// <param name="Armor">
/// Armor left (Light Armor and Regen Shield 25, Heavy Armor 50 when full). Exact from the last hit the player took;
/// before any hit, the full value of the armor in the player's barrier-drop loadout. Regen Shield refills are not on
/// the wire, so a refilled Regen Shield reads low until the next hit.
/// </param>
/// <param name="TempHealth">Temporary health on top (Clove's Pick-Me-Up overheal); decays.</param>
public sealed record ValorantVitals(float Health, float Armor, float TempHealth)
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
/// previous round keeps its last value (docs/REVERSE_ENGINEERING_NOTES.md "Health and armor").
/// </summary>
internal sealed class ValorantVitalsTracker
{
    private readonly Dictionary<uint, State> _characters = [];

    /// <summary>Applies a change. A hit lists every armor section, so it replaces the armor the tracker knew.</summary>
    public void Apply(uint character, IReadOnlyCollection<ValorantSectionChange> changes, bool isHit)
    {
        var state = Get(character);
        if (isHit && changes.Any(change => change.Pool == ValorantVitalsPool.Armor))
        {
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

    /// <summary>The armor a player holds at barrier drop: newly bought armor is full; none means none.</summary>
    public void OnLoadout(uint character, ValorantLoadoutItem? armor)
    {
        var state = Get(character);
        var known = state.Sections.Where(s => s.Value.Pool == ValorantVitalsPool.Armor).ToList();
        if (armor is not null && !armor.BoughtThisRound && known.Sum(s => s.Value.Value) > 0)
        {
            return; // kept from last round, at its last value
        }

        foreach (var section in known)
        {
            state.Sections.Remove(section.Key);
        }

        state.LoadoutArmor = armor?.Item.ArmorPoints ?? 0;
    }

    /// <summary>Current vitals of an agent; health is 100 (spawn) until a section of it is seen.</summary>
    public ValorantVitals Current(uint character)
    {
        var state = Get(character);
        float Pool(ValorantVitalsPool pool) => state.Sections.Values.Where(s => s.Pool == pool).Sum(s => s.Value);
        var armor = state.Sections.Values.Any(s => s.Pool == ValorantVitalsPool.Armor)
            ? Pool(ValorantVitalsPool.Armor)
            : state.LoadoutArmor ?? 0;
        var health = state.Sections.Values.Any(s => s.Pool == ValorantVitalsPool.Health) ? Pool(ValorantVitalsPool.Health) : 100;
        return new ValorantVitals(health, armor, Pool(ValorantVitalsPool.TempHealth));
    }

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
    }
}
