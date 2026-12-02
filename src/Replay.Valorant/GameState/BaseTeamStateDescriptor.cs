using Replay.Models.Descriptors;
using Replay.Unreal.Parsing;

namespace Replay.Valorant.GameState;

/// <summary>
/// One team (<c>/Script/ShooterGame.BaseTeamState</c>). Players point at it through
/// <see cref="BombPlayerStateDescriptor.AssignedTeamState"/>; <see cref="AresRoundResult.WinningTeam"/> names it.
/// </summary>
public sealed class BaseTeamStateDescriptor : ExportGroupDescriptor<BaseTeamStateDescriptor>
{
    public override string Path => "/Script/ShooterGame.BaseTeamState";
    public override ExportCategory Categories => ExportCategory.GameState;
    public override ExportGroupKind Kind => ExportGroupKind.Actor;

    /// <summary>The side the team started the match on.</summary>
    public AresTeamRole InitialRole { get; set; }

    /// <summary>The side the team is playing now (swaps at half time and in overtime).</summary>
    public AresTeamRole TeamRole { get; set; }

    /// <summary>Rounds won so far.</summary>
    public int Wins { get; set; }

    /// <summary>Match points (same as <see cref="Wins"/> in standard matches).</summary>
    public int Points { get; set; }

    /// <summary>Total loadout value of the team's players this round.</summary>
    public int LoadoutValue { get; set; }

    /// <summary>Average loadout value per player this round.</summary>
    public int AverageLoadoutValue { get; set; }

    protected override void Configure()
    {
        AddProperty(x => x.InitialRole, ExportCategory.GameState).EnumRemainingBits();
        AddProperty(x => x.TeamRole, ExportCategory.GameState).EnumRemainingBits();
        AddProperty(x => x.Wins, ExportCategory.GameState).Int32();
        AddProperty(x => x.Points, ExportCategory.GameState).Int32();
        AddProperty(x => x.LoadoutValue, ExportCategory.GameState).Int32();
        AddProperty(x => x.AverageLoadoutValue, ExportCategory.GameState).Int32();
    }
}
