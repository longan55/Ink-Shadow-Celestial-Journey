using Godot;

namespace InkArcher;

/// <summary>
/// 一类妖兽资产，按境界分目录存放于 res://assets/enemies/&lt;境界&gt;/。
/// 数值为相对当前境界基准的倍率，形象参数直接决定场上与图鉴里的绘制。
/// </summary>
[GlobalClass]
public partial class EnemyData : Resource
{
    [Export] public string Id { get; set; } = "enemy";
    [Export] public string Name { get; set; } = "无名妖影";
    [Export] public string Description { get; set; } = "";
    [Export] public string RealmId { get; set; } = "qi";
    [Export] public int Tier { get; set; } = 1;

    /// <summary>形象：blob / beast / ghost / wraith。</summary>
    [Export] public string Shape { get; set; } = "blob";
    [Export] public string BodyHex { get; set; } = "#1A1C1A";
    [Export] public string AccentHex { get; set; } = "#C8402F";

    [Export] public float Scale { get; set; } = 1f;
    [Export] public float HealthMul { get; set; } = 1f;
    [Export] public float DamageMul { get; set; } = 1f;
    [Export] public float SpeedMul { get; set; } = 1f;
    /// <summary>同境界内的出现权重。</summary>
    [Export] public float Weight { get; set; } = 1f;
}
