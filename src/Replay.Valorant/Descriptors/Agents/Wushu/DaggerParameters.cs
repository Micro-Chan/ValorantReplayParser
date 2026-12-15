using Replay.Models.Descriptors;
using Replay.Unreal.Parsing;

namespace Replay.Valorant.Descriptors.Agents.Wushu;

public sealed class DaggerParameters : ExportGroupDescriptor<DaggerParameters>
{
    public const string Component = "/Game/Characters/Wushu/S0/Ability_X/Comp_Wushu_X_DaggerResource.Comp_Wushu_X_DaggerResource_C";
    public const string Function = "Multicast Update Daggers";
    public override string Path => Component + ":" + Function;
    public override ExportCategory Categories => ExportCategory.Ability;
    public override ExportGroupKind Kind => ExportGroupKind.ClassNetCache;
    public override FieldStreamGrammar Grammar => FieldStreamGrammar.FunctionParameters;
    public int DaggersRemaining { get; set; }
    protected override void Configure() => AddPropertyHandle(0, x => x.DaggersRemaining).Int32();
}

public sealed class DaggerClassNetCacheDescriptor : ClassNetCacheDescriptor<DaggerClassNetCacheDescriptor>
{
    public override string Path => DaggerParameters.Component + "_ClassNetCache";
    protected override void Configure() => AddFunctionHandle<DaggerParameters>(0, DaggerParameters.Function,
        DaggerParameters.Component + ":" + DaggerParameters.Function, ExportCategory.Ability);
}
