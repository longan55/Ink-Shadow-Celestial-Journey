using System.Collections.Generic;
using Godot;

namespace InkArcher;

/// <summary>
/// 汇总 res://assets 下按类别存放的装备与兵器资源，并转换为运行时配置。
/// 目录为空时返回空列表，由 GameConfig 回落到内置兜底数据。
/// </summary>
public static class AssetLibrary
{
    public static readonly string[] EquipmentDirs =
    {
        "res://assets/equipment/armor",
        "res://assets/equipment/legs",
        "res://assets/equipment/boots",
        "res://assets/equipment/gloves",
        "res://assets/equipment/pouch",
    };

    public static readonly string[] WeaponDirs =
    {
        "res://assets/weapons/sword",
        "res://assets/weapons/dao",
        "res://assets/weapons/hammer",
        "res://assets/weapons/staff",
        "res://assets/weapons/bow",
    };

    public static readonly string[] EnemyDirs =
    {
        "res://assets/enemies/qi",
        "res://assets/enemies/foundation",
        "res://assets/enemies/core",
        "res://assets/enemies/nascent",
    };

    public static List<EquipmentConfig> LoadEquipment()
    {
        var result = new List<EquipmentConfig>();
        foreach (string dir in EquipmentDirs)
        {
            foreach (string path in ResourcePaths(dir))
            {
                if (ResourceLoader.Load(path) is not EquipmentData data) continue;
                result.Add(new EquipmentConfig
                {
                    Id = data.Id,
                    Name = data.Name,
                    SlotId = data.SlotId,
                    Slot = EquipmentText.ParseSlot(data.SlotId),
                    Tier = data.Tier,
                    Realm = data.Realm,
                    RealmId = data.RealmId,
                    Shape = data.Shape,
                    ColorHex = data.ColorHex,
                    Color = Color.FromHtml(data.ColorHex),
                    Effect = data.EffectName,
                    MovePct = data.MovePct,
                    SpiritPct = data.SpiritPct,
                    RegenPct = data.RegenPct,
                    HpPct = data.HpPct,
                    DamagePct = data.DamagePct,
                    Dr = data.Dr,
                    Crit = data.Crit,
                    Capacity = data.Capacity,
                });
            }
        }

        result.Sort((a, b) =>
        {
            int bySlot = ((int)a.Slot).CompareTo((int)b.Slot);
            if (bySlot != 0) return bySlot;
            int byTier = a.Tier.CompareTo(b.Tier);
            return byTier != 0 ? byTier : string.CompareOrdinal(a.Id, b.Id);
        });
        return result;
    }

    public static List<WeaponConfig> LoadWeapons()
    {
        var result = new List<WeaponConfig>();
        foreach (string dir in WeaponDirs)
        {
            foreach (string path in ResourcePaths(dir))
            {
                if (ResourceLoader.Load(path) is not WeaponData data) continue;
                result.Add(new WeaponConfig
                {
                    Id = data.Id,
                    Name = data.Name,
                    Description = data.Description,
                    Category = data.Category,
                    Tier = data.Tier,
                    Realm = data.Realm,
                    RealmId = data.RealmId,
                    BaseDamage = data.BaseDamage,
                    ProjectileSpeed = Mathf.Max(1f, data.ProjectileSpeed),
                    Range = Mathf.Max(1f, data.Range),
                    ProjectileScale = Mathf.Max(0.1f, data.ProjectileScale),
                    SpiritCost = data.SpiritCost,
                    SpiritCostPct = Mathf.Clamp(data.SpiritCostPct, 0f, 1f),
                    AttackStyle = data.AttackStyle,
                    Tint = Color.FromHtml(data.TintHex),
                    Effect = data.Effect,
                    PierceCount = Mathf.Max(0, data.PierceCount),
                    PierceFalloff = Mathf.Clamp(data.PierceFalloff, 0.1f, 1f),
                    WoundBonus = data.WoundBonus,
                    WoundDuration = Mathf.Max(0.1f, data.WoundDuration),
                    StunDuration = Mathf.Max(0f, data.StunDuration),
                    Knockback = Mathf.Max(0f, data.Knockback),
                    DotDamage = Mathf.Max(0f, data.DotDamage),
                    DotDuration = Mathf.Max(0.1f, data.DotDuration),
                    DotInterval = Mathf.Max(0.1f, data.DotInterval),
                });
            }
        }

        result.Sort((a, b) =>
        {
            int byCategory = string.CompareOrdinal(a.Category, b.Category);
            if (byCategory != 0) return byCategory;
            int byTier = a.Tier.CompareTo(b.Tier);
            return byTier != 0 ? byTier : string.CompareOrdinal(a.Id, b.Id);
        });
        return result;
    }

    public static List<EnemyConfig> LoadEnemies()
    {
        var result = new List<EnemyConfig>();
        foreach (string dir in EnemyDirs)
        {
            foreach (string path in ResourcePaths(dir))
            {
                if (ResourceLoader.Load(path) is not EnemyData data) continue;
                result.Add(new EnemyConfig
                {
                    Id = data.Id,
                    Name = data.Name,
                    Description = data.Description,
                    RealmId = data.RealmId,
                    Tier = data.Tier,
                    Shape = data.Shape,
                    BodyColor = Color.FromHtml(data.BodyHex),
                    AccentColor = Color.FromHtml(data.AccentHex),
                    Scale = Mathf.Max(0.4f, data.Scale),
                    HealthMul = Mathf.Max(0.1f, data.HealthMul),
                    DamageMul = Mathf.Max(0.1f, data.DamageMul),
                    SpeedMul = Mathf.Max(0.1f, data.SpeedMul),
                    Weight = Mathf.Max(0f, data.Weight),
                });
            }
        }

        result.Sort((a, b) =>
        {
            int byTier = a.Tier.CompareTo(b.Tier);
            return byTier != 0 ? byTier : string.CompareOrdinal(a.Id, b.Id);
        });
        return result;
    }

    private static IEnumerable<string> ResourcePaths(string dir)
    {
        using DirAccess? access = DirAccess.Open(dir);
        if (access == null) yield break;

        foreach (string file in access.GetFiles())
        {
            if (file.EndsWith(".tres") || file.EndsWith(".res")) yield return $"{dir}/{file}";
        }
    }
}
