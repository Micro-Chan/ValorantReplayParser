using Replay.Encoding.Net;
using Replay.Models.Events;
using Replay.Valorant.Abilities;
using Replay.Valorant.Events.Effects;
using Replay.Valorant.Vision;

namespace Replay.Valorant.Events.Vision;

/// <summary>
/// Turns each character's <c>VisibleCharacterOverrides</c> into reveal intervals per target
/// (<see cref="ValorantPlayerRevealed"/>, <see cref="ValorantPlayerRevealEnded"/>) and forwards the minimap last-seen
/// snapshot RPC as <see cref="ValorantLastSeenSnapshot"/>. Runs after the gameplay effect enricher so a reveal can name
/// the effect that caused it.
/// </summary>
/// <remarks>
/// The viewers' updates for one reveal arrive as separate component updates (often in separate packets) with the same
/// replay time, so a start is held until time moves on and then reported with every viewer and the cause (whose effect
/// may arrive at that time too).
/// </remarks>
internal sealed class ValorantVisionEventEnricher : IReplayEventSink
{
    /// <summary>A reveal effect that ended this recently still counts as the cause (the pulses outlive it slightly).</summary>
    private const float RecentEffectSeconds = 1f;

    /// <summary>Chamber's Rendezvous teleport: the game shows him to all ten players for 0.1 s as he moves.</summary>
    internal const string TeleportEffect = "Buff_Deadeye_E_PreventMovementAndUsing";

    /// <summary>How close a teleport effect's start must be to the reveal's.</summary>
    private const float TeleportMatchSeconds = 0.05f;

    private readonly IReplayEventSink _inner;
    private readonly ValorantActorDirectory _actors;
    private readonly Dictionary<uint, HashSet<uint>> _targetsByViewer = [];
    private readonly Dictionary<uint, Reveal> _reveals = [];
    private readonly Dictionary<uint, List<(ValorantGameplayEffect Effect, float? EndedAt)>> _revealEffects = [];
    private readonly List<Reveal> _pending = [];
    private readonly Dictionary<uint, ValorantGameplayEffect> _lastTeleport = [];

    public ValorantVisionEventEnricher(IReplayEventSink inner, NetGuidCache netGuidCache)
    {
        _inner = inner;
        _actors = new ValorantActorDirectory(netGuidCache);
    }

    public void Emit(ReplayEvent replayEvent)
    {
        if (_pending.Count > 0 && replayEvent.TimeSeconds > _pending[0].StartedAt)
        {
            FlushPending();
        }

        _actors.Observe(replayEvent);
        _inner.Emit(replayEvent);
        switch (replayEvent)
        {
            case ExportGroupReceived { Payload: ShooterCharacterVisionDescriptor vision } export
                when vision.HasDecoded(nameof(ShooterCharacterVisionDescriptor.VisibleCharacterOverrides)):
                Update(export.ActorNetGuid, export, (vision.VisibleCharacterOverrides ?? [])
                    .Select(entry => entry?.Character?.NetGuid ?? 0)
                    .Where(target => target != 0)
                    .ToHashSet());
                break;
            case ActorClosed closed:
                if (_targetsByViewer.Remove(closed.ActorNetGuid, out var seen))
                {
                    foreach (var target in seen)
                    {
                        Remove(target, closed.ActorNetGuid, closed, byClose: true);
                    }
                }

                foreach (var viewer in _reveals.TryGetValue(closed.ActorNetGuid, out var reveal) ? reveal.Current.ToList() : [])
                {
                    _targetsByViewer[viewer].Remove(closed.ActorNetGuid);
                    Remove(closed.ActorNetGuid, viewer, closed, byClose: true);
                }

                break;
            case RpcReceived { Payload: MulticastApplyLastSeenMinimapSnapshotParameters snapshot } rpc:
                _inner.Emit(new ValorantLastSeenSnapshot(
                    rpc.TimeSeconds, rpc.PacketId, _actors.Describe(rpc.ActorNetGuid),
                    snapshot.SnapshotLocation, snapshot.SnapshotFacing));
                break;
            case ValorantGameplayEffectStarted { Effect.EffectName: TeleportEffect } teleport:
                _lastTeleport[teleport.Effect.Target.ActorNetGuid] = teleport.Effect;
                break;
            case ValorantGameplayEffectStarted { Effect: var effect } when IsReveal(effect):
                EffectsOn(effect.Target.ActorNetGuid).Add((effect, null));
                break;
            case ValorantGameplayEffectEnded ended when IsReveal(ended.Effect):
                var effects = EffectsOn(ended.Effect.Target.ActorNetGuid);
                var index = effects.FindIndex(entry => entry.EndedAt is null && entry.Effect.ReplicationId == ended.Effect.ReplicationId);
                if (index >= 0)
                {
                    effects[index] = (ended.Effect, ended.TimeSeconds);
                }

                effects.RemoveAll(entry => entry.EndedAt < ended.TimeSeconds - RecentEffectSeconds);
                break;
        }
    }

    /// <summary>Reports reveals still waiting for their packet to end. Open reveals stay open (the replay stopped).</summary>
    public void Complete() => FlushPending();

    private void Update(uint viewer, ReplayEvent at, HashSet<uint> targets)
    {
        var previous = _targetsByViewer.GetValueOrDefault(viewer) ?? [];
        _targetsByViewer[viewer] = targets;
        foreach (var target in targets.Except(previous))
        {
            if (!_reveals.TryGetValue(target, out var reveal))
            {
                reveal = new Reveal(target, at.TimeSeconds, at.PacketId);
                _reveals[target] = reveal;
                _pending.Add(reveal);
            }

            reveal.Current.Add(viewer);
            reveal.All.Add(viewer);
        }

        foreach (var target in previous.Except(targets))
        {
            Remove(target, viewer, at, byClose: false);
        }
    }

    private void Remove(uint target, uint viewer, ReplayEvent at, bool byClose)
    {
        if (!_reveals.TryGetValue(target, out var reveal) || !reveal.Current.Remove(viewer) || reveal.Current.Count > 0)
        {
            return;
        }

        _reveals.Remove(target);
        if (_pending.Remove(reveal))
        {
            Announce(reveal, at.TimeSeconds);
        }

        _inner.Emit(new ValorantPlayerRevealEnded(
            at.TimeSeconds, at.PacketId, _actors.Describe(target), Describe(reveal.All), reveal.StartedAt, reveal.Cause,
            reveal.IsTeleport, byClose));
    }

    private void FlushPending()
    {
        foreach (var reveal in _pending)
        {
            Announce(reveal, reveal.StartedAt);
        }

        _pending.Clear();
    }

    private void Announce(Reveal reveal, float now)
    {
        reveal.Cause = EffectsOn(reveal.Target)
            .Where(entry => entry.EndedAt is null || entry.EndedAt >= now - RecentEffectSeconds)
            .OrderBy(entry => entry.Effect.Ability is null)
            .ThenByDescending(entry => entry.Effect.StartedAtSeconds)
            .Select(entry => entry.Effect)
            .FirstOrDefault();
        if (reveal.Cause is null && _lastTeleport.TryGetValue(reveal.Target, out var teleport) &&
            Math.Abs(teleport.StartedAtSeconds - reveal.StartedAt) <= TeleportMatchSeconds)
        {
            reveal.Cause = teleport;
            reveal.IsTeleport = true;
        }

        _inner.Emit(new ValorantPlayerRevealed(
            reveal.StartedAt, reveal.PacketId, _actors.Describe(reveal.Target), Describe(reveal.All), reveal.Cause,
            reveal.IsTeleport));
    }

    private List<ValorantActorRef> Describe(IEnumerable<uint> characters) =>
        characters.Order().Select(_actors.Describe).ToList();

    private List<(ValorantGameplayEffect Effect, float? EndedAt)> EffectsOn(uint target)
    {
        if (!_revealEffects.TryGetValue(target, out var effects))
        {
            effects = [];
            _revealEffects[target] = effects;
        }

        return effects;
    }

    /// <summary>Reveal effects and the game's reveal assist marker (<c>Buff_Assist_Reveal*</c>).</summary>
    private static bool IsReveal(ValorantGameplayEffect effect) =>
        effect.Info?.Category == ValorantEffectCategory.Reveal ||
        (effect.Kind == ValorantGameplayEffectKind.AssistEligible &&
         effect.AssistCategory?.StartsWith("Reveal", StringComparison.Ordinal) == true);

    private sealed class Reveal(uint target, float startedAt, int packetId)
    {
        public uint Target { get; } = target;
        public float StartedAt { get; } = startedAt;
        public int PacketId { get; } = packetId;
        public HashSet<uint> Current { get; } = [];
        public HashSet<uint> All { get; } = [];
        public ValorantGameplayEffect? Cause { get; set; }
        public bool IsTeleport { get; set; }
    }
}
