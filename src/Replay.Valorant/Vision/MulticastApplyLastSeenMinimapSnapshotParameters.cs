using Replay.Models.Descriptors;
using Replay.Models.Unreal;
using Replay.Unreal.Parsing;

namespace Replay.Valorant.Vision;

/// <summary>
/// <c>ShooterCharacter:MulticastApplyLastSeenMinimapSnapshot</c>: the "last seen here" marker enemies keep on their
/// minimap when a reveal of this character ends.
/// </summary>
public sealed class MulticastApplyLastSeenMinimapSnapshotParameters
    : ExportGroupDescriptor<MulticastApplyLastSeenMinimapSnapshotParameters>
{
    public const string FunctionName = "MulticastApplyLastSeenMinimapSnapshot";
    public const string ExportPath = "/Script/ShooterGame.ShooterCharacter:" + FunctionName;

    public override string Path => ExportPath;
    public override ExportCategory Categories => ExportCategory.Movement;
    public override ExportGroupKind Kind => ExportGroupKind.ClassNetCache;
    public override FieldStreamGrammar Grammar => FieldStreamGrammar.FunctionParameters;

    /// <summary>World position of the marker.</summary>
    public FVector? SnapshotLocation { get; set; }

    /// <summary>Facing as a horizontal unit vector (Z = 0).</summary>
    public FVector? SnapshotFacing { get; set; }

    protected override void Configure()
    {
        AddPropertyHandle(0, x => x.SnapshotLocation).FVector();
        AddPropertyHandle(1, x => x.SnapshotFacing).FVector();
    }
}
