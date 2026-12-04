using System.Collections.Concurrent;
using Replay.Models.Unreal;

namespace Replay.Valorant.Maps.Geometry;

/// <summary>Whether one player could see another, and what was in the way.</summary>
/// <param name="Visible">True when the line from the observer's eyes to the target's head or chest is clear.</param>
/// <param name="Blocker">The first thing in the way of the eye-to-head line, when not visible.</param>
public sealed record ValorantSightCheck(bool Visible, ValorantMapHit? Blocker);

/// <summary>Where a point sits in a player's view, in degrees from the centre of the screen.</summary>
/// <param name="Horizontal">Left/right of the crosshair (positive = right).</param>
/// <param name="Vertical">Above/below the crosshair (positive = up).</param>
/// <param name="OffCentre">Angle between the view direction and the point (0 = on the crosshair, 180 = behind).</param>
/// <param name="OnScreen">Inside the fixed 103° × 70.5° field of view.</param>
public sealed record ValorantViewOffset(double Horizontal, double Vertical, double OffCentre, bool OnScreen);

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
    /// VALORANT's field of view: fixed at 103° horizontal on a 16:9 screen (no setting changes it; other aspect ratios
    /// stretch the same view).
    /// </summary>
    public const double HorizontalFieldOfView = 103;

    /// <summary>The vertical field of view that goes with <see cref="HorizontalFieldOfView"/> at 16:9 (≈70.5°).</summary>
    public static readonly double VerticalFieldOfView =
        2 * Math.Atan(Math.Tan(HorizontalFieldOfView / 2 * Math.PI / 180) * 9 / 16) * 180 / Math.PI;

    private static readonly double TanHalfHorizontal = Math.Tan(HorizontalFieldOfView / 2 * Math.PI / 180);
    private static readonly double TanHalfVertical = Math.Tan(HorizontalFieldOfView / 2 * Math.PI / 180) * 9 / 16;

    /// <summary>
    /// Where <paramref name="point"/> sits in the view of someone at <paramref name="eye"/> looking along
    /// <paramref name="yaw"/>/<paramref name="pitch"/> (degrees; yaw 0 = +X, 90 = +Y; pitch positive = up).
    /// </summary>
    public static ValorantViewOffset ViewOffset(FVector eye, double yaw, double pitch, FVector point)
    {
        double y = yaw * Math.PI / 180, p = pitch * Math.PI / 180;
        double dx = point.X - eye.X, dy = point.Y - eye.Y, dz = point.Z - eye.Z;
        double cy = Math.Cos(y), sy = Math.Sin(y), cp = Math.Cos(p), sp = Math.Sin(p);
        var forward = dx * cp * cy + dy * cp * sy + dz * sp;
        var right = -dx * sy + dy * cy;
        var up = -dx * sp * cy - dy * sp * sy + dz * cp;
        var length = Math.Sqrt(dx * dx + dy * dy + dz * dz);
        var offCentre = length < 1e-6 ? 0 : Math.Acos(Math.Clamp(forward / length, -1, 1)) * 180 / Math.PI;
        var onScreen = forward > 0 && Math.Abs(right) <= forward * TanHalfHorizontal && Math.Abs(up) <= forward * TanHalfVertical;
        return new ValorantViewOffset(
            Math.Atan2(right, forward) * 180 / Math.PI, Math.Atan2(up, forward) * 180 / Math.PI, offCentre, onScreen);
    }

    /// <summary>
    /// Where a target character is in an observer's view: the offset of its head, on screen when its head or chest is
    /// inside the field of view.
    /// </summary>
    public static ValorantViewOffset ViewOffset(
        FVector observer,
        double observerCrouch,
        double yaw,
        double pitch,
        FVector target,
        double targetCrouch)
    {
        var eye = Eye(observer, observerCrouch);
        var head = ViewOffset(eye, yaw, pitch, Eye(target, targetCrouch));
        return head.OnScreen ? head : head with
        {
            OnScreen = ViewOffset(eye, yaw, pitch, new FVector(target.X, target.Y, target.Z + ChestHeight)).OnScreen,
        };
    }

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
