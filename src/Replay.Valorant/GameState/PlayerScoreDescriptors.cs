using Replay.Models.Descriptors;
using Replay.Unreal.Parsing;

namespace Replay.Valorant.GameState;

/// <summary>
/// A player's scoreboard kills, deaths and assists (<c>BasicCombatStatsComponent</c> subobject), running totals for the
/// match as the game counts them.
/// </summary>
public sealed class BasicCombatStatsDescriptor : ExportGroupDescriptor<BasicCombatStatsDescriptor>
{
    public const string ClassPath = "/Script/ShooterGame.BasicCombatStatsComponent";

    public override string Path => ClassPath;
    public override ExportCategory Categories => ExportCategory.GameState;
    public override ExportGroupKind Kind => ExportGroupKind.Component;

    /// <summary>Kills so far.</summary>
    public int AggregateKills { get; set; }

    /// <summary>Deaths so far.</summary>
    public int AggregateDeaths { get; set; }

    /// <summary>Assists so far.</summary>
    public int AggregateAssists { get; set; }

    protected override void Configure()
    {
        AddProperty(x => x.AggregateKills, ExportCategory.GameState).Int32();
        AddProperty(x => x.AggregateDeaths, ExportCategory.GameState).Int32();
        AddProperty(x => x.AggregateAssists, ExportCategory.GameState).Int32();
    }
}

/// <summary>A player's combat score (<c>PlayerScoreComponent</c> subobject); ACS is this divided by rounds played.</summary>
public sealed class PlayerScoreDescriptor : ExportGroupDescriptor<PlayerScoreDescriptor>
{
    public const string ClassPath = "/Script/ShooterGame.PlayerScoreComponent";

    public override string Path => ClassPath;
    public override ExportCategory Categories => ExportCategory.GameState;
    public override ExportGroupKind Kind => ExportGroupKind.Component;

    /// <summary>Combat score so far.</summary>
    public int Score { get; set; }

    protected override void Configure() => AddProperty(x => x.Score, ExportCategory.GameState).Int32();
}
