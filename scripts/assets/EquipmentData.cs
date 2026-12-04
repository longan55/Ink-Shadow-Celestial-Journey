using Godot;

namespace InkArcher;

/// <summary>
/// 一件装备资产（护甲 / 护腿 / 靴子 / 手套 / 储物袋）。
/// 以 .tres 资源形式存放在 res://assets/equipment/&lt;类别&gt;/ 下，可在编辑器中直接查看与调整。
/// </summary>
[GlobalClass]
public partial class EquipmentData : Resource
{
    [Export] public string Id { get; set; } = "equipment";
    [Export] public string Name { get; set; } = "无名装备";
    /// <summary>槽位：armor / legs / boots / gloves / pouch。</summary>
    [Export] public string SlotId { get; set; } = "armor";
    [Export] public int Tier { get; set; } = 1;
    [Export] public string Realm { get; set; } = "练气";
    [Export] public string RealmId { get; set; } = "qi";
    /// <summary>绘制用外形：robe / tight / scholar / martial / cloud。</summary>
    [Export] public string Shape { get; set; } = "robe";
    [Export] public string ColorHex { get; set; } = "#8A7A63";
    [Export] public string EffectName { get; set; } = "";

    [Export] public float MovePct { get; set; }
    [Export] public float SpiritPct { get; set; }
    [Export] public float RegenPct { get; set; }
    [Export] public float HpPct { get; set; }
    [Export] public float DamagePct { get; set; }
    [Export] public float Dr { get; set; }
    [Export] public float Crit { get; set; }
    /// <summary>储物袋专用：额外携带格数。</summary>
    [Export] public int Capacity { get; set; }
}
