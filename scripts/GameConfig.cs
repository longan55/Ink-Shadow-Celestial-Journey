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
    public float SpiritCost = 6f;
    /// <summary>攻击形态：qi 为飞行虚影，thrust 为原地伸长戳击。</summary>
    public string AttackStyle = "qi";
    public Color Tint = Palette.Jade;

    // 武器特殊效果，全部来自 weapons.json 的 effect 节点。
    public string Effect = "";
    public int PierceCount;                 // 剑：可额外穿透的目标数
    public float PierceFalloff = 0.8f;      // 剑：每穿透一个目标后的伤害倍率
    public float WoundBonus = 0.25f;        // 刀：重伤期间目标受到伤害的提升
    public float WoundDuration = 4f;        // 刀：重伤持续时间（秒）
    public float StunDuration = 0.8f;       // 锤：眩晕持续时间（秒）
    public float Knockback;                 // 锤 / 棍：命中击退强度
    public float DotDamage = 6f;            // 弓：每跳持续伤害
    public float DotDuration = 3f;          // 弓：持续伤害总时长（秒）
    public float DotInterval = 0.5f;        // 弓：持续伤害间隔（秒）

    public string EffectName => Effect switch
    {
        "pierce" => "穿透",
        "wound" => "重伤",
        "stun" => "眩晕",
        "knockback" => "击退",
        "dot" => "蚀伤",
        _ => "",
    };

    /// <summary>弹体存在时间（秒），由射程与飞行速度推导。</summary>
    public float Lifetime => ProjectileSpeed <= 0.01f ? 0.5f : Range / ProjectileSpeed;
}

/// <summary>玩家与战斗的全局配置。</summary>
public sealed class GameConfig
{
    public const string ConfigPath = "res://config/weapons.json";

    // 人物基础属性；最终属性 = 基础值 + 灵根加成（见 PlayerStats.Build）。
    public float MovementSpeed = 100f;
    public float MovementPixelsPerPoint = 2.6f;
    public float MaxHealth = 100f;
    public float MaxSpirit = 100f;
    public float MaxStamina = 100f;
    public float AttackSpeed = 1f;
    public float CritRate;
    public float CritEffect = 1f;
    public float SpiritRegen = 2f;
    public float StaminaRegen = 24f;
    public float MovementStaminaCost = 8f;
    public float ChargeStaminaCost = 22f;
    public float ExhaustedMoveMultiplier = 0.55f;

    public float AttackInterval = 0.35f;
    public float ChargeMaxTime = 1f;
    public float ChargeStationaryMultiplier = 2f;
    public float ChargeMovingMultiplier = 1.6f;
    public float NoSpiritDamageMultiplier = 0.65f;

    // 灵力球：随机刷新，消散时间与所含灵力成正比。
    public float OrbValueMin = 10f;
    public float OrbValueMax = 22f;
    public float OrbLifetimePerPoint = 0.35f;
    public float OrbMinLifetime = 3f;
    public float OrbMaxLifetime = 14f;
    public float OrbSpawnInterval = 5f;
    public int OrbMaxCount = 8;
    public float OrbPickupRadius = 30f;
    public float OrbSpawnMinDistance = 180f;

    // 空手攻击：向前打出一道墨色气浪。
    public float UnarmedDamage = 26f;
    public float UnarmedSpeed = 640f;
    public float UnarmedRange = 430f;
    public float UnarmedInterval = 0.5f;

    public readonly List<WeaponConfig> Weapons = new();
    public readonly List<SpiritRootConfig> SpiritRoots = new();

    public WeaponConfig? WeaponById(string id)
    {
        foreach (WeaponConfig weapon in Weapons)
        {
            if (weapon.Id == id) return weapon;
        }
        return null;
    }

    public SpiritRootConfig? SpiritRootById(string id)
    {
        foreach (SpiritRootConfig root in SpiritRoots)
        {
            if (root.Id == id) return root;
        }
        return null;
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
            config.MovementSpeed = Mathf.Max(1f, ReadFloat(player, "movement_speed", config.MovementSpeed));
            config.MovementPixelsPerPoint = Mathf.Max(0.1f, ReadFloat(player, "movement_pixels_per_point", config.MovementPixelsPerPoint));
            config.MaxHealth = Mathf.Max(1f, ReadFloat(player, "max_health", config.MaxHealth));
            config.MaxSpirit = Mathf.Max(0f, ReadFloat(player, "max_spirit", config.MaxSpirit));
            config.MaxStamina = Mathf.Max(1f, ReadFloat(player, "max_stamina", config.MaxStamina));
            config.AttackSpeed = Mathf.Max(0.1f, ReadFloat(player, "attack_speed", config.AttackSpeed));
            config.CritRate = Mathf.Clamp(ReadFloat(player, "crit_rate", config.CritRate), 0f, 1f);
            config.CritEffect = Mathf.Max(0f, ReadFloat(player, "crit_effect", config.CritEffect));
            config.SpiritRegen = Mathf.Max(0f, ReadFloat(player, "spirit_regen", config.SpiritRegen));
            config.StaminaRegen = Mathf.Max(0f, ReadFloat(player, "stamina_regen", config.StaminaRegen));
            config.MovementStaminaCost = Mathf.Max(0f, ReadFloat(player, "movement_stamina_cost", config.MovementStaminaCost));
            config.ChargeStaminaCost = Mathf.Max(0f, ReadFloat(player, "charge_stamina_cost", config.ChargeStaminaCost));
            config.ExhaustedMoveMultiplier = Mathf.Clamp(
                ReadFloat(player, "exhausted_move_multiplier", config.ExhaustedMoveMultiplier), 0.1f, 1f);
        }

        if (root.ContainsKey("spirit_roots"))
        {
            foreach (Variant item in root["spirit_roots"].AsGodotArray())
            {
                if (item.VariantType != Variant.Type.Dictionary) continue;
                var dict = item.AsGodotDictionary();
                var spiritRoot = new SpiritRootConfig
                {
                    Id = ReadString(dict, "id", "none"),
                    Name = ReadString(dict, "name", "灵根"),
                    Element = ReadString(dict, "element", "无"),
                    Summary = ReadString(dict, "summary", ""),
                    Description = ReadString(dict, "description", ""),
                    Color = Color.FromHtml(ReadString(dict, "color", "#262824")),
                    Implemented = ReadBool(dict, "implemented", true),
                };

                if (dict.ContainsKey("bonuses") && dict["bonuses"].VariantType == Variant.Type.Dictionary)
                {
                    var bonuses = dict["bonuses"].AsGodotDictionary();
                    spiritRoot.MoveSpeedAdd = ReadFloat(bonuses, "movement_speed", 0f);
                    spiritRoot.MaxHealthAdd = ReadFloat(bonuses, "max_health", 0f);
                    spiritRoot.MaxSpiritAdd = ReadFloat(bonuses, "max_spirit", 0f);
                    spiritRoot.AttackSpeedAdd = ReadFloat(bonuses, "attack_speed", 0f);
                    spiritRoot.CritRateAdd = ReadFloat(bonuses, "crit_rate", 0f);
                    spiritRoot.CritDamageAdd = ReadFloat(bonuses, "crit_damage", 0f);
                    spiritRoot.DamageBonusAdd = ReadFloat(bonuses, "damage_bonus", 0f);
                    spiritRoot.DamageReductionAdd = ReadFloat(bonuses, "damage_reduction", 0f);
                    spiritRoot.SpiritRegenAdd = ReadFloat(bonuses, "spirit_regen", 0f);
                }

                // 异灵根的专属机制参数。
                if (dict.ContainsKey("exotic") && dict["exotic"].VariantType == Variant.Type.Dictionary)
                {
                    var exotic = dict["exotic"].AsGodotDictionary();
                    spiritRoot.ParalysisPerHit = Mathf.Max(0f, ReadFloat(exotic, "paralysis_per_hit", 0f));
                    spiritRoot.ParalysisThreshold = Mathf.Max(1f, ReadFloat(exotic, "paralysis_threshold", 100f));
                    spiritRoot.ParalysisDecay = Mathf.Max(0f, ReadFloat(exotic, "paralysis_decay", 0f));
                    spiritRoot.ThunderStunDuration = Mathf.Max(0f, ReadFloat(exotic, "stun_duration", 0f));
                    spiritRoot.KnockbackMultiplier = Mathf.Max(0f, ReadFloat(exotic, "knockback_multiplier", 1f));
                    spiritRoot.DrainHealthPercent = Mathf.Max(0f, ReadFloat(exotic, "drain_health_percent", 0f));
                    spiritRoot.DrainSpiritPercent = Mathf.Max(0f, ReadFloat(exotic, "drain_spirit_percent", 0f));
                    spiritRoot.SoulStackDamageBonus = Mathf.Max(0f, ReadFloat(exotic, "soul_stack_damage_bonus", 0f));
                    spiritRoot.SoulStackMoveBonus = Mathf.Max(0f, ReadFloat(exotic, "soul_stack_move_bonus", 0f));
                    spiritRoot.SoulMaxStacks = Mathf.Max(0, ReadInt(exotic, "soul_max_stacks", 0));
                    spiritRoot.SoulDuration = Mathf.Max(0f, ReadFloat(exotic, "soul_duration", 0f));
                }

                config.SpiritRoots.Add(spiritRoot);
            }
        }

        if (root.ContainsKey("combat"))
        {
            var combat = root["combat"].AsGodotDictionary();
            config.AttackInterval = Mathf.Max(0.05f, ReadFloat(combat, "attack_interval", config.AttackInterval));
            config.ChargeMaxTime = Mathf.Max(0.1f, ReadFloat(combat, "charge_max_time", config.ChargeMaxTime));
            config.ChargeStationaryMultiplier = Mathf.Max(1f, ReadFloat(combat, "charge_stationary_multiplier", config.ChargeStationaryMultiplier));
            config.ChargeMovingMultiplier = Mathf.Max(1f, ReadFloat(combat, "charge_moving_multiplier", config.ChargeMovingMultiplier));
            config.NoSpiritDamageMultiplier = Mathf.Clamp(
                ReadFloat(combat, "no_spirit_damage_multiplier", config.NoSpiritDamageMultiplier), 0.1f, 1f);
            config.UnarmedDamage = Mathf.Max(1f, ReadFloat(combat, "unarmed_damage", config.UnarmedDamage));
            config.UnarmedSpeed = Mathf.Max(1f, ReadFloat(combat, "unarmed_speed", config.UnarmedSpeed));
            config.UnarmedRange = Mathf.Max(1f, ReadFloat(combat, "unarmed_range", config.UnarmedRange));
            config.UnarmedInterval = Mathf.Max(0.05f, ReadFloat(combat, "unarmed_interval", config.UnarmedInterval));
        }

        if (root.ContainsKey("spirit_orbs"))
        {
            var orbs = root["spirit_orbs"].AsGodotDictionary();
            config.OrbValueMin = Mathf.Max(1f, ReadFloat(orbs, "value_min", config.OrbValueMin));
            config.OrbValueMax = Mathf.Max(config.OrbValueMin, ReadFloat(orbs, "value_max", config.OrbValueMax));
            config.OrbLifetimePerPoint = Mathf.Max(0.01f, ReadFloat(orbs, "lifetime_per_point", config.OrbLifetimePerPoint));
            config.OrbMinLifetime = Mathf.Max(0.5f, ReadFloat(orbs, "min_lifetime", config.OrbMinLifetime));
            config.OrbMaxLifetime = Mathf.Max(config.OrbMinLifetime, ReadFloat(orbs, "max_lifetime", config.OrbMaxLifetime));
            config.OrbSpawnInterval = Mathf.Max(0.5f, ReadFloat(orbs, "spawn_interval", config.OrbSpawnInterval));
            config.OrbMaxCount = Mathf.Max(1, ReadInt(orbs, "max_count", config.OrbMaxCount));
            config.OrbPickupRadius = Mathf.Max(4f, ReadFloat(orbs, "pickup_radius", config.OrbPickupRadius));
            config.OrbSpawnMinDistance = Mathf.Max(0f, ReadFloat(orbs, "spawn_min_distance", config.OrbSpawnMinDistance));
        }

        if (root.ContainsKey("weapons"))
        {
            foreach (Variant item in root["weapons"].AsGodotArray())
            {
                if (item.VariantType != Variant.Type.Dictionary) continue;
                var dict = item.AsGodotDictionary();
                var weapon = new WeaponConfig
                {
                    Id = ReadString(dict, "id", "weapon"),
                    Name = ReadString(dict, "name", "无名"),
                    Description = ReadString(dict, "description", ""),
                    BaseDamage = Mathf.Max(0f, ReadFloat(dict, "base_damage", 50f)),
                    ProjectileSpeed = Mathf.Max(1f, ReadFloat(dict, "projectile_speed", 900f)),
                    Range = Mathf.Max(1f, ReadFloat(dict, "range", 760f)),
                    ProjectileScale = Mathf.Max(0.1f, ReadFloat(dict, "projectile_scale", 1f)),
                    SpiritCost = Mathf.Max(0f, ReadFloat(dict, "spirit_cost", 6f)),
                    AttackStyle = ReadString(dict, "attack_style", "qi"),
                    Tint = Color.FromHtml(ReadString(dict, "tint", "#4E7F6A")),
                };

                if (dict.ContainsKey("effect") && dict["effect"].VariantType == Variant.Type.Dictionary)
                {
                    var effect = dict["effect"].AsGodotDictionary();
                    weapon.Effect = ReadString(effect, "type", "");
                    weapon.PierceCount = Mathf.Max(0, ReadInt(effect, "pierce_count", weapon.PierceCount));
                    weapon.PierceFalloff = Mathf.Clamp(ReadFloat(effect, "pierce_falloff", weapon.PierceFalloff), 0.1f, 1f);
                    weapon.WoundBonus = Mathf.Max(0f, ReadFloat(effect, "wound_bonus", weapon.WoundBonus));
                    weapon.WoundDuration = Mathf.Max(0.1f, ReadFloat(effect, "wound_duration", weapon.WoundDuration));
                    weapon.StunDuration = Mathf.Max(0f, ReadFloat(effect, "stun_duration", weapon.StunDuration));
                    weapon.Knockback = Mathf.Max(0f, ReadFloat(effect, "knockback", weapon.Knockback));
                    weapon.DotDamage = Mathf.Max(0f, ReadFloat(effect, "dot_damage", weapon.DotDamage));
                    weapon.DotDuration = Mathf.Max(0.1f, ReadFloat(effect, "dot_duration", weapon.DotDuration));
                    weapon.DotInterval = Mathf.Max(0.1f, ReadFloat(effect, "dot_interval", weapon.DotInterval));
                }

                config.Weapons.Add(weapon);
            }
        }

        if (config.SpiritRoots.Count == 0) config.AddDefaultRoots();
        if (config.Weapons.Count == 0) config.AddDefaults();
        return config;
    }

    private void AddDefaults()
    {
        if (SpiritRoots.Count == 0) AddDefaultRoots();
        Weapons.Add(new WeaponConfig
        {
            Id = "bow", Name = "灵弓", Description = "以气为弦，化墨为箭｜超远射程 · 箭附蚀伤",
            BaseDamage = 44f, ProjectileSpeed = 1250f, Range = 1500f, SpiritCost = 5f,
            Tint = Palette.Jade, Effect = "dot",
            DotDamage = 6f, DotDuration = 3f, DotInterval = 0.5f,
        });
        Weapons.Add(new WeaponConfig
        {
            Id = "sword", Name = "青锋剑", Description = "剑气出鞘，寒光一线｜远距直线 · 穿透",
            BaseDamage = 62f, ProjectileSpeed = 1150f, Range = 980f, SpiritCost = 6f,
            Tint = new Color("#4A6B7C"), Effect = "pierce",
            PierceCount = 2, PierceFalloff = 0.8f,
        });
        Weapons.Add(new WeaponConfig
        {
            Id = "dao", Name = "斩魂刀", Description = "刀气凛冽，力劈山河｜中距直线 · 重伤",
            BaseDamage = 76f, ProjectileSpeed = 900f, Range = 620f, SpiritCost = 7f,
            Tint = Palette.Cinnabar, Effect = "wound",
            WoundBonus = 0.25f, WoundDuration = 4f,
        });
        Weapons.Add(new WeaponConfig
        {
            Id = "hammer", Name = "震岳锤", Description = "锤罡破空，山石俱裂｜近距直线 · 眩晕",
            BaseDamage = 112f, ProjectileSpeed = 620f, Range = 300f, SpiritCost = 9f,
            Tint = new Color("#7A5A34"), Effect = "stun",
            StunDuration = 0.8f, Knockback = 260f,
        });
        Weapons.Add(new WeaponConfig
        {
            Id = "staff", Name = "青竹棍", Description = "棍随意长，直取敌身｜伸长戳击 · 强力击退",
            BaseDamage = 54f, Range = 320f, SpiritCost = 8f, AttackStyle = "thrust",
            Tint = new Color("#5F7F4F"), Effect = "knockback",
            Knockback = 1150f,
        });
    }

    /// <summary>配置缺失时的灵根兜底，数值与 weapons.json 保持一致。</summary>
    private void AddDefaultRoots()
    {
        SpiritRoots.Add(new SpiritRootConfig
        {
            Id = "metal", Name = "金灵根", Element = "金", Summary = "暴击 +15%",
            Description = "锐金之气，锋芒毕露。攻击有 15% 概率造成暴击。",
            Color = new Color("#B9924A"), CritRateAdd = 0.15f,
        });
        SpiritRoots.Add(new SpiritRootConfig
        {
            Id = "wood", Name = "木灵根", Element = "木", Summary = "攻速 +20%",
            Description = "生生不息，出手如风。攻击速度提升 20%。",
            Color = new Color("#4E7F6A"), AttackSpeedAdd = 0.20f,
        });
        SpiritRoots.Add(new SpiritRootConfig
        {
            Id = "water", Name = "水灵根", Element = "水", Summary = "灵力 +50 · 回复 +3/s",
            Description = "上善若水，灵息绵长。灵力上限 +50，灵力回复 +3/秒。",
            Color = new Color("#3E6E8C"), MaxSpiritAdd = 50f, SpiritRegenAdd = 3f,
        });
        SpiritRoots.Add(new SpiritRootConfig
        {
            Id = "fire", Name = "火灵根", Element = "火", Summary = "伤害 +15%",
            Description = "焚天烈焰，灼尽妖邪。造成的伤害提升 15%。",
            Color = new Color("#B23A2E"), DamageBonusAdd = 0.15f,
        });
        SpiritRoots.Add(new SpiritRootConfig
        {
            Id = "earth", Name = "土灵根", Element = "土", Summary = "体力 +30 · 减伤 10%",
            Description = "厚土载物，不动如山。体力上限 +30，受到的伤害降低 10%。",
            Color = new Color("#8A6B45"), MaxHealthAdd = 30f, DamageReductionAdd = 0.10f,
        });
        SpiritRoots.Add(new SpiritRootConfig
        {
            Id = "thunder", Name = "雷灵根", Element = "雷", Summary = "麻痹 · 眩晕",
            Description = "紫电加身，雷息入体。每次命中累积麻痹，积满后令目标眩晕 1.2 秒。",
            Color = new Color("#7C67C4"), Implemented = true,
            ParalysisPerHit = 25f, ParalysisThreshold = 100f, ParalysisDecay = 15f,
            ThunderStunDuration = 1.2f,
        });
        SpiritRoots.Add(new SpiritRootConfig
        {
            Id = "wind", Name = "风灵根", Element = "风", Summary = "击退 +60%",
            Description = "御风逐影，势若奔雷。所有攻击的击退效果提升 60%。",
            Color = new Color("#4F9E86"), Implemented = true, KnockbackMultiplier = 1.6f,
        });
        SpiritRoots.Add(new SpiritRootConfig
        {
            Id = "dark", Name = "暗灵根", Element = "暗", Summary = "噬血 · 夺魄",
            Description = "暗噬精魄，以敌养己。攻击吸取气血与灵力；击杀敌人叠加噬魂，提升伤害与移速。",
            Color = new Color("#6B3F82"), Implemented = true,
            DrainHealthPercent = 0.05f, DrainSpiritPercent = 0.10f,
            SoulStackDamageBonus = 0.02f, SoulStackMoveBonus = 0.01f,
            SoulMaxStacks = 10, SoulDuration = 8f,
        });
    }

    private static float ReadFloat(Godot.Collections.Dictionary dict, string key, float fallback)
        => dict.ContainsKey(key) ? dict[key].AsSingle() : fallback;

    private static string ReadString(Godot.Collections.Dictionary dict, string key, string fallback)
        => dict.ContainsKey(key) ? dict[key].AsString() : fallback;

    private static int ReadInt(Godot.Collections.Dictionary dict, string key, int fallback)
        => dict.ContainsKey(key) ? Mathf.RoundToInt(dict[key].AsSingle()) : fallback;

    private static bool ReadBool(Godot.Collections.Dictionary dict, string key, bool fallback)
        => dict.ContainsKey(key) ? dict[key].AsBool() : fallback;
}
