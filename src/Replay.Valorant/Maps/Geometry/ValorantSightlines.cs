using System.Collections.Concurrent;
using Replay.Models.Unreal;

namespace Replay.Valorant.Maps.Geometry;

/// <summary>Whether one player could see another, and what was in the way.</summary>
/// <param name="Visible">True when the line from the observer's eyes to the target's head or chest is clear.</param>
/// <param name="Blocker">The first thing in the way of the eye-to-head line, when not visible.</param>
public sealed record ValorantSightCheck(bool Visible, ValorantMapHit? Blocker);

/// <summary>
/// Line-of-sight checks between players on a map's geometry (<see cref="ValorantMapGeometry"/>, sight blockers only).
/// Heights are measured from the replay: a shot starts 76 cm above a standing character's position and 58 cm above a
/// crouched one (the eye), so a character's position is its capsule centre.
/// </summary>
public static class ValorantSightlines
{
    /// <summary>Eye height above the character position when standing, in cm.</summary>
    public const double StandingEyeHeight = 76;

    /// <summary>Eye height above the character position when fully crouched, in cm.</summary>
    public const double CrouchedEyeHeight = 58;

    /// <summary>Chest height above the character position, in cm.</summary>
    public const double ChestHeight = 20;

    /// <summary>The eye position for a character at <paramref name="position"/>, 0 = standing to 1 = crouched.</summary>
    public static FVector Eye(FVector position, double crouchAmount) =>
        new(position.X, position.Y,
            position.Z + StandingEyeHeight + (CrouchedEyeHeight - StandingEyeHeight) * Math.Clamp(crouchAmount, 0, 1));

    /// <summary>
    /// Whether an observer could see a target: the line from the observer's eyes to the target's head (eye height) or
    /// chest is clear of anything that blocks sight. Smokes and ability walls are not included.
    /// </summary>
    public static ValorantSightCheck Check(
        ValorantMapGeometry geometry,
        FVector observer,
        double observerCrouch,
        FVector target,
        double targetCrouch)
    {
        ArgumentNullException.ThrowIfNull(geometry);
        var eye = Eye(observer, observerCrouch);
        var head = geometry.Raycast(eye, Eye(target, targetCrouch), c => c.BlocksSight);
        if (head is null)
        {
            return new ValorantSightCheck(true, null);
        }

        var chest = new FVector(target.X, target.Y, target.Z + ChestHeight);
        return geometry.Raycast(eye, chest, c => c.BlocksSight) is null
            ? new ValorantSightCheck(true, null)
            : new ValorantSightCheck(false, head);
    }
}

/// <summary>
/// Loads map geometry on demand from a local extraction root (one folder per map codename, e.g. <c>Duality</c>) and
/// keeps it for reuse. Only sight-blocking components are loaded.
/// </summary>
/// <param name="root">The extraction root, e.g. <c>C:\Users\me\Documents\ValorantMaps</c>.</param>
public sealed class ValorantMapGeometryLibrary(string root)
{
    private readonly ConcurrentDictionary<string, Lazy<ValorantMapGeometry?>> _maps = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The extraction root.</summary>
    public string Root { get; } = root;

    /// <summary>
    /// The geometry for a map codename or level path (<c>/Game/Maps/Duality/Duality</c>), or null when the root has
    /// no folder for it.
    /// </summary>
    public ValorantMapGeometry? Get(string mapOrLevelPath)
    {
        var codename = ValorantCallouts.MapCodename(mapOrLevelPath);
        if (string.IsNullOrEmpty(codename))
        {
            return null;
        }

        return _maps.GetOrAdd(codename, name => new Lazy<ValorantMapGeometry?>(() =>
        {
            var folder = Directory.Exists(Root)
                ? Directory.GetDirectories(Root).FirstOrDefault(d =>
                    string.Equals(Path.GetFileName(d), name, StringComparison.OrdinalIgnoreCase))
                : null;
            return folder is not null && File.Exists(Path.Combine(folder, "placements.jsonl"))
                ? ValorantMapGeometry.Load(folder, c => c.BlocksSight)
                : null;
        })).Value;
    }
}
