namespace LastSurvivalServer.Models;

public class Weapon
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public WeaponType Type { get; set; }
    public int Damage { get; set; }
    public int AmmoCount { get; set; }
    public int MaxAmmo { get; set; }
    public float FireRate { get; set; }
    public float Range { get; set; }
    public bool IsEquipped { get; set; } = false;
    public int PlayerId { get; set; }
    public Player Player { get; set; } = null!;
}

public enum WeaponType
{
    Primary,
    Secondary
}

public class WeaponData
{
    public static readonly Dictionary<string, Weapon> DefaultWeapons = new()
    {
        ["knife"] = new Weapon
        {
            Name = "Combat Knife",
            Type = WeaponType.Primary,
            Damage = 50,
            AmmoCount = -1,
            MaxAmmo = -1,
            FireRate = 1.0f,
            Range = 2.0f
        },
        ["pistol"] = new Weapon
        {
            Name = "Pistol",
            Type = WeaponType.Secondary,
            Damage = 25,
            AmmoCount = 12,
            MaxAmmo = 12,
            FireRate = 0.5f,
            Range = 50.0f
        },
        ["rifle"] = new Weapon
        {
            Name = "Assault Rifle",
            Type = WeaponType.Secondary,
            Damage = 35,
            AmmoCount = 30,
            MaxAmmo = 30,
            FireRate = 0.1f,
            Range = 100.0f
        },
        ["shotgun"] = new Weapon
        {
            Name = "Shotgun",
            Type = WeaponType.Secondary,
            Damage = 80,
            AmmoCount = 8,
            MaxAmmo = 8,
            FireRate = 1.0f,
            Range = 20.0f
        }
    };
}
