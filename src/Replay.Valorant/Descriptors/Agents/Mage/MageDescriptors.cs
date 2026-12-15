using Replay.Models.Descriptors;
using Replay.Valorant.Descriptors.Agents.Mage.TidalWave;
using Replay.Valorant.Nearsights.Descriptors;
using static Replay.Valorant.Descriptors.Agents.AbilityDescriptorRegistration;

namespace Replay.Valorant.Descriptors.Agents.Mage;

public static class MageDescriptors
{
    public static List<ExportGroupDescriptor> CreateDescriptors()
    {
        return
        [
            new MageAgentDescriptor(),
            Equipment("/Game/Characters/Mage/S0/Ability_4/Ability_Mage_4_SplashGrenade.Ability_Mage_4_SplashGrenade_C"),
            Equipment("/Game/Characters/Mage/S0/Ability_E/Ability_Mage_E_WorldSmoke.Ability_Mage_E_WorldSmoke_C"),
            Equipment("/Game/Characters/Mage/S0/Ability_Q/Ability_Mage_Q_Wall.Ability_Mage_Q_Wall_C"),
            Projectile("/Game/Characters/Mage/S0/Ability_E/Projectile_Mage_E_WorldSmoke.Projectile_Mage_E_WorldSmoke_C"),
            new MageWallDescriptor(),
            new HighTideWallManagerDescriptor(),
            new CoveAbilityDescriptor(),
            new HarborNearsightProjectileDescriptor(),
            new HarborNearsightSourceDescriptor(),
            .. TidalWaveDescriptors.CreateExportDescriptors(),
        ];
    }

    public static IReadOnlyList<ClassNetCacheDescriptor> CreateClassNetCacheDescriptors() =>
    [
        new HighTideWallManagerClassNetCacheDescriptor(),
        NearsightProjectileClassNetCacheDescriptors.CreateStopProjectile(NearsightPaths.HarborProjectile, 3),
        .. TidalWaveDescriptors.CreateClassNetCacheDescriptors(),
    ];
}
