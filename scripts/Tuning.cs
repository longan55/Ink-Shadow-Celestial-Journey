using System;
using System.Collections.Generic;
using Godot;

namespace InkArcher;

/// <summary>一条可在大厅「数据配置」页调整的数值。</summary>
public sealed class TuningEntry
{
    public string Key = "";
    public string Label = "";
    public float Min;
    public float Max;
    public float Step = 1f;
    public bool Percent;
    public int Decimals;
    public Func<GameConfig, float> Get = _ => 0f;
    public Action<GameConfig, float> Set = (_, _) => { };

    public float Clamp(float value) => Mathf.Clamp(value, Min, Max);

    public string Format(float value) => Percent
        ? $"{value * 100f:0.#}%"
        : Decimals > 0 ? value.ToString($"F{Decimals}") : $"{value:0}";
}

/// <summary>
/// 大厅数据配置：读写 user://tuning.json，覆盖 config/weapons.json 中的基础数值。
/// 覆盖只影响本机运行，不改动项目内配置文件。
/// </summary>
public static class TuningStore
{
    public const string SavePath = "user://tuning.json";

    public static readonly List<TuningEntry> Entries = Build();

    private static List<TuningEntry> Build() => new()
    {
        new TuningEntry
        {
            Key = "player.movement_speed", Label = "基础移速（点）", Min = 20f, Max = 400f,
            Get = c => c.MovementSpeed, Set = (c, v) => c.MovementSpeed = v,
        },
        new TuningEntry
        {
            Key = "player.max_health", Label = "基础气血", Min = 20f, Max = 2000f, Step = 5f,
            Get = c => c.MaxHealth, Set = (c, v) => c.MaxHealth = v,
        },
        new TuningEntry
        {
            Key = "player.max_spirit", Label = "基础灵力", Min = 0f, Max = 3000f, Step = 5f,
            Get = c => c.MaxSpirit, Set = (c, v) => c.MaxSpirit = v,
        },
        new TuningEntry
        {
            Key = "player.max_stamina", Label = "体力上限", Min = 10f, Max = 500f, Step = 5f,
            Get = c => c.MaxStamina, Set = (c, v) => c.MaxStamina = v,
        },
        new TuningEntry
        {
            Key = "player.attack_speed", Label = "攻击速度", Min = 0.2f, Max = 4f, Step = 0.05f, Decimals = 2,
            Get = c => c.AttackSpeed, Set = (c, v) => c.AttackSpeed = v,
        },
        new TuningEntry
        {
            Key = "player.crit_rate", Label = "基础暴击率", Min = 0f, Max = 1f, Step = 0.01f, Percent = true,
            Get = c => c.CritRate, Set = (c, v) => c.CritRate = v,
        },
        new TuningEntry
        {
            Key = "player.crit_effect", Label = "暴击效果", Min = 0f, Max = 5f, Step = 0.05f, Decimals = 2,
            Get = c => c.CritEffect, Set = (c, v) => c.CritEffect = v,
        },
        new TuningEntry
        {
            Key = "player.spirit_regen", Label = "基础回灵 / 秒", Min = 0f, Max = 100f, Step = 0.5f, Decimals = 1,
            Get = c => c.SpiritRegen, Set = (c, v) => c.SpiritRegen = v,
        },
        new TuningEntry
        {
            Key = "player.stamina_regen", Label = "体力回复 / 秒", Min = 0f, Max = 200f, Step = 1f,
            Get = c => c.StaminaRegen, Set = (c, v) => c.StaminaRegen = v,
        },
        new TuningEntry
        {
            Key = "player.movement_stamina_cost", Label = "移动耗体力 / 秒", Min = 0f, Max = 100f, Step = 1f,
            Get = c => c.MovementStaminaCost, Set = (c, v) => c.MovementStaminaCost = v,
        },
        new TuningEntry
        {
            Key = "player.charge_stamina_cost", Label = "蓄力耗体力 / 秒", Min = 0f, Max = 200f, Step = 1f,
            Get = c => c.ChargeStaminaCost, Set = (c, v) => c.ChargeStaminaCost = v,
        },
        new TuningEntry
        {
            Key = "combat.attack_interval", Label = "基础出手间隔", Min = 0.05f, Max = 2f, Step = 0.01f, Decimals = 2,
            Get = c => c.AttackInterval, Set = (c, v) => c.AttackInterval = v,
        },
        new TuningEntry
        {
            Key = "combat.charge_max_time", Label = "蓄满所需时间", Min = 0.1f, Max = 5f, Step = 0.05f, Decimals = 2,
            Get = c => c.ChargeMaxTime, Set = (c, v) => c.ChargeMaxTime = v,
        },
        new TuningEntry
        {
            Key = "combat.charge_stationary_multiplier", Label = "定身蓄力上限", Min = 1f, Max = 6f, Step = 0.05f, Decimals = 2,
            Get = c => c.ChargeStationaryMultiplier, Set = (c, v) => c.ChargeStationaryMultiplier = v,
        },
        new TuningEntry
        {
            Key = "combat.charge_moving_multiplier", Label = "移步蓄力上限", Min = 1f, Max = 6f, Step = 0.05f, Decimals = 2,
            Get = c => c.ChargeMovingMultiplier, Set = (c, v) => c.ChargeMovingMultiplier = v,
        },
        new TuningEntry
        {
            Key = "cultivation.talent_min", Label = "天赋下限", Min = 0.1f, Max = 3f, Step = 0.01f, Decimals = 2,
            Get = c => c.Cultivation.TalentMin, Set = (c, v) => c.Cultivation.TalentMin = v,
        },
        new TuningEntry
        {
            Key = "cultivation.talent_max", Label = "天赋上限", Min = 0.1f, Max = 3f, Step = 0.01f, Decimals = 2,
            Get = c => c.Cultivation.TalentMax, Set = (c, v) => c.Cultivation.TalentMax = v,
        },
        new TuningEntry
        {
            Key = "cultivation.spirit_to_exp_rate", Label = "灵力转修为", Min = 0f, Max = 10f, Step = 0.1f, Decimals = 2,
            Get = c => c.Cultivation.SpiritToExpRate, Set = (c, v) => c.Cultivation.SpiritToExpRate = v,
        },
        new TuningEntry
        {
            Key = "cultivation.kill_spirit_pct", Label = "击杀回灵比例", Min = 0f, Max = 1f, Step = 0.01f, Percent = true,
            Get = c => c.Cultivation.KillSpiritPct, Set = (c, v) => c.Cultivation.KillSpiritPct = v,
        },
        new TuningEntry
        {
            Key = "cultivation.orb_spirit_pct", Label = "灵球回灵比例", Min = 0f, Max = 1f, Step = 0.01f, Percent = true,
            Get = c => c.Cultivation.OrbSpiritPct, Set = (c, v) => c.Cultivation.OrbSpiritPct = v,
        },
        new TuningEntry
        {
            Key = "cultivation.equipment_drop_chance", Label = "装备掉落概率", Min = 0f, Max = 1f, Step = 0.01f, Percent = true,
            Get = c => c.Cultivation.EquipmentDropChance, Set = (c, v) => c.Cultivation.EquipmentDropChance = v,
        },
    };

    public static void Apply(GameConfig config)
    {
        if (!FileAccess.FileExists(SavePath)) return;
        using FileAccess? file = FileAccess.Open(SavePath, FileAccess.ModeFlags.Read);
        if (file == null) return;

        using var json = new Json();
        if (json.Parse(file.GetAsText()) != Error.Ok) return;
        if (json.Data.VariantType != Variant.Type.Dictionary) return;

        var root = json.Data.AsGodotDictionary();
        foreach (TuningEntry entry in Entries)
        {
            if (!root.ContainsKey(entry.Key)) continue;
            entry.Set(config, entry.Clamp(root[entry.Key].AsSingle()));
        }
    }

    public static void Save(GameConfig config)
    {
        var root = new Godot.Collections.Dictionary();
        foreach (TuningEntry entry in Entries) root[entry.Key] = (double)entry.Get(config);

        using FileAccess? file = FileAccess.Open(SavePath, FileAccess.ModeFlags.Write);
        if (file == null)
        {
            GD.PushError($"无法写入数据配置：{SavePath}");
            return;
        }
        file.StoreString(Json.Stringify(root, "\t"));
    }

    public static void ResetToFileDefaults()
    {
        if (FileAccess.FileExists(SavePath)) DirAccess.RemoveAbsolute(SavePath);
    }
}
