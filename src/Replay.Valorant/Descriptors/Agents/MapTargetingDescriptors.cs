using Replay.Models.Descriptors;
using Replay.Models.Unreal;
using Replay.Unreal.Parsing;

namespace Replay.Valorant.Descriptors.Agents;

/// <summary>
/// The map tablet: Clove Ruse, Brimstone Sky Smoke and Orbital Strike, Tejo Guided Salvo and Armageddon, Miks Waveform
/// (a stable <c>MapTargetingState</c> subobject on the ability actor) and Omen From the Shadows
/// (<c>ChooseTeleportSpot_StateComponent</c>). Both are blueprint subclasses of the native
/// <c>MapTargetingStateComponent</c> with the same properties and RPCs.
/// </summary>
public static class MapTargetingPaths
{
    /// <summary>Subobject name of the smoke/missile tablets.</summary>
    public const string SubobjectName = "MapTargetingState";

    /// <summary>Class of <see cref="SubobjectName"/>.</summary>
    public const string Component =
        "/Game/Characters/States/StateComponent_RangeLimited_MultiMapTargeting.StateComponent_RangeLimited_MultiMapTargeting_C";

    /// <summary>Subobject name of Omen's From the Shadows tablet.</summary>
    public const string TeleportSubobjectName = "ChooseTeleportSpot_StateComponent";

    /// <summary>Class of <see cref="TeleportSubobjectName"/>.</summary>
    public const string TeleportComponent =
        "/Game/Characters/States/ChooseMapLocationOnNavMesh_StateComponent.ChooseMapLocationOnNavMesh_StateComponent_C";

    /// <summary>Both tablet component classes.</summary>
    public static IReadOnlyList<string> Components { get; } = [Component, TeleportComponent];

    private const string Native = "/Script/ShooterGame.MapTargetingStateComponent";

    /// <summary>Tablet opened (clicked locations cleared).</summary>
    public const string Opened = Native + ":MulticastClearClickedLocations";

    /// <summary>One marker placed on the map.</summary>
    public const string MarkerPlaced = Native + ":MulticastRespondToValidSingleMapClick";

    /// <summary>Targets confirmed: every marker's world location.</summary>
    public const string Confirmed = Native + ":MulticastRespondToValidMapClick";

    /// <summary>Tablet closed (marker effects stopped).</summary>
    public const string Closed = Native + ":MulticastStopClickedLocationsFXCs";
}

/// <summary>Tablet component properties: where the cursor points on the map while it is open.</summary>
public sealed class MapTargetingStateDescriptor(string path) : ExportGroupDescriptor<MapTargetingStateDescriptor>
{
    public override string Path => path;
    public override object CreatePayloadInstance() => new MapTargetingStateDescriptor(path);
    public override ExportCategory Categories => ExportCategory.Ability;
    public override ExportGroupKind Kind => ExportGroupKind.Component;

    public FVector? CursorWorldLocation { get; set; }

    protected override void Configure() =>
        AddPropertyHandle(2, x => x.CursorWorldLocation).FVector();
}

/// <summary>Tablet RPCs.</summary>
public sealed class MapTargetingStateClassNetCacheDescriptor(string componentPath)
    : ClassNetCacheDescriptor<MapTargetingStateClassNetCacheDescriptor>
{
    public override string Path => componentPath + "_ClassNetCache";

    protected override void Configure()
    {
        AddFunction("MulticastClearClickedLocations", MapTargetingPaths.Opened, ExportCategory.Ability)
            .Decode(ValorantPayloadDecoders.NoParametersRpc);
        AddFunction<MapTargetingConfirmedParameters>(
            "MulticastRespondToValidMapClick", MapTargetingPaths.Confirmed, ExportCategory.Ability);
        AddFunction<MapTargetingMarkerParameters>(
            "MulticastRespondToValidSingleMapClick", MapTargetingPaths.MarkerPlaced, ExportCategory.Ability);
        AddFunction("MulticastStopClickedLocationsFXCs", MapTargetingPaths.Closed, ExportCategory.Ability)
            .Decode(ValorantPayloadDecoders.NoParametersRpc);
    }
}

/// <summary>A marker placed on the tablet.</summary>
public sealed class MapTargetingMarkerParameters : ExportGroupDescriptor<MapTargetingMarkerParameters>
{
    public override string Path => MapTargetingPaths.MarkerPlaced;
    public override ExportCategory Categories => ExportCategory.Ability;
    public override ExportGroupKind Kind => ExportGroupKind.ClassNetCache;
    public override FieldStreamGrammar Grammar => FieldStreamGrammar.FunctionParameters;

    public FVector? ClickedLocation { get; set; }

    protected override void Configure() => AddPropertyHandle(0, x => x.ClickedLocation).FVector();
}

/// <summary>Tablet targets confirmed: one world location per marker.</summary>
public sealed class MapTargetingConfirmedParameters : ExportGroupDescriptor<MapTargetingConfirmedParameters>
{
    public override string Path => MapTargetingPaths.Confirmed;
    public override ExportCategory Categories => ExportCategory.Ability;
    public override ExportGroupKind Kind => ExportGroupKind.ClassNetCache;
    public override FieldStreamGrammar Grammar => FieldStreamGrammar.FunctionParameters;

    public MapTargetingLocation[]? WorldLocation { get; set; }

    protected override void Configure() =>
        AddPropertyHandle(0, x => x.WorldLocation).RepLayoutDynamicArray<MapTargetingLocation>();
}

/// <summary>One confirmed tablet target.</summary>
public sealed class MapTargetingLocation : ExportGroupDescriptor<MapTargetingLocation>
{
    public override string Path => MapTargetingPaths.Confirmed + ":WorldLocation";
    public override ExportCategory Categories => ExportCategory.Ability;
    public override ExportGroupKind Kind => ExportGroupKind.Unknown;

    public FVector? Location { get; set; }

    protected override void Configure() => AddPropertyHandle(1, "WorldLocation", x => x.Location).FVector();
}
