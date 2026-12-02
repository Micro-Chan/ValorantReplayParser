using Replay.Encoding.Net;
using Replay.Models.Events;
using Replay.Models.Net;
using Replay.Valorant.Descriptors.Agents;
using Replay.Valorant.Events.Ownership;
using Replay.Valorant.GameState;

namespace Replay.Valorant.Events;

/// <summary>
/// An actor resolved to the player responsible for it: an agent body, or a Prowler / Boom Bot / camera / smoke and
/// its owning agent.
/// </summary>
/// <param name="ActorNetGuid">The actor's NetGUID.</param>
/// <param name="ClassName">
/// Short archetype name, e.g. <c>BountyHunter_PC</c> or <c>Pawn_BountyHunter_4_WolfHound</c>; for a map object, its
/// level actor name, e.g. <c>RespawningWallPlate2_2</c>.
/// </param>
/// <param name="Agent">Agent display name the actor belongs to, e.g. <c>Fade</c>, when its name reveals it.</param>
/// <param name="IsPlayerCharacter">True for an agent body; false for Prowlers, Boom Bots, cameras and similar.</param>
/// <param name="PlayerCharacterNetGuid">
/// The agent body responsible: the actor itself for a player character, otherwise its owning character when known.
/// </param>
/// <param name="PlayerStateNetGuid">The responsible player's state, when known.</param>
/// <param name="Subject">The responsible player's PUUID, when known.</param>
/// <param name="IsMapObject">
/// True for an object placed in the map rather than spawned: breakable wall panels, doors, door switches. See
/// <c>ValorantMapObjects</c> for their names.
/// </param>
public sealed record ValorantActorRef(
    uint ActorNetGuid,
    string? ClassName,
    string? Agent,
    bool IsPlayerCharacter,
    uint? PlayerCharacterNetGuid,
    uint? PlayerStateNetGuid,
    string? Subject,
    bool IsMapObject = false);

/// <summary>Tracks spawns, owners and player identities so enrichers can describe any actor as a <see cref="ValorantActorRef"/>.</summary>
internal sealed class ValorantActorDirectory(NetGuidCache netGuidCache)
{
    private const int MaxOwnerDepth = 8;

    private readonly PlayerIdentityTracker _players = new(netGuidCache);
    private readonly Dictionary<uint, string> _classNames = [];
    private readonly HashSet<uint> _mapObjects = [];
    private readonly Dictionary<uint, (uint? Owner, uint? Instigator)> _owners = [];
    private readonly Dictionary<uint, uint> _characterByPlayerState = [];

    /// <summary>Feeds identity-relevant events; call for every event the enricher sees.</summary>
    public void Observe(ReplayEvent replayEvent)
    {
        switch (replayEvent)
        {
            case ActorSpawned spawned when ShortName(spawned.ArchetypePath ?? spawned.ReplicationClassPath) is { } name:
                _classNames[spawned.ActorNetGuid] = name;
                break;
            case ActorSpawned { IsDynamic: false, ActorPath: { Length: > 0 } levelName } placed:
                // Placed in the level, so the replay names the actor instead of its class.
                _classNames[placed.ActorNetGuid] = levelName;
                _mapObjects.Add(placed.ActorNetGuid);
                break;
            case ValorantActorOwnerObserved owner:
                var previous = _owners.GetValueOrDefault(owner.ActorNetGuid);
                _owners[owner.ActorNetGuid] = (
                    owner.References.Owner ?? owner.References.Creator ?? previous.Owner,
                    owner.References.Instigator ?? previous.Instigator);
                break;
            case ExportGroupReceived { Payload: GenericAgentDescriptor agent } export:
                _players.TrackAgent(export.ActorNetGuid, agent);
                if (_players.GetPlayerState(export.ActorNetGuid) is { } agentState)
                {
                    _characterByPlayerState[agentState] = export.ActorNetGuid;
                }

                break;
            case ExportGroupReceived { Payload: BombPlayerStateDescriptor playerState } export:
                _players.TrackPlayerState(export.ActorNetGuid, playerState);
                if (playerState.HasDecoded(nameof(BombPlayerStateDescriptor.SpawnedCharacter)) &&
                    playerState.SpawnedCharacter.NetGuid != 0)
                {
                    _characterByPlayerState[export.ActorNetGuid] = playerState.SpawnedCharacter.NetGuid;
                }

                break;
        }
    }

    public string? GetClassName(uint actor) => _classNames.GetValueOrDefault(actor);

    /// <summary>
    /// Class name of a referenced object: from the reference's own path, the spawned actor, or the NetGUID cache.
    /// Effect sources often arrive as a bare NetGUID of an ability actor spawned earlier.
    /// </summary>
    public string? GetClassName(NetObjectReference? reference) => reference is { NetGuid: > 0 } value
        ? ShortName(value.Path) ?? GetClassName(value.NetGuid) ??
          (netGuidCache.TryGetFullPath(value.NetGuid, out var path) ? ShortName(path) : null)
        : null;

    public ValorantActorRef Describe(uint actor)
    {
        var className = _classNames.GetValueOrDefault(actor);
        var isPlayerCharacter = IsPlayerCharacter(actor);
        uint? character = isPlayerCharacter ? actor : ResolveOwningCharacter(actor);
        var playerState = _players.GetPlayerState(character);
        var agent = ValorantAgentNames.FromAssetPath(className) ??
                    (character is { } c ? ValorantAgentNames.FromAssetPath(_classNames.GetValueOrDefault(c)) : null);
        return new ValorantActorRef(
            actor,
            className,
            agent,
            isPlayerCharacter,
            character,
            playerState,
            _players.GetSubject(playerState),
            _mapObjects.Contains(actor));
    }

    /// <summary>Describes the player behind a player state, via the character it last spawned.</summary>
    public ValorantActorRef DescribePlayerState(uint playerState)
    {
        if (_characterByPlayerState.TryGetValue(playerState, out var character))
        {
            return Describe(character);
        }

        return new ValorantActorRef(playerState, null, null, false, null, playerState, _players.GetSubject(playerState));
    }

    private bool IsPlayerCharacter(uint actor) =>
        _players.IsPlayerCharacter(actor) ||
        (_classNames.GetValueOrDefault(actor)?.EndsWith("_PC", StringComparison.Ordinal) ?? false);

    private uint? ResolveOwningCharacter(uint actor)
    {
        var current = actor;
        for (var depth = 0; depth < MaxOwnerDepth; depth++)
        {
            if (!_owners.TryGetValue(current, out var owner))
            {
                return null;
            }

            var next = _players.ResolveCaster(owner.Owner, owner.Instigator);
            if (next is not { } candidate || candidate == current)
            {
                return null;
            }

            if (IsPlayerCharacter(candidate))
            {
                return candidate;
            }

            current = candidate;
        }

        return null;
    }

    /// <summary><c>/Game/X/Pawn_Foo.Default__Pawn_Foo_C</c> becomes <c>Pawn_Foo</c>.</summary>
    internal static string? ShortName(string? path)
    {
        if (string.IsNullOrEmpty(path))
        {
            return null;
        }

        var name = path[(path.LastIndexOfAny(['.', '/']) + 1)..];
        if (name.StartsWith("Default__", StringComparison.Ordinal))
        {
            name = name["Default__".Length..];
        }

        return name.EndsWith("_C", StringComparison.Ordinal) ? name[..^2] : name;
    }
}
