using Replay.Models.Descriptors;
using Replay.Valorant.Flashes.Descriptors;
using static Replay.Valorant.Descriptors.Agents.AbilityDescriptorRegistration;

namespace Replay.Valorant.Descriptors.Agents.Phoenix;

public static class PhoenixDescriptors
{
    public static List<ExportGroupDescriptor> CreateDescriptors()
    {
        return
        [
            new PhoenixAgentDescriptor(),
            Equipment("/Game/Characters/Phoenix/S0/Ability_E/Production/Ability_Phoenix_E_FlareCurve_Production.Ability_Phoenix_E_FlareCurve_Production_C"),
            Equipment("/Game/Characters/Phoenix/S0/Ability_Q/Production/Ability_Phoenix_Q_FireballWall_Production.Ability_Phoenix_Q_FireballWall_Production_C"),
            Equipment("/Game/Characters/Phoenix/S0/Ability_4/Production/Ability_Phoenix_4_Molotov_Production.Ability_Phoenix_4_Molotov_Production_C"),
            Projectile("/Game/Characters/Phoenix/S0/Ability_4/Production/Projectile_Phoenix_4_Molotov_Production.Projectile_Phoenix_4_Molotov_Production_C"),
            new FlameWallDescriptor(),
            new BlazeWallManagerDescriptor(),
            new PhoenixLeftFlashProjectileDescriptor(),
            new PhoenixRightFlashProjectileDescriptor(),
        ];
    }

    public static IReadOnlyList<ClassNetCacheDescriptor> CreateClassNetCacheDescriptors() =>
    [
        new BlazeWallManagerClassNetCacheDescriptor(),
        FlashProjectileClassNetCacheDescriptors.CreateStopProjectile(FlashPaths.PhoenixLeftProjectile),
        FlashProjectileClassNetCacheDescriptors.CreateStopProjectile(FlashPaths.PhoenixRightProjectile),
    ];
}
