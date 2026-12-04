using Replay.Models.Descriptors;
using Replay.Models.Net;
using Replay.Unreal.Parsing;

namespace Replay.Valorant.Maps;

/// <summary>The callout region a player's character is in, as the game tracks it (subobject <c>CalloutRegionTracker</c>).</summary>
public sealed class CalloutRegionTrackingDescriptor : ExportGroupDescriptor<CalloutRegionTrackingDescriptor>
{
    public const string ClassPath = "/Script/ShooterGame.CalloutRegionTrackingComponent";

    public override string Path => ClassPath;
    public override ExportCategory Categories => ExportCategory.Movement;
    public override ExportGroupKind Kind => ExportGroupKind.Component;

    public NetObjectReference? CurrentRegion { get; set; }

    protected override void Configure() => AddPropertyHandle(2, x => x.CurrentRegion).ObjectNetGuid();
}
