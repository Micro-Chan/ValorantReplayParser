using Replay.Models.Descriptors;
using Replay.Valorant.AbilitySystem;

namespace Replay.Valorant.Descriptors;

public sealed class AresAbilitySystemComponentClassNetCacheDescriptor : ClassNetCacheDescriptor<AresAbilitySystemComponentClassNetCacheDescriptor>
{
    public override string Path => "/Script/ShooterGame.AresAbilitySystemComponent_ClassNetCache";

    protected override void Configure()
    {
        AddFunction(
            "ClientActivateAbility",
            "/Script/ShooterGame.AresAbilitySystemComponent:ClientActivateAbility",
            ExportCategory.Ability);

        // Native FastArray of the character's buffs and debuffs, sent independently of replicated properties.
        AddFunction(
                ActiveGameplayEffectsDecoder.FieldName,
                ActiveGameplayEffectsDecoder.ComponentPath + ":" + ActiveGameplayEffectsDecoder.FieldName,
                ExportCategory.Ability)
            .Decode(new ActiveGameplayEffectsDecoder());
    }
}
