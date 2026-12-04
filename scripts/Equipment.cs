using System.Collections.Generic;
using Godot;

namespace InkArcher;

/// <summary>装备槽位；兵器由 WeaponConfig 与 Progress.WeaponId 单独管理。</summary>
public enum EquipmentSlot
{
    Armor = 0,
    Legs = 1,
    Boots = 2,
    Gloves = 3,
    Pouch = 4,
}

/// <summary>装备品质：普通 / 优良 / 极品。品质只缩放该件装备的百分比效果。</summary>
public enum EquipmentQuality
{
    Normal,
    Fine,
    Excellent,
}

public static class EquipmentText
{
    public static string SlotName(EquipmentSlot slot) => slot switch
    {
        EquipmentSlot.Armor => "护甲",
        EquipmentSlot.Legs => "护腿",
        EquipmentSlot.Boots => "靴子",
        EquipmentSlot.Gloves => "手套",
        EquipmentSlot.Pouch => "储物袋",
        _ => "装备",
    };

    public static string QualityName(EquipmentQuality quality) => quality switch
    {
        EquipmentQuality.Normal => "普通",
        EquipmentQuality.Fine => "优良",
        _ => "极品",
    };

    public static Color QualityColor(EquipmentQuality quality) => quality switch
    {
        EquipmentQuality.Normal => new Color("#8A8A82"),
        EquipmentQuality.Fine => new Color("#4E7F6A"),
        _ => new Color("#B9924A"),
    };

    public static EquipmentSlot ParseSlot(string id) => id switch
    {
        "armor" or "top" => EquipmentSlot.Armor,
        "legs" or "bottom" => EquipmentSlot.Legs,
        "boots" or "shoes" => EquipmentSlot.Boots,
        "gloves" => EquipmentSlot.Gloves,
        "pouch" => EquipmentSlot.Pouch,
        _ => EquipmentSlot.Armor,
    };

    public static EquipmentQuality ParseQuality(string name) => name switch
    {
        "normal" => EquipmentQuality.Normal,
        "excellent" => EquipmentQuality.Excellent,
        _ => EquipmentQuality.Fine,
    };

    public static string QualityKey(EquipmentQuality quality) => quality switch
    {
        EquipmentQuality.Normal => "normal",
        EquipmentQuality.Excellent => "excellent",
        _ => "fine",
    };
}

/// <summary>一件装备模板，来源为 res://assets/equipment 下的资源。</summary>
public sealed class EquipmentConfig
{
    public string Id = "equipment";
    public string Name = "无名装备";
    public string SlotId = "armor";
    public EquipmentSlot Slot = EquipmentSlot.Armor;
    public int Tier = 1;
    public string Realm = "练气";
    public string RealmId = "qi";
    public Color Color = new("#DCD3BE");
    public string ColorHex = "#DCD3BE";
    /// <summary>绘制外形，仅护甲使用。</summary>
    public string Shape = "robe";
    public string Effect = "";
    public int Capacity;

    // 百分比效果；实际生效值再乘品质倍率。
    public float MovePct;
    public float SpiritPct;
    public float RegenPct;
    public float HpPct;
    public float DamagePct;
    public float Dr;
    public float Crit;

    /// <summary>属性摘要，供大厅与 HUD 展示。</summary>
    public string BonusText()
    {
        var parts = new List<string>();
        if (HpPct != 0f) parts.Add($"气血 {HpPct * 100f:+0;-0;0}%");
        if (Dr != 0f) parts.Add($"减伤 {Dr * 100f:+0;-0;0}%");
        if (MovePct != 0f) parts.Add($"移速 {MovePct * 100f:+0;-0;0}%");
        if (SpiritPct != 0f) parts.Add($"灵力 {SpiritPct * 100f:+0;-0;0}%");
        if (RegenPct != 0f) parts.Add($"回灵 {RegenPct * 100f:+0;-0;0}%");
        if (DamagePct != 0f) parts.Add($"伤害 {DamagePct * 100f:+0;-0;0}%");
        if (Crit != 0f) parts.Add($"暴击 {Crit * 100f:+0;-0;0}%");
        if (Capacity != 0) parts.Add($"储物 +{Capacity}");
        return string.Join(" · ", parts);
    }
}

/// <summary>已穿在身上的装备：模板 + 掉落时确定的品质倍率。</summary>
public sealed class EquippedItem
{
    public EquipmentConfig Config = null!;
    public EquipmentQuality Quality = EquipmentQuality.Fine;
    public float Multiplier = 1f;

    /// <summary>自动比较用的粗略评分：等级优先，其次品质倍率。</summary>
    public float Score => Config.Tier * 1000f + Multiplier;

    public Color QualityColor => EquipmentText.QualityColor(Quality);
    public string QualityName => EquipmentText.QualityName(Quality);
}

/// <summary>五个装备槽位的穿戴结果，并汇总所有加成。</summary>
public sealed class EquipmentLoadout
{
    private readonly EquippedItem?[] _items = new EquippedItem?[5];

    public EquippedItem? Get(EquipmentSlot slot) => _items[(int)slot];

    public void Set(EquippedItem item) => _items[(int)item.Config.Slot] = item;

    public void Clear(EquipmentSlot slot) => _items[(int)slot] = null;

    public bool Has(EquipmentSlot slot) => _items[(int)slot] != null;

    public float MovePct => Sum(item => item.Config.MovePct);
    public float SpiritPct => Sum(item => item.Config.SpiritPct);
    public float RegenPct => Sum(item => item.Config.RegenPct);
    public float HpPct => Sum(item => item.Config.HpPct);
    public float DamagePct => Sum(item => item.Config.DamagePct);
    public float Dr => Sum(item => item.Config.Dr);
    public float Crit => Sum(item => item.Config.Crit);
    public int Capacity => (int)Sum(item => item.Config.Capacity);

    public IEnumerable<EquippedItem> Items
    {
        get
        {
            foreach (EquippedItem? item in _items)
            {
                if (item != null) yield return item;
            }
        }
    }

    private float Sum(System.Func<EquippedItem, float> selector)
    {
        float total = 0f;
        foreach (EquippedItem? item in _items)
        {
            if (item != null) total += selector(item) * item.Multiplier;
        }
        return total;
    }
}

/// <summary>人物外观选项：只保留性别与发型，服饰由装备决定。</summary>
public sealed class AppearanceConfig
{
    public readonly List<string> Genders = new();
    public readonly List<string> Hairs = new();

    public string DefaultGender => Genders.Count > 0 ? Genders[0] : "男";
    public string DefaultHair => Hairs.Count > 0 ? Hairs[0] : "长散发";

    public static AppearanceConfig CreateDefault()
    {
        var config = new AppearanceConfig();
        config.Genders.Add("男");
        config.Genders.Add("女");
        config.Hairs.Add("长散发");
        config.Hairs.Add("长扎发");
        config.Hairs.Add("道士发");
        config.Hairs.Add("短散发");
        config.Hairs.Add("寸头");
        config.Hairs.Add("光头");
        return config;
    }
}

/// <summary>玩家当前外观选择，随存档保存。</summary>
public sealed class AppearanceState
{
    public string Gender = "男";
    public string Hair = "长散发";

    public AppearanceState Clone() => new()
    {
        Gender = Gender,
        Hair = Hair,
    };
}
