using Replay.Models.Events;
using Replay.Models.Unreal;

namespace Replay.Valorant.Events.Rounds;

public enum ValorantSpikeAction
{
    OnGround, PickedUp, Dropped, PlantStarted, DefuseStarted, HalfSaved, Exploded,
}

/// <summary>Observed spike transitions. Actor may be Wingman. Location is the ground spike, the planted
/// spike or the last observed position of the interacting actor. Site is the raw replay index.</summary>
public sealed record ValorantSpikeEvent(float TimeSeconds, int PacketId, ValorantSpikeAction Action,
    ValorantActorRef? Actor, FVector? Location, byte? Site = null, bool CarrierKilled = false,
    bool HalfSaved = false, double? ProgressSeconds = null) : ReplayEvent(TimeSeconds, PacketId);

public enum ValorantSpikeAttemptOutcome
{
    Planted, Cancelled, Released, Killed, Defused, Exploded, RoundEnded, ReplayEnded, Interrupted,
}

/// <summary>One plant or defuse hold ending at TimeSeconds. Progress is the latest observed defuse sample
/// before release or completion. The checkpoint remains saved between defusers.</summary>
public sealed record ValorantSpikeAttempt(float TimeSeconds, int PacketId, bool IsDefuse, ValorantActorRef Actor,
    float StartedAtSeconds, FVector? Location, byte? Site, ValorantSpikeAttemptOutcome Outcome,
    bool StartedFromHalf, float? HalfSavedAtSeconds, double? ProgressSeconds) : ReplayEvent(TimeSeconds, PacketId)
{
    public float HeldSeconds => TimeSeconds - StartedAtSeconds;
    public bool HalfSaved => StartedFromHalf || HalfSavedAtSeconds.HasValue;
}
