namespace Replay.Valorant.Economy;

/// <summary>Where a shop item goes in the inventory.</summary>
public enum ValorantShopSlot
{
    /// <summary>Pistols and the Shorty.</summary>
    Sidearm,

    /// <summary>SMGs, shotguns, rifles, snipers, machine guns.</summary>
    Primary,

    /// <summary>Light Armor, Regen Shield, Heavy Armor.</summary>
    Armor,
}

/// <summary>One buy-menu item.</summary>
/// <param name="Name">Display name, e.g. <c>Vandal</c>, <c>Regen Shield</c>.</param>
/// <param name="Slot">Sidearm, primary or armor.</param>
/// <param name="Cost">Price in credits (the Classic is free).</param>
/// <param name="ItemClass">Short class of the item actor, e.g. <c>AssaultRifle_AK</c>, <c>PlasmaArmorItem</c>.</param>
/// <param name="ArmorPoints">
/// For armor, the damage it absorbs when full: Light Armor and Regen Shield 25, Heavy Armor 50 (Regen Shield refills
/// its 25 from a 50-point reserve); 0 for guns.
/// </param>
public sealed record ValorantShopItem(string Name, ValorantShopSlot Slot, int Cost, string ItemClass, int ArmorPoints = 0);

/// <summary>
/// The buy menu, prices from the 13.11 game files (each <c>*Purchase</c>/<c>*Purchasable</c> asset's <c>Cost</c>;
/// docs/REVERSE_ENGINEERING_NOTES.md "Economy"). Items are found by the class of the item actor
/// (<c>AssaultRifle_AK</c>) or of its purchasable (<c>AK47WeaponPurchase</c>).
/// </summary>
public static class ValorantShop
{
    private static readonly Dictionary<string, ValorantShopItem> ByClass = Build();

    /// <summary>Every item.</summary>
    public static IReadOnlyCollection<ValorantShopItem> Items { get; } = ByClass.Values.Distinct().ToArray();

    /// <summary>The item for an item actor or purchasable class, by short name or path; null for anything else.</summary>
    public static ValorantShopItem? Find(string? classNameOrPath) =>
        ShortName(classNameOrPath) is { } name && ByClass.TryGetValue(name, out var item) ? item : null;

    private static string? ShortName(string? path)
    {
        if (string.IsNullOrEmpty(path))
        {
            return null;
        }

        var name = path[(path.LastIndexOfAny(['.', '/']) + 1)..];
        if (name.StartsWith("Default__", StringComparison.Ordinal))
        {
            name = name["Default__".Length..];
        }

        return name.EndsWith("_C", StringComparison.Ordinal) ? name[..^2] : name;
    }

    private static Dictionary<string, ValorantShopItem> Build()
    {
        var map = new Dictionary<string, ValorantShopItem>(StringComparer.Ordinal);

        void Add(string name, ValorantShopSlot slot, int cost, string itemClass, string purchaseClass, int armorPoints = 0)
        {
            var item = new ValorantShopItem(name, slot, cost, itemClass, armorPoints);
            map.Add(itemClass, item);
            map.Add(purchaseClass, item);
        }

        const ValorantShopSlot S = ValorantShopSlot.Sidearm, P = ValorantShopSlot.Primary, A = ValorantShopSlot.Armor;
        Add("Classic", S, 0, "BasePistol", "BasePistolPurchase");
        Add("Shorty", S, 300, "SawedOffShotgun", "SawedOffShotgunPurchase");
        Add("Frenzy", S, 450, "AutomaticPistol", "AutomaticPistolPurchase");
        Add("Ghost", S, 500, "LugerPistol", "LugerPistolPurchase");
        Add("Bandit", S, 600, "CompactPistol", "Compact_Purchasable");
        Add("Sheriff", S, 800, "RevolverPistol", "RevolverPistolPurchase");
        Add("Stinger", P, 1100, "Vector", "VectorPurchase");
        Add("Spectre", P, 1600, "SubMachineGun_MP5", "MP5WeaponPurchase");
        Add("Bucky", P, 850, "PumpShotgun", "PumpShotgunPurchase");
        Add("Judge", P, 1850, "AutomaticShotgun", "Autoshotgun_Purchase");
        Add("Bulldog", P, 2050, "AssaultRifle_Burst", "BurstPurchase");
        Add("Guardian", P, 2250, "DMR", "DMRWeaponPurchase");
        Add("Phantom", P, 2900, "AssaultRifle_ACR", "ACRWeaponPurchase");
        Add("Vandal", P, 2900, "AssaultRifle_AK", "AK47WeaponPurchase");
        Add("Warden", P, 2900, "BattleRifle", "BattleRifle_Purchasable");
        Add("Marshal", P, 950, "LeverSniperRifle", "LeverSniperRiflePurchase");
        Add("Outlaw", P, 2400, "DS_Gun", "DS_Gun_Purchasable");
        Add("Operator", P, 4700, "BoltSniper", "BoltSniperRiflePurchase");
        Add("Ares", P, 1600, "LightMachineGun", "LightMachineGunPurchase");
        Add("Odin", P, 3200, "HeavyMachineGun", "HeavyMachineGunPurchase");
        Add("Light Armor", A, 400, "LightArmorItem", "LightArmorPurchasable", 25);
        Add("Regen Shield", A, 650, "PlasmaArmorItem", "PlasmaArmorPurchasable", 25);
        Add("Heavy Armor", A, 1000, "HeavyArmorItem", "HeavyArmorPurchasable", 50);
        return map;
    }
}
