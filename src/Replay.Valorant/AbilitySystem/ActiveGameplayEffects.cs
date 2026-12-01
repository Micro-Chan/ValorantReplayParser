using Replay.Models.Net;

namespace Replay.Valorant.AbilitySystem;

/// <summary>
/// One <c>ActiveGameplayEffects</c> FastArray delta from an <c>AresAbilitySystemComponent</c>: the buffs and debuffs
/// (gameplay effects) added to, changed on, or removed from one character.
/// </summary>
/// <param name="ArrayReplicationKey">FastArray replication key after this delta.</param>
/// <param name="BaseReplicationKey">FastArray replication key the delta was computed against.</param>
/// <param name="RemovedIds">Replication ids of effects removed by this delta.</param>
/// <param name="Updates">Effects added or changed by this delta.</param>
public sealed record ActiveGameplayEffectsDelta(
    int ArrayReplicationKey,
    int BaseReplicationKey,
    IReadOnlyList<int> RemovedIds,
    IReadOnlyList<ActiveGameplayEffectUpdate> Updates);

/// <summary>
/// One added or changed <c>FActiveGameplayEffect</c>. Properties are null when the delta did not carry them.
/// Engine-internal members (modifiers, tags, effect context, prediction keys, granted abilities) are skipped.
/// </summary>
public sealed record ActiveGameplayEffectUpdate
{
    /// <summary>FastArray element id; identifies the effect in later updates and in <see cref="ActiveGameplayEffectsDelta.RemovedIds"/>.</summary>
    public required int ReplicationId { get; init; }

    /// <summary>The gameplay effect class default object, e.g. <c>Buff_Sarge_E_SpeedStim</c>.</summary>
    public NetObjectReference? Definition { get; init; }

    /// <summary>Duration in seconds. -1 means infinite (removed explicitly), 0 means instant.</summary>
    public float? Duration { get; init; }

    /// <summary>Periodic execution interval in seconds; 0 when not periodic.</summary>
    public float? Period { get; init; }

    public int? StackCount { get; init; }

    public float? Level { get; init; }

    /// <summary>Server world time in seconds when the effect started.</summary>
    public float? StartServerWorldTime { get; init; }

    /// <summary>
    /// Short effect name taken from <see cref="Definition"/>'s path, e.g. <c>Buff_Sarge_E_SpeedStim</c>, or null when
    /// the path is unknown.
    /// </summary>
    public string? EffectName => GetEffectName(Definition?.Path);

    internal static string? GetEffectName(string? path)
    {
        if (string.IsNullOrEmpty(path))
        {
            return null;
        }

        var start = path.LastIndexOf('/') + 1;
        var end = path.IndexOf('.', start);
        return end < 0 ? path[start..] : path[start..end];
    }
}
