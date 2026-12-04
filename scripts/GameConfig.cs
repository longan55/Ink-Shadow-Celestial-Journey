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
    /// <summary>兵器类别：sword / dao / hammer / staff / bow，用于绘制与分类。</summary>
    public string Category = "bow";
    /// <summary>等级序号（1 起），同类兵器逐级增强。</summary>
    public int Tier = 1;
    public string Realm = "练气";
    public string RealmId = "qi";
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

    /// <summary>筑基及以上每次攻击消耗当前灵力上限的比例。</summary>
    public float SpiritCostPct = 0.03f;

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
    public float MovementStaminaCost = 4f;
    public float ChargeStaminaCost = 16f;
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
    public readonly List<EquipmentConfig> Equipment = new();
    public readonly List<EnemyConfig> Enemies = new();
    public CultivationConfig Cultivation = new();
    public AppearanceConfig Appearance = AppearanceConfig.CreateDefault();

    public EnemyConfig? EnemyById(string id)
    {
        foreach (EnemyConfig enemy in Enemies)
        {
            if (enemy.Id == id) return enemy;
        }
        return null;
    }

    public EquipmentConfig? EquipmentById(string id)
    {
        foreach (EquipmentConfig item in Equipment)
        {
            if (item.Id == id) return item;
        }
        return null;
    }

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

        if (root.ContainsKey("cultivation") && root["cultivation"].VariantType == Variant.Type.Dictionary)
        {
            var cultivation = root["cultivation"].AsGodotDictionary();
            config.Cultivation.TalentMin = Mathf.Max(0.1f, ReadFloat(cultivation, "talent_min", config.Cultivation.TalentMin));
            config.Cultivation.TalentMax = Mathf.Max(config.Cultivation.TalentMin,
                ReadFloat(cultivation, "talent_max", config.Cultivation.TalentMax));
            config.Cultivation.SpiritToExpRate = Mathf.Max(0f, ReadFloat(cultivation, "spirit_to_exp_rate", config.Cultivation.SpiritToExpRate));
            config.Cultivation.RegenPerCap = Mathf.Max(0f, ReadFloat(cultivation, "regen_per_cap", config.Cultivation.RegenPerCap));
            config.Cultivation.KillSpiritPct = Mathf.Max(0f, ReadFloat(cultivation, "kill_spirit_pct", config.Cultivation.KillSpiritPct));
            config.Cultivation.OrbSpiritPct = Mathf.Max(0f, ReadFloat(cultivation, "orb_spirit_pct", config.Cultivation.OrbSpiritPct));
            config.Cultivation.NoSpiritDamageMultiplier = Mathf.Clamp(
                ReadFloat(cultivation, "no_spirit_damage_multiplier", config.Cultivation.NoSpiritDamageMultiplier), 0.1f, 1f);
            config.Cultivation.EquipmentDropChance = Mathf.Clamp(
                ReadFloat(cultivation, "equipment_drop_chance", config.Cultivation.EquipmentDropChance), 0f, 1f);
            config.Cultivation.OrbMax = Mathf.Max(0, ReadInt(cultivation, "orb_max", config.Cultivation.OrbMax));
            config.Cultivation.OrbSpawnMin = Mathf.Max(0.5f, ReadFloat(cultivation, "orb_spawn_min", config.Cultivation.OrbSpawnMin));
            config.Cultivation.OrbSpawnMax = Mathf.Max(config.Cultivation.OrbSpawnMin,
                ReadFloat(cultivation, "orb_spawn_max", config.Cultivation.OrbSpawnMax));
            config.Cultivation.OrbLifetime = Mathf.Max(2f, ReadFloat(cultivation, "orb_lifetime", config.Cultivation.OrbLifetime));

            if (cultivation.ContainsKey("quality_weights")
                && cultivation["quality_weights"].VariantType == Variant.Type.Dictionary)
            {
                var weights = cultivation["quality_weights"].AsGodotDictionary();
                config.Cultivation.QualityNormal = Mathf.Max(0f, ReadFloat(weights, "normal", config.Cultivation.QualityNormal));
                config.Cultivation.QualityFine = Mathf.Max(0f, ReadFloat(weights, "fine", config.Cultivation.QualityFine));
                config.Cultivation.QualityExcellent = Mathf.Max(0f, ReadFloat(weights, "excellent", config.Cultivation.QualityExcellent));
            }

            if (cultivation.ContainsKey("stages") && cultivation["stages"].VariantType == Variant.Type.Array)
            {
                config.Cultivation.Stages.Clear();
                foreach (Variant item in cultivation["stages"].AsGodotArray())
                {
                    if (item.VariantType != Variant.Type.Dictionary) continue;
                    var dict = item.AsGodotDictionary();
                    config.Cultivation.Stages.Add(new StageConfig
                    {
                        Order = ReadInt(dict, "order", 1),
                        Level = ReadInt(dict, "level", 1),
                        Realm = ReadString(dict, "realm", "练气"),
                        RealmId = ReadString(dict, "realm_id", "qi"),
                        Stage = ReadString(dict, "stage", "一层"),
                        Scale = Mathf.Max(0.01f, ReadFloat(dict, "scale", 0.16f)),
                        MoveScale = Mathf.Max(0.1f, ReadFloat(dict, "move_scale", 0.78f)),
                        SpiritCap = Mathf.Max(1f, ReadFloat(dict, "spirit_cap", 40f)),
                        ExpNext = Mathf.Max(0f, ReadFloat(dict, "exp_next", 80f)),
                    });
                }
            }

            if (config.Cultivation.Stages.Count == 0) config.AddDefaultStages();
        }

        // 装备与兵器改为 res://assets 下的资源资产，按类别目录加载。
        config.Equipment.Clear();
        config.Equipment.AddRange(AssetLibrary.LoadEquipment());
        config.Weapons.Clear();
        config.Weapons.AddRange(AssetLibrary.LoadWeapons());

        if (root.ContainsKey("appearance") && root["appearance"].VariantType == Variant.Type.Dictionary)
        {
            var appearance = root["appearance"].AsGodotDictionary();
            var parsed = new AppearanceConfig();
            if (appearance.ContainsKey("genders"))
            {
                foreach (Variant item in appearance["genders"].AsGodotArray())
                {
                    if (item.VariantType == Variant.Type.String) parsed.Genders.Add(item.AsString());
                }
            }
            if (appearance.ContainsKey("hairs"))
            {
                foreach (Variant item in appearance["hairs"].AsGodotArray())
                {
                    if (item.VariantType == Variant.Type.String) parsed.Hairs.Add(item.AsString());
                }
            }
            config.Appearance = parsed;
            if (config.Appearance.Genders.Count == 0 || config.Appearance.Hairs.Count == 0)
            {
                config.Appearance = AppearanceConfig.CreateDefault();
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

        if (config.SpiritRoots.Count == 0) config.AddDefaultRoots();
        if (config.Weapons.Count == 0) config.AddDefaults();
        if (config.Cultivation.Stages.Count == 0) config.AddDefaultStages();
        if (config.Equipment.Count == 0) config.AddDefaultEquipment();
        config.LoadEnemyAssets();
        TuningStore.Apply(config);
        return config;
    }

    /// <summary>妖兽资产：优先读取 res://assets/enemies，缺失时回落内置数据，再叠加界面调整。</summary>
    private void LoadEnemyAssets()
    {
        Enemies.Clear();
        Enemies.AddRange(AssetLibrary.LoadEnemies());
        if (Enemies.Count == 0) AddDefaultEnemies();
        EnemyTuningStore.Apply(Enemies);
    }

    private void AddDefaults()
    {
        if (SpiritRoots.Count == 0) AddDefaultRoots();
        if (Cultivation.Stages.Count == 0) AddDefaultStages();
        if (Equipment.Count == 0) AddDefaultEquipment();
        // 资源缺失时的兵器兜底：5 类 × 4 级，数值随等级递增。
        string[] suffixes = { "qi", "foundation", "core", "nascent" };
        string[] realms = { "练气", "筑基", "结丹", "元婴" };
        float[] tierScale = { 1f, 2.4f, 5.0f, 9.0f };

        void AddWeapon(string category, string[] names, string description, float damage,
            float speed, float range, float cost, string style, string tint, string effect)
        {
            for (int t = 0; t < suffixes.Length; t++)
            {
                Weapons.Add(new WeaponConfig
                {
                    Id = $"{category}_{suffixes[t]}",
                    Name = names[t],
                    Description = description,
                    Category = category,
                    Tier = t + 1,
                    Realm = realms[t],
                    RealmId = suffixes[t],
                    BaseDamage = damage * tierScale[t],
                    ProjectileSpeed = speed,
                    Range = range,
                    SpiritCost = cost + t * 2f,
                    SpiritCostPct = Mathf.Clamp(0.025f + t * 0.005f, 0f, 1f),
                    AttackStyle = style,
                    Tint = Color.FromHtml(tint),
                    Effect = effect,
                    PierceCount = effect == "pierce" ? 1 + t : 0,
                    PierceFalloff = 0.85f - t * 0.03f,
                    WoundBonus = 0.15f + t * 0.05f,
                    StunDuration = 0.6f + t * 0.1f,
                    Knockback = effect == "knockback" ? 900f + t * 150f
                        : effect == "stun" ? 200f + t * 40f : 0f,
                    DotDamage = effect == "dot" ? 5f + t * 2f : 0f,
                });
            }
        }

        AddWeapon("sword", new[] { "青锋剑", "霜纹剑", "流光剑", "太虚剑" },
            "飞剑出鞘，寒光一线｜穿云裂石", 62f, 1150f, 980f, 6f, "qi", "#4A6B7C", "pierce");
        AddWeapon("dao", new[] { "斩魂刀", "裂岳刀", "血煞刀", "焚天刀" },
            "刀走偏锋，力劈山河｜重伤易伤", 76f, 900f, 620f, 7f, "qi", "#B23A2E", "wound");
        AddWeapon("hammer", new[] { "震岳锤", "碎星锤", "镇魂锤", "混元锤" },
            "一锤定音，山石俱裂｜震魂眩晕", 112f, 620f, 300f, 9f, "qi", "#7A5A34", "stun");
        AddWeapon("staff", new[] { "青竹棍", "灵藤棍", "龙脊棍", "定海棍" },
            "棍扫千军，竹影随风｜横扫击退", 54f, 900f, 320f, 8f, "thrust", "#5F7F4F", "knockback");
        AddWeapon("bow", new[] { "灵弓", "月华弓", "星陨弓", "射日弓" },
            "以气为弦，化墨为箭｜箭附蚀伤", 44f, 1250f, 1500f, 5f, "qi", "#4E7F6A", "dot");

        LoadEnemyAssets();
    }

    /// <summary>妖兽兜底：每个大境界三种形态，倍率略低于同阶玩家。</summary>
    private void AddDefaultEnemies()
    {
        Enemies.Clear();

        void Add(string id, string name, string description, int tier, string realmId,
            string shape, string body, string accent, float scale, float hp, float damage,
            float speed, float weight)
        {
            Enemies.Add(new EnemyConfig
            {
                Id = id, Name = name, Description = description, Tier = tier, RealmId = realmId,
                Shape = shape, BodyColor = Color.FromHtml(body), AccentColor = Color.FromHtml(accent),
                Scale = scale, HealthMul = hp, DamageMul = damage, SpeedMul = speed, Weight = weight,
            });
        }

        Add("ink_blob", "墨魇", "最寻常的墨色妖影，动作迟缓，成群出没。", 1, "qi",
            "blob", "#1A1C1A", "#C8402F", 1f, 0.92f, 0.9f, 0.92f, 3f);
        Add("grey_wolf", "灰狼", "山中饿狼所化，扑击迅猛，皮薄血少。", 1, "qi",
            "beast", "#3C3A34", "#B8863E", 0.95f, 0.82f, 1.02f, 1.16f, 2f);
        Add("wandering_soul", "游魂", "含怨而死的残魂，飘忽不定，气血较厚。", 1, "qi",
            "ghost", "#2E3A3C", "#4E7F8C", 1.05f, 1.06f, 0.86f, 0.94f, 1.2f);

        Add("stone_imp", "石魈", "山石受灵所化的四足妖物，皮糙肉厚。", 2, "foundation",
            "beast", "#4A453C", "#9A7B44", 1.08f, 1.12f, 0.96f, 0.9f, 2f);
        Add("cursed_shade", "咒影", "缠满咒文的幽影，出手带蚀。", 2, "foundation",
            "wraith", "#2C2836", "#7C67C4", 1f, 0.94f, 1.08f, 1.04f, 1.5f);
        Add("blood_bat", "血蝠", "伏于洞窟的血蝠，成群突袭。", 2, "foundation",
            "ghost", "#4A2226", "#C8402F", 0.92f, 0.78f, 1.05f, 1.2f, 1.5f);

        Add("dark_scale_beast", "玄甲兽", "玄色重甲覆身，气血极厚、行动缓慢。", 3, "core",
            "beast", "#24262A", "#6B4F82", 1.18f, 1.24f, 1.05f, 0.82f, 2f);
        Add("soul_binder", "缚魂鬼", "以锁链缚魂为食，来去无声。", 3, "core",
            "ghost", "#262E34", "#4E7F8C", 1.06f, 1.02f, 1.14f, 1.02f, 1.5f);
        Add("wrath_shade", "煞影", "煞气凝成的细长妖影，爪利如刀。", 3, "core",
            "wraith", "#2A1E24", "#B23A2E", 1.04f, 0.92f, 1.22f, 1.12f, 1.5f);

        Add("ancient_nightmare", "太古凶魇", "远古战场所遗的凶魇，威压摄人。", 4, "nascent",
            "wraith", "#1E1A24", "#7C67C4", 1.3f, 1.12f, 1.2f, 1.02f, 1.5f);
        Add("starfall_beast", "星陨兽", "吞食星光而生的巨兽，重甲难破。", 4, "nascent",
            "beast", "#262A34", "#D8C48A", 1.36f, 1.34f, 1.1f, 0.88f, 2f);
        Add("faceless_shade", "无面幽影", "没有面目的幽影，疾行如风。", 4, "nascent",
            "ghost", "#20262A", "#4E7F6A", 1.12f, 0.96f, 1.16f, 1.22f, 1.5f);
    }

    /// <summary>境界表兜底，数值与 weapons.json 保持一致。</summary>
    private void AddDefaultStages()
    {
        Cultivation.Stages.Clear();

        void Add(int order, int level, string realm, string realmId, string stage,
            float scale, float moveScale, float cap, float expNext)
        {
            Cultivation.Stages.Add(new StageConfig
            {
                Order = order, Level = level, Realm = realm, RealmId = realmId, Stage = stage,
                Scale = scale, MoveScale = moveScale, SpiritCap = cap, ExpNext = expNext,
            });
        }

        Add(1, 1, "练气", "qi", "一层", 0.16f, 0.78f, 40f, 80f);
        Add(2, 2, "练气", "qi", "二层", 0.20f, 0.80f, 50f, 110f);
        Add(3, 3, "练气", "qi", "三层", 0.25f, 0.82f, 62f, 150f);
        Add(4, 4, "练气", "qi", "四层", 0.31f, 0.84f, 76f, 200f);
        Add(5, 5, "练气", "qi", "五层", 0.38f, 0.86f, 92f, 270f);
        Add(6, 6, "练气", "qi", "六层", 0.46f, 0.88f, 110f, 600f);
        Add(7, 8, "筑基", "foundation", "初期", 0.85f, 0.96f, 200f, 900f);
        Add(8, 9, "筑基", "foundation", "中期", 1.00f, 1.00f, 260f, 1400f);
        Add(9, 10, "筑基", "foundation", "后期", 1.18f, 1.04f, 330f, 3600f);
        Add(10, 12, "结丹", "core", "初期", 2.20f, 1.12f, 800f, 4800f);
        Add(11, 13, "结丹", "core", "中期", 2.60f, 1.16f, 1050f, 6400f);
        Add(12, 14, "结丹", "core", "后期", 3.10f, 1.20f, 1350f, 18000f);
        Add(13, 19, "元婴", "nascent", "初期", 6.00f, 1.30f, 3600f, 24000f);
        Add(14, 20, "元婴", "nascent", "中期", 7.20f, 1.34f, 4600f, 32000f);
        Add(15, 21, "元婴", "nascent", "后期", 8.60f, 1.38f, 5800f, 42000f);
        Add(16, 22, "元婴", "nascent", "后期巅峰", 10.20f, 1.42f, 7200f, 56000f);
        Add(17, 23, "元婴", "nascent", "圆满", 12.00f, 1.46f, 9000f, 0f);
    }

    /// <summary>20 件服装兜底：5 槽位 × 4 大境界，品质统一按优良基准。</summary>
    private void AddDefaultEquipment()
    {
        // 资源缺失时的装备兜底：护甲 / 护腿 / 靴子 / 手套 / 储物袋 × 4 级。
        Equipment.Clear();

        string[] suffixes = { "qi", "foundation", "core", "nascent" };
        string[] realms = { "练气", "筑基", "结丹", "元婴" };
        string[] colors = { "#8A7A63", "#4E7F6A", "#6B4F82", "#D8C48A" };
        float[] growth = { 1f, 2.2f, 4.4f, 7.5f };

        void Add(string id, string name, string slot, int tier, string color, string shape,
            string effect, float hp = 0f, float dr = 0f, float move = 0f, float spirit = 0f,
            float regen = 0f, float damage = 0f, float crit = 0f, int capacity = 0)
        {
            Equipment.Add(new EquipmentConfig
            {
                Id = id, Name = name, SlotId = slot, Slot = EquipmentText.ParseSlot(slot),
                Tier = tier, Realm = realms[tier - 1], RealmId = suffixes[tier - 1],
                ColorHex = color, Color = Color.FromHtml(color), Shape = shape, Effect = effect,
                HpPct = hp, Dr = dr, MovePct = move, SpiritPct = spirit, RegenPct = regen,
                DamagePct = damage, Crit = crit, Capacity = capacity,
            });
        }

        string[][] names =
        {
            new[] { "青布道袍", "云纹法衣", "玄光羽衣", "太虚仙袍" },
            new[] { "麻布长裤", "灵纹束裤", "玄玉战裙", "星河云裳" },
            new[] { "布履", "踏云靴", "疾风战靴", "虚空云履" },
            new[] { "粗布手套", "灵纹护手", "紫金护腕", "太清玄手" },
            new[] { "粗布囊", "灵纹袋", "玄玉囊", "乾坤袋" },
        };

        for (int t = 0; t < 4; t++)
        {
            int tier = t + 1;
            float k = growth[t];
            Add($"armor_{suffixes[t]}", names[0][t], "armor", tier, colors[t], "robe", "护体",
                hp: 0.05f * k, dr: 0.02f * k, move: -0.02f);
            Add($"legs_{suffixes[t]}", names[1][t], "legs", tier, colors[t], "robe", "疾行",
                move: 0.02f * k, dr: 0.01f * k);
            Add($"boots_{suffixes[t]}", names[2][t], "boots", tier, colors[t], "robe", "踏云",
                move: 0.03f * k, crit: 0.01f * k);
            Add($"gloves_{suffixes[t]}", names[3][t], "gloves", tier, colors[t], "robe", "灵握",
                damage: 0.02f * k, crit: 0.01f * k);
            Add($"pouch_{suffixes[t]}", names[4][t], "pouch", tier, colors[t], "robe", "纳物",
                spirit: 0.03f * k, regen: 0.02f * k, capacity: 4 * tier);
        }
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
