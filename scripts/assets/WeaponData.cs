using Godot;

namespace InkArcher;

/// <summary>
/// 一把兵器资产，按类别分目录存放于 res://assets/weapons/&lt;类别&gt;/。
/// 同类别按等级（Tier）逐级增强，形态由 AttackStyle 决定。
/// </summary>
[GlobalClass]
public partial class WeaponData : Resource
{
    [Export] public string Id { get; set; } = "weapon";
    [Export] public string Name { get; set; } = "无名兵器";
    [Export] public string Description { get; set; } = "";
    /// <summary>类别：sword / dao / hammer / staff / bow。</summary>
    [Export] public string Category { get; set; } = "sword";
    [Export] public int Tier { get; set; } = 1;
    [Export] public string Realm { get; set; } = "练气";
    [Export] public string RealmId { get; set; } = "qi";

    [Export] public float BaseDamage { get; set; } = 50f;
    [Export] public float ProjectileSpeed { get; set; } = 900f;
    [Export] public float Range { get; set; } = 760f;
    [Export] public float ProjectileScale { get; set; } = 1f;
    [Export] public float SpiritCost { get; set; } = 6f;
    [Export] public float SpiritCostPct { get; set; } = 0.03f;
    /// <summary>qi：飞行虚影；thrust：原地伸长戳击。</summary>
    [Export] public string AttackStyle { get; set; } = "qi";
    [Export] public string TintHex { get; set; } = "#4E7F6A";

    [Export] public string Effect { get; set; } = "";
    [Export] public int PierceCount { get; set; }
    [Export] public float PierceFalloff { get; set; } = 0.8f;
    [Export] public float WoundBonus { get; set; } = 0.25f;
    [Export] public float WoundDuration { get; set; } = 4f;
    [Export] public float StunDuration { get; set; } = 0.8f;
    [Export] public float Knockback { get; set; }
    [Export] public float DotDamage { get; set; } = 6f;
    [Export] public float DotDuration { get; set; } = 3f;
    [Export] public float DotInterval { get; set; } = 0.5f;
}
