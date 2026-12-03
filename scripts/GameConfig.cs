using System.Collections.Generic;
using Godot;

namespace InkArcher;

/// <summary>单把武器的基础属性，全部来自 config/weapons.json。</summary>
public sealed class WeaponConfig
{
    public string Id = "bow";
    public string Name = "无名";
    public string Description = "";
    public float BaseDamage = 50f;
    public float ProjectileSpeed = 900f;
    public float Range = 760f;
    public float ProjectileScale = 1f;
    public Color Tint = Palette.Jade;

    /// <summary>弹体存在时间（秒），由射程与飞行速度推导。</summary>
    public float Lifetime => ProjectileSpeed <= 0.01f ? 0.5f : Range / ProjectileSpeed;
}

/// <summary>玩家与战斗的全局配置。</summary>
public sealed class GameConfig
{
    public const string ConfigPath = "res://config/weapons.json";

    public float MovementSpeed = 260f;
    public int MaxHealth = 100;
    public float AttackInterval = 0.35f;
    public float ChargeMaxTime = 1f;
    public float ChargeStationaryMultiplier = 2f;
    public float ChargeMovingMultiplier = 1.6f;

    public readonly List<WeaponConfig> Weapons = new();

    public WeaponConfig? WeaponAt(int index)
    {
        if (Weapons.Count == 0) return null;
        return Weapons[Mathf.Clamp(index, 0, Weapons.Count - 1)];
    }

    public static GameConfig Load()
    {
        var config = new GameConfig();

        if (!FileAccess.FileExists(ConfigPath))
        {
            GD.PushError($"未找到武器配置：{ConfigPath}，将使用默认值。");
            config.AddDefaults();
            return config;
        }

        using FileAccess? file = FileAccess.Open(ConfigPath, FileAccess.ModeFlags.Read);
        if (file == null)
        {
            GD.PushError($"无法读取武器配置：{ConfigPath}，将使用默认值。");
            config.AddDefaults();
            return config;
        }

        using var json = new Json();
        Error error = json.Parse(file.GetAsText());
        if (error != Error.Ok)
        {
            GD.PushError($"武器配置解析失败（第 {json.GetErrorLine()} 行）：{json.GetErrorMessage()}，将使用默认值。");
            config.AddDefaults();
            return config;
        }

        if (json.Data.VariantType != Variant.Type.Dictionary)
        {
            GD.PushError("武器配置根节点应为对象，将使用默认值。");
            config.AddDefaults();
            return config;
        }

        var root = json.Data.AsGodotDictionary();

        if (root.ContainsKey("player"))
        {
            var player = root["player"].AsGodotDictionary();
            config.MovementSpeed = ReadFloat(player, "movement_speed", config.MovementSpeed);
            config.MaxHealth = ReadInt(player, "max_health", config.MaxHealth);
        }

        if (root.ContainsKey("combat"))
        {
            var combat = root["combat"].AsGodotDictionary();
            config.AttackInterval = Mathf.Max(0.05f, ReadFloat(combat, "attack_interval", config.AttackInterval));
            config.ChargeMaxTime = Mathf.Max(0.1f, ReadFloat(combat, "charge_max_time", config.ChargeMaxTime));
            config.ChargeStationaryMultiplier = Mathf.Max(1f, ReadFloat(combat, "charge_stationary_multiplier", config.ChargeStationaryMultiplier));
            config.ChargeMovingMultiplier = Mathf.Max(1f, ReadFloat(combat, "charge_moving_multiplier", config.ChargeMovingMultiplier));
        }

        if (root.ContainsKey("weapons"))
        {
            foreach (Variant item in root["weapons"].AsGodotArray())
            {
                if (item.VariantType != Variant.Type.Dictionary) continue;
                var dict = item.AsGodotDictionary();
                config.Weapons.Add(new WeaponConfig
                {
                    Id = ReadString(dict, "id", "weapon"),
                    Name = ReadString(dict, "name", "无名"),
                    Description = ReadString(dict, "description", ""),
                    BaseDamage = Mathf.Max(0f, ReadFloat(dict, "base_damage", 50f)),
                    ProjectileSpeed = Mathf.Max(1f, ReadFloat(dict, "projectile_speed", 900f)),
                    Range = Mathf.Max(1f, ReadFloat(dict, "range", 760f)),
                    ProjectileScale = Mathf.Max(0.1f, ReadFloat(dict, "projectile_scale", 1f)),
                    Tint = Color.FromHtml(ReadString(dict, "tint", "#4E7F6A")),
                });
            }
        }

        if (config.Weapons.Count == 0) config.AddDefaults();
        return config;
    }

    private void AddDefaults()
    {
        Weapons.Add(new WeaponConfig { Id = "bow", Name = "灵弓", Description = "以气为弦，化墨为箭", Tint = Palette.Jade });
        Weapons.Add(new WeaponConfig { Id = "sword", Name = "青锋剑", Description = "飞剑出鞘，寒光一线", Tint = new Color("#4A6B7C") });
        Weapons.Add(new WeaponConfig { Id = "dao", Name = "斩魂刀", Description = "刀走偏锋，力劈山河", Tint = Palette.Cinnabar });
    }

    private static float ReadFloat(Godot.Collections.Dictionary dict, string key, float fallback)
        => dict.ContainsKey(key) ? dict[key].AsSingle() : fallback;

    private static int ReadInt(Godot.Collections.Dictionary dict, string key, int fallback)
        => dict.ContainsKey(key) ? dict[key].AsInt32() : fallback;

    private static string ReadString(Godot.Collections.Dictionary dict, string key, string fallback)
        => dict.ContainsKey(key) ? dict[key].AsString() : fallback;
}
