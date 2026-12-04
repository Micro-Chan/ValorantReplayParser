using Replay.Models.Descriptors;
using Replay.Models.Net;
using Replay.Unreal.Parsing;

namespace Replay.Valorant.Vision;

/// <summary>
/// A character's vision component (subobject <c>VisionComponent</c>). <see cref="VisibleCharacterOverrides"/> lists the
/// characters this player is forced to see: reveals from abilities such as the Spycam dart or Haunt. Ordinary line of
/// sight is not replicated.
/// </summary>
public sealed class ShooterCharacterVisionDescriptor : ExportGroupDescriptor<ShooterCharacterVisionDescriptor>
{
    public const string ClassPath = "/Script/ShooterGame.ShooterCharacterVisionComponent";

    /// <summary>Subobject name on every character.</summary>
    public const string SubobjectName = "VisionComponent";

    public override string Path => ClassPath;
    public override ExportCategory Categories => ExportCategory.Movement;
    public override ExportGroupKind Kind => ExportGroupKind.Component;

    public bool? IsActive { get; set; }
    public VisibleCharacterOverride[]? VisibleCharacterOverrides { get; set; }

    protected override void Configure()
    {
        AddPropertyHandle(1, "bIsActive", x => x.IsActive).Bool();
        AddPropertyHandle(2, x => x.VisibleCharacterOverrides).RepLayoutDynamicArray<VisibleCharacterOverride>();
    }
}

/// <summary>One character the viewer is forced to see.</summary>
public sealed class VisibleCharacterOverride : ExportGroupDescriptor<VisibleCharacterOverride>
{
    public override string Path => ShooterCharacterVisionDescriptor.ClassPath + ":VisibleCharacterOverrides";
    public override ExportCategory Categories => ExportCategory.Movement;
    public override ExportGroupKind Kind => ExportGroupKind.Unknown;

    public NetObjectReference? Character { get; set; }

    protected override void Configure() =>
        AddPropertyHandle(3, "VisibleCharacterOverrides", x => x.Character).ObjectNetGuid();
}
