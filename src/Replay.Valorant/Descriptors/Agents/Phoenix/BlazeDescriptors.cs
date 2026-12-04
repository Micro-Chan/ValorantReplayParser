using Replay.Models.Descriptors;
using Replay.Models.Net;
using Replay.Models.Unreal;
using Replay.Unreal.Parsing;

namespace Replay.Valorant.Descriptors.Agents.Phoenix;

/// <summary>
/// Phoenix Blaze (C): one wall manager per Phoenix that lives for the whole match. Each wall is built point by point
/// while Phoenix steers it: every <c>MulticastAddSmokeScreenPoint</c> adds one wall segment (the same call as Viper's
/// Toxic Screen manager).
/// </summary>
public sealed class BlazeWallManagerDescriptor : ExportGroupDescriptor<BlazeWallManagerDescriptor>
{
    public const string ManagerPath =
        "/Game/Characters/Phoenix/S0/Ability_Q/Production/GameObject_Phoenix_Q_FlameWallManager_Production.GameObject_Phoenix_Q_FlameWallManager_Production_C";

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

/// <summary>The Blaze wall manager's RPCs.</summary>
public sealed class BlazeWallManagerClassNetCacheDescriptor : ClassNetCacheDescriptor<BlazeWallManagerClassNetCacheDescriptor>
{
    public override string Path => BlazeWallManagerDescriptor.ManagerPath + "_ClassNetCache";

    protected override void Configure()
    {
        AddFunction<BlazeAddWallPointParameters>(
            "MulticastAddSmokeScreenPoint",
            BlazeWallManagerDescriptor.ManagerPath + ":MulticastAddSmokeScreenPoint",
            ExportCategory.Ability);
    }
}

/// <summary>One Blaze wall segment: its transform (rotation, centre, scale).</summary>
public sealed class BlazeAddWallPointParameters : ExportGroupDescriptor<BlazeAddWallPointParameters>
{
    public override string Path => BlazeWallManagerDescriptor.ManagerPath + ":MulticastAddSmokeScreenPoint";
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
