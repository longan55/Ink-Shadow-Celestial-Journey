using System.Collections.Generic;
using Godot;

namespace InkArcher;

/// <summary>服装槽位；武器仍由 WeaponConfig 单独管理。</summary>
public enum EquipmentSlot
{
    Top = 0,
    Bottom = 1,
    Head = 2,
    Cloak = 3,
    Shoes = 4,
}

/// <summary>服装品质：普通 / 优良 / 极品。品质只缩放该件装备的百分比效果。</summary>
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
        EquipmentSlot.Top => "上衣",
        EquipmentSlot.Bottom => "下衣",
        EquipmentSlot.Head => "头饰",
        EquipmentSlot.Cloak => "外套",
        EquipmentSlot.Shoes => "鞋子",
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
        "top" => EquipmentSlot.Top,
        "bottom" => EquipmentSlot.Bottom,
        "head" => EquipmentSlot.Head,
        "cloak" => EquipmentSlot.Cloak,
        "shoes" => EquipmentSlot.Shoes,
        _ => EquipmentSlot.Top,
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

/// <summary>一件服装模板，全部数值来自 config/weapons.json 的 equipment。</summary>
public sealed class EquipmentConfig
{
    public string Id = "equipment";
    public string Name = "无名衣物";
    public string SlotId = "top";
    public EquipmentSlot Slot = EquipmentSlot.Top;
    public string Realm = "练气";
    public string RealmId = "qi";
    public int RealmOrder = 1;
    public Color Color = new("#DCD3BE");
    public string ColorHex = "#DCD3BE";
    public string Style = "robe";
    public string Effect = "";

    // 百分比效果；实际生效值再乘品质倍率。
    public float MovePct;
    public float SpiritPct;
    public float RegenPct;
    public float HpPct;
    public float DamagePct;
    public float Dr;
    public float Crit;
}

/// <summary>已穿在身上的装备：模板 + 掉落时确定的品质倍率。</summary>
public sealed class EquippedItem
{
    public EquipmentConfig Config = null!;
    public EquipmentQuality Quality = EquipmentQuality.Fine;
    public float Multiplier = 1f;

    /// <summary>自动比较用的粗略评分：境界优先，其次品质倍率。</summary>
    public float Score => Config.RealmOrder * 1000f + Multiplier;

    public Color QualityColor => EquipmentText.QualityColor(Quality);
    public string QualityName => EquipmentText.QualityName(Quality);
}

/// <summary>五件服装槽位的穿戴结果，并汇总所有加成。</summary>
public sealed class EquipmentLoadout
{
    private readonly EquippedItem?[] _items = new EquippedItem?[5];

    public EquippedItem? Get(EquipmentSlot slot) => _items[(int)slot];

    public void Set(EquippedItem item) => _items[(int)item.Config.Slot] = item;

    public float MovePct => Sum(item => item.Config.MovePct);
    public float SpiritPct => Sum(item => item.Config.SpiritPct);
    public float RegenPct => Sum(item => item.Config.RegenPct);
    public float HpPct => Sum(item => item.Config.HpPct);
    public float DamagePct => Sum(item => item.Config.DamagePct);
    public float Dr => Sum(item => item.Config.Dr);
    public float Crit => Sum(item => item.Config.Crit);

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

public sealed class AppearanceColorConfig
{
    public string Id = "ink";
    public string Name = "玄墨";
    public Color Color = Palette.Ink;
}

public sealed class AppearanceStyleConfig
{
    public string Id = "robe";
    public string Name = "宽松长袍";
    public float MovePct;
    public float SpiritPct;
    public float RegenPct;
}

/// <summary>人物外观选项；全部来自 config/weapons.json 的 appearance。</summary>
public sealed class AppearanceConfig
{
    public readonly List<string> Genders = new();
    public readonly List<string> Hairs = new();
    public readonly List<AppearanceColorConfig> Colors = new();
    public readonly List<AppearanceStyleConfig> Styles = new();

    public AppearanceColorConfig? ColorById(string id)
    {
        foreach (AppearanceColorConfig color in Colors)
        {
            if (color.Id == id) return color;
        }
        return null;
    }

    public AppearanceStyleConfig? StyleById(string id)
    {
        foreach (AppearanceStyleConfig style in Styles)
        {
            if (style.Id == id) return style;
        }
        return null;
    }

    public string DefaultColorId => Colors.Count > 0 ? Colors[0].Id : "ink";
    public string DefaultStyleId => Styles.Count > 0 ? Styles[0].Id : "robe";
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

        void AddColor(string id, string name, string hex)
            => config.Colors.Add(new AppearanceColorConfig
            {
                Id = id, Name = name, Color = Color.FromHtml(hex),
            });

        AddColor("ink", "玄墨", "#2A2C28");
        AddColor("jade", "青碧", "#4E7F6A");
        AddColor("cinnabar", "朱砂", "#B23A2E");
        AddColor("frost", "霜青", "#7C9A9A");
        AddColor("earth", "土黄", "#8A6B45");

        void AddStyle(string id, string name, float move, float spirit, float regen)
            => config.Styles.Add(new AppearanceStyleConfig
            {
                Id = id, Name = name, MovePct = move, SpiritPct = spirit, RegenPct = regen,
            });

        AddStyle("robe", "宽松长袍", -0.06f, 0.10f, 0.08f);
        AddStyle("tight", "紧身劲装", 0.08f, -0.04f, -0.02f);
        AddStyle("scholar", "书生长衫", -0.02f, 0.05f, 0.05f);
        AddStyle("martial", "短打武服", 0.04f, 0f, 0f);
        AddStyle("cloud", "云纹道衣", 0f, 0.04f, 0.04f);
        return config;
    }
}

/// <summary>玩家当前外观选择，随存档保存。</summary>
public sealed class AppearanceState
{
    public string Gender = "男";
    public string Hair = "长散发";
    public string ColorId = "ink";
    public string StyleId = "robe";

    public AppearanceState Clone() => new()
    {
        Gender = Gender,
        Hair = Hair,
        ColorId = ColorId,
        StyleId = StyleId,
    };
}
