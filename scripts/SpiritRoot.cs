using Godot;

namespace InkArcher;

/// <summary>灵根配置：加成数值全部来自 config/weapons.json 的 spirit_roots。</summary>
public sealed class SpiritRootConfig
{
    public string Id = "metal";
    public string Name = "金灵根";
    public string Element = "金";
    public string Summary = "";
    public string Description = "";
    public Color Color = Palette.Ink;

    /// <summary>是否已觉醒、可在开始界面选择。</summary>
    public bool Implemented = true;

    // 灵根加成（与基础值相加或相乘，集中在此，便于后续调整）。
    public float MoveSpeedAdd;
    public float MaxHealthAdd;
    public float MaxSpiritAdd;
    public float AttackSpeedAdd;
    public float CritRateAdd;
    public float CritDamageAdd;
    public float DamageBonusAdd;
    public float DamageReductionAdd;
    public float SpiritRegenAdd;

    // 异灵根专属机制参数，全部来自 weapons.json 的 exotic 节点。

    // 雷：每次命中累积麻痹，达到阈值触发眩晕。
    public float ParalysisPerHit;
    public float ParalysisThreshold = 100f;
    public float ParalysisDecay = 15f;
    public float ThunderStunDuration = 1.2f;

    // 风：所有攻击的击退倍率。
    public float KnockbackMultiplier = 1f;

    // 暗：伤害转化的气血 / 灵力，以及击杀叠加的噬魂。
    public float DrainHealthPercent;
    public float DrainSpiritPercent;
    public float SoulStackDamageBonus;
    public float SoulStackMoveBonus;
    public int SoulMaxStacks;
    public float SoulDuration = 8f;
}

/// <summary>玩家最终属性 = 基础值 + 已选灵根加成。</summary>
public sealed class PlayerStats
{
    public float MoveSpeedPoints;
    public float MoveSpeedPixels;
    public int MaxHealth;
    public float MaxSpirit;
    public float AttackSpeed;
    public float CritRate;
    public float CritEffect;
    public float DamageMultiplier;
    public float DamageReduction;
    public float SpiritRegen;
    public float MaxStamina;
    public float StaminaRegen;
    public float MovementStaminaCost;
    public float ChargeStaminaCost;
    public float ExhaustedMoveMultiplier;
    public float NoSpiritDamageMultiplier;

    public static PlayerStats Build(GameConfig config, SpiritRootConfig? root)
    {
        float movePoints = config.MovementSpeed + (root?.MoveSpeedAdd ?? 0f);
        return new PlayerStats
        {
            MoveSpeedPoints = movePoints,
            MoveSpeedPixels = movePoints * config.MovementPixelsPerPoint,
            MaxHealth = Mathf.Max(1, Mathf.RoundToInt(config.MaxHealth + (root?.MaxHealthAdd ?? 0f))),
            MaxSpirit = Mathf.Max(0f, config.MaxSpirit + (root?.MaxSpiritAdd ?? 0f)),
            AttackSpeed = Mathf.Max(0.2f, config.AttackSpeed * (1f + (root?.AttackSpeedAdd ?? 0f))),
            CritRate = Mathf.Clamp(config.CritRate + (root?.CritRateAdd ?? 0f), 0f, 1f),
            CritEffect = Mathf.Max(0f, config.CritEffect + (root?.CritDamageAdd ?? 0f)),
            DamageMultiplier = 1f + (root?.DamageBonusAdd ?? 0f),
            DamageReduction = Mathf.Clamp(root?.DamageReductionAdd ?? 0f, 0f, 0.8f),
            SpiritRegen = Mathf.Max(0f, config.SpiritRegen + (root?.SpiritRegenAdd ?? 0f)),
            MaxStamina = Mathf.Max(1f, config.MaxStamina),
            StaminaRegen = Mathf.Max(0f, config.StaminaRegen),
            MovementStaminaCost = Mathf.Max(0f, config.MovementStaminaCost),
            ChargeStaminaCost = Mathf.Max(0f, config.ChargeStaminaCost),
            ExhaustedMoveMultiplier = Mathf.Clamp(config.ExhaustedMoveMultiplier, 0.1f, 1f),
            NoSpiritDamageMultiplier = Mathf.Clamp(config.NoSpiritDamageMultiplier, 0.1f, 1f),
        };
    }
}

/// <summary>跨越开始界面与战斗场景的开局选择。</summary>
public static class RunState
{
    public static string SelectedSpiritRootId = "metal";
}
