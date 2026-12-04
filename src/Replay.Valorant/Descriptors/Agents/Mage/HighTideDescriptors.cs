using Replay.Models.Descriptors;
using Replay.Models.Net;
using Replay.Models.Unreal;
using Replay.Unreal.Parsing;

namespace Replay.Valorant.Descriptors.Agents.Mage;

/// <summary>
/// Harbor High Tide (Q): a wall manager per cast, built point by point while Harbor steers it: every
/// <c>MulticastAddAnchor</c> adds one wall segment (same parameters as Phoenix's Blaze).
/// </summary>
public sealed class HighTideWallManagerDescriptor : ExportGroupDescriptor<HighTideWallManagerDescriptor>
{
    public const string ManagerPath =
        "/Game/Characters/Mage/S0/Ability_Q/GameObject_Mage_Q_WallManager.GameObject_Mage_Q_WallManager_C";

    public override string Path => ManagerPath;
    public override ExportCategory Categories => ExportCategory.Ability;
    public override ExportGroupKind Kind => ExportGroupKind.Actor;

    public NetObjectReference? Owner { get; set; }
    public NetObjectReference? Instigator { get; set; }

    protected override void Configure()
    {
        AddProperty("Owner", x => x.Owner).ObjectNetGuid();
        AddProperty("Instigator", x => x.Instigator).ObjectNetGuid();
    }
}

/// <summary>The High Tide wall manager's RPCs.</summary>
public sealed class HighTideWallManagerClassNetCacheDescriptor : ClassNetCacheDescriptor<HighTideWallManagerClassNetCacheDescriptor>
{
    public override string Path => HighTideWallManagerDescriptor.ManagerPath + "_ClassNetCache";

    protected override void Configure()
    {
        AddFunction<HighTideAddAnchorParameters>(
            "MulticastAddAnchor",
            HighTideWallManagerDescriptor.ManagerPath + ":MulticastAddAnchor",
            ExportCategory.Ability);
    }
}

/// <summary>One High Tide wall segment: its transform (rotation, centre, scale).</summary>
public sealed class HighTideAddAnchorParameters : ExportGroupDescriptor<HighTideAddAnchorParameters>
{
    public override string Path => HighTideWallManagerDescriptor.ManagerPath + ":MulticastAddAnchor";
    public override ExportCategory Categories => ExportCategory.Ability;
    public override ExportGroupKind Kind => ExportGroupKind.ClassNetCache;
    public override FieldStreamGrammar Grammar => FieldStreamGrammar.FunctionParameters;

    public FQuat? Rotation { get; set; }
    public FVector? Translation { get; set; }
    public FVector? Scale3D { get; set; }

    protected override void Configure()
    {
        AddPropertyHandle(0, "249", x => x.Rotation).NormalizedQuaternion();
        AddProperty("Translation", x => x.Translation).FVector();
        AddProperty("Scale3D", x => x.Scale3D).FVector();
    }
}
