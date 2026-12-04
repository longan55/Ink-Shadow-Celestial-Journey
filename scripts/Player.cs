using System.Collections.Generic;
using Godot;

namespace InkArcher;

/// <summary>玩家：右键移动，左键攻击，长按左键蓄力；灵力用于修炼与附灵攻击。</summary>
public partial class Player : CharacterBody2D
{
    public GameConfig Config = null!;
    public Main Game = null!;
    public PlayerStats Stats = null!;
    public CultivationState Progress = null!;
    public SpiritRootConfig? Root;
    public int MaxHealth = 100;
    public int Health = 100;
    public float Spirit = 100f;
    public float MaxStamina = 100f;
    public float Stamina = 100f;
    public WeaponConfig? Weapon { get; private set; }
    public Vector2 AimDirection = Vector2.Right;

    /// <summary>练气期灵根封印，筑基起才觉醒。</summary>
    public bool RootAwakened => Root != null && Progress != null && !Progress.IsQiRefining(Config);

    public Color ElementTint => RootAwakened ? Root!.Color : Palette.Ink;

    private bool _moving;
    private Vector2 _moveTarget;
    private float _cooldown;
    private bool _charging;
    private float _chargeTime;
    private bool _movedWhileCharging;
    private float _invulnerable;
    private float _noSpiritNotice;
    private Vector2 _knockback;
    private float _shotKick;
    private float _sway;
    private float _saveTimer;

    // 暗灵根：击杀叠加的噬魂层数与剩余时间。
    private int _soulStacks;
    private float _soulTimer;

    public bool Alive => Health > 0;
    public bool IsCharging => _charging;
    public bool ChargeStationary => !_movedWhileCharging;
    public WeaponConfig? CurrentWeapon => Weapon;

    /// <summary>筑基及以上当前兵器的单次耗灵；练气期与空手为 0。</summary>
    public float AttackSpiritCost
    {
        get
        {
            WeaponConfig? weapon = Weapon;
            if (weapon == null || Progress == null || Progress.IsQiRefining(Config)) return 0f;
            return Stats.MaxSpirit * weapon.SpiritCostPct;
        }
    }

    // 暗灵根状态，供 HUD 与伤害结算读取。
    public int SoulStacks => _soulStacks;
    public float SoulTimeLeft => _soulTimer;
    public float SoulDamageBonus => _soulStacks * (Root?.SoulStackDamageBonus ?? 0f);
    public float SoulMoveBonus => _soulStacks * (Root?.SoulStackMoveBonus ?? 0f);

    /// <summary>实际伤害倍率 = 境界/天赋/装备/灵根增伤 × 噬魂层数加成。</summary>
    public float DamageMultiplier => Stats.DamageMultiplier * (1f + SoulDamageBonus);

    /// <summary>实际移速（像素/秒）= 境界/装备/灵根移速 × 噬魂层数加成。</summary>
    public float MoveSpeedPixels => Stats.MoveSpeedPixels * (1f + SoulMoveBonus);

    public float ChargeRatio => Config == null
        ? 0f
        : Mathf.Clamp(_chargeTime / Mathf.Max(0.01f, Config.ChargeMaxTime), 0f, 1f);

    public float MaxChargeMultiplier => _movedWhileCharging
        ? Config.ChargeMovingMultiplier
        : Config.ChargeStationaryMultiplier;

    public float CurrentMultiplier => 1f + (MaxChargeMultiplier - 1f) * ChargeRatio;
    public Color ChargeColor => _movedWhileCharging ? Palette.MovingCharge : Palette.Cinnabar;

    public override void _Ready()
    {
        Progress ??= new CultivationState
        {
            Talent = 1f,
            SpiritRootId = Root?.Id ?? "metal",
            Appearance = new AppearanceState(),
        };
        Stats ??= PlayerStats.Build(Config, Root, Progress);
        MaxHealth = Stats.MaxHealth;
        Health = MaxHealth;
        Spirit = Stats.MaxSpirit;
        MaxStamina = Stats.MaxStamina;
        Stamina = MaxStamina;
        _moveTarget = GlobalPosition;

        CollisionLayer = 1u << 0;
        CollisionMask = 0u;
        AddChild(new CollisionShape2D
        {
            Shape = new CircleShape2D { Radius = 13f },
        });

        ZIndex = 10;
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _cooldown = Mathf.Max(0f, _cooldown - dt);
        _invulnerable = Mathf.Max(0f, _invulnerable - dt);
        _noSpiritNotice = Mathf.Max(0f, _noSpiritNotice - dt);
        _shotKick = Mathf.Max(0f, _shotKick - dt * 7f);
        _knockback *= Mathf.Exp(-7f * dt);

        // 噬魂随时间消散：层数到时清零，避免暗灵根无限滚雪球。
        if (_soulStacks > 0)
        {
            _soulTimer = Mathf.Max(0f, _soulTimer - dt);
            if (_soulTimer <= 0f) _soulStacks = 0;
        }

        Vector2 mouse = GetGlobalMousePosition();
        Vector2 toMouse = mouse - GlobalPosition;
        if (toMouse.LengthSquared() > 1f) AimDirection = toMouse.Normalized();

        if (_moving && Alive) _moveTarget = mouse;

        Vector2 moveDirection = Vector2.Zero;
        if (Alive)
        {
            Vector2 toTarget = _moveTarget - GlobalPosition;
            if (toTarget.Length() > 6f)
            {
                moveDirection = toTarget.Normalized() * Mathf.Clamp(toTarget.Length() / 24f, 0f, 1f);
            }
        }

        bool wantsMove = moveDirection.LengthSquared() > 0.0001f;
        // 体力耗尽时仍可缓慢挪动，但速度显著下降。
        float speedScale = Stamina > 0f ? 1f : Stats.ExhaustedMoveMultiplier;
        Velocity = moveDirection * MoveSpeedPixels * speedScale + _knockback;
        MoveAndSlide();

        // 移动消耗体力。
        if (Alive && wantsMove && Stamina > 0f)
        {
            Stamina = Mathf.Max(0f, Stamina - Stats.MovementStaminaCost * dt);
        }

        // 灵力持续回复；满后溢出部分转为修为。
        if (Alive && Stats.SpiritRegen > 0f)
        {
            Spirit += Stats.SpiritRegen * dt;
            if (Spirit > Stats.MaxSpirit)
            {
                float overflow = Spirit - Stats.MaxSpirit;
                Spirit = Stats.MaxSpirit;
                GainExp(overflow * Config.Cultivation.SpiritToExpRate);
            }
        }

        // 蓄力持续消耗体力，体力耗尽会打断蓄力。
        if (_charging)
        {
            if (Velocity.Length() > 12f) _movedWhileCharging = true;
            _chargeTime = Mathf.Min(_chargeTime + dt, Config.ChargeMaxTime);
            Stamina = Mathf.Max(0f, Stamina - Stats.ChargeStaminaCost * dt);
            if (Stamina <= 0f)
            {
                CancelCharge();
                FloatingText.Spawn(Game.FxLayer, GlobalPosition + new Vector2(0f, -52f),
                    "力竭", Palette.MovingCharge, 15);
            }
        }

        // 静止时缓慢恢复体力；蓄力与移动都不算静止。
        bool stationary = Velocity.Length() < 12f && !_charging;
        if (Alive && stationary)
        {
            Stamina = Mathf.Min(MaxStamina, Stamina + Stats.StaminaRegen * dt);
        }

        _sway += dt * (Velocity.Length() > 12f ? 2.2f : 0.9f);

        if (Alive)
        {
            _saveTimer += dt;
            if (_saveTimer >= 5f)
            {
                _saveTimer = 0f;
                SaveProgress();
            }
        }

        Modulate = _invulnerable > 0f && Mathf.Sin(_invulnerable * 60f) > 0f
            ? new Color(1f, 1f, 1f, 0.45f)
            : Colors.White;

        QueueRedraw();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton mouseButton)
        {
            if (mouseButton.ButtonIndex == MouseButton.Right)
            {
                _moving = mouseButton.Pressed;
                if (mouseButton.Pressed) _moveTarget = GetGlobalMousePosition();
            }
            else if (mouseButton.ButtonIndex == MouseButton.Left)
            {
                if (mouseButton.Pressed) BeginCharge();
                else ReleaseCharge();
            }
        }
        else if (@event is InputEventKey key && key.Pressed && !key.Echo)
        {
            if (key.PhysicalKeycode == Key.E) Game.TryPickupWeapon();
        }
    }

    private void BeginCharge()
    {
        if (!Alive || _cooldown > 0f) return;
        if (Stamina <= 1f)
        {
            FloatingText.Spawn(Game.FxLayer, GlobalPosition + new Vector2(0f, -52f),
                "力竭", Palette.MovingCharge, 15);
            return;
        }
        _charging = true;
        _chargeTime = 0f;
        _movedWhileCharging = Velocity.Length() > 12f;
    }

    private void ReleaseCharge()
    {
        if (!_charging) return;
        _charging = false;
        if (!Alive || _cooldown > 0f) return;

        float ratio = ChargeRatio;
        float multiplier = 1f + (MaxChargeMultiplier - 1f) * ratio;
        float baseDamage = Weapon == null
            ? Config.UnarmedDamage * multiplier
            : Weapon.BaseDamage * multiplier;

        // 最终伤害 = 基础伤害 × 蓄力 × 境界/天赋/装备/灵根增伤；暴击再乘 (1 + 暴击效果)。
        float damage = baseDamage * DamageMultiplier;
        bool crit = GD.Randf() < Stats.CritRate;
        if (crit) damage *= 1f + Stats.CritEffect;

        // 附灵攻击消耗灵力（按上限百分比）；灵力不足时攻击失去灵力效果。
        Color tint = ElementTint;
        bool spiritCharged = true;
        float cost = AttackSpiritCost;
        if (cost > 0f)
        {
            if (Spirit + 0.0001f >= cost)
            {
                Spirit -= cost;
            }
            else
            {
                // 灵力耗尽：攻击失去灵力效果，伤害降低。
                spiritCharged = false;
                damage *= Config.Cultivation.NoSpiritDamageMultiplier;
                tint = new Color(Palette.Ink, 0.95f);
                if (_noSpiritNotice <= 0f)
                {
                    _noSpiritNotice = 0.7f;
                    FloatingText.Spawn(Game.FxLayer, GlobalPosition + new Vector2(0f, -58f),
                        "灵力不足", new Color(Palette.InkSoft, 0.8f), 14);
                }
            }
        }

        if (Weapon == null) FireUnarmed(damage, ratio, crit, tint);
        else Fire(Weapon, damage, ratio, crit, tint, spiritCharged);

        _chargeTime = 0f;
        _movedWhileCharging = false;
    }

    private void FireUnarmed(float damage, float ratio, bool crit, Color tint)
    {
        var wave = new Shockwave { Name = "Shockwave" };
        wave.Setup(damage, AimDirection, Config.UnarmedSpeed, Config.UnarmedRange, ratio, tint, crit);
        wave.GlobalPosition = GlobalPosition + AimDirection * 18f;
        Game.ProjectileLayer.AddChild(wave);

        _cooldown = Config.UnarmedInterval / Stats.AttackSpeed;
        _shotKick = 1f;

        Game.Shake(1f + ratio * 2.8f);
        InkBurst.Spawn(Game.FxLayer, GlobalPosition + AimDirection * 22f, tint,
            5 + (int)(ratio * 6f), 0.55f + ratio * 0.5f);
    }

    private void Fire(WeaponConfig weapon, float damage, float ratio, bool crit, Color tint, bool spiritCharged)
    {
        if (weapon.AttackStyle == "thrust")
        {
            // 棍：不飞行，原地向前伸长戳击。
            var thrust = new StaffThrust { Name = "StaffThrust" };
            thrust.Setup(weapon, AimDirection, damage, ratio, tint, crit, spiritCharged, DamageMultiplier);
            thrust.Position = GlobalPosition + AimDirection * 16f;
            Game.ProjectileLayer.AddChild(thrust);
        }
        else
        {
            var projectile = new Projectile { Name = "Projectile" };
            projectile.Setup(weapon, AimDirection, damage, ratio, tint, crit, DamageMultiplier, spiritCharged);
            projectile.Position = GlobalPosition + AimDirection * 18f;
            Game.ProjectileLayer.AddChild(projectile);
        }

        _cooldown = Config.AttackInterval / Stats.AttackSpeed;
        _shotKick = 1f;

        float shake = 1.2f + ratio * 3.2f;
        if (weapon.Effect == "stun") shake += 1.4f;
        else if (weapon.Effect == "knockback") shake += 0.7f;
        Game.Shake(shake);
        InkBurst.Spawn(Game.FxLayer, GlobalPosition + AimDirection * 20f,
            weapon.Tint.Lerp(tint, 0.55f),
            4 + (int)(ratio * 7f), 0.55f + ratio * 0.7f);
    }

    /// <summary>拾取后直接装备，并替换当前兵器。</summary>
    public void EquipWeapon(WeaponConfig weapon)
    {
        Weapon = weapon;
        Progress.WeaponId = weapon.Id;
        CancelCharge();
        QueueRedraw();
    }

    private void CancelCharge()
    {
        _charging = false;
        _chargeTime = 0f;
        _movedWhileCharging = false;
    }

    /// <summary>增加灵力；超过上限的部分按 1:1 转为修为。</summary>
    public void GainSpirit(float amount, bool showText = true)
    {
        if (!Alive || amount <= 0f) return;

        Spirit += amount;
        float overflow = 0f;
        if (Spirit > Stats.MaxSpirit)
        {
            overflow = Spirit - Stats.MaxSpirit;
            Spirit = Stats.MaxSpirit;
        }

        if (showText && amount >= 0.5f)
        {
            FloatingText.Spawn(Game.FxLayer, GlobalPosition + new Vector2(0f, -54f),
                $"+{Mathf.RoundToInt(amount)} 灵", new Color(Palette.Jade, 0.95f), 15);
        }
        if (overflow > 0f) GainExp(overflow * Config.Cultivation.SpiritToExpRate);
    }

    /// <summary>增加修为，达到当前境界 exp_next 时自动突破并保留溢出修为。</summary>
    public void GainExp(float amount)
    {
        if (!Alive || amount <= 0f) return;
        Progress.Exp += amount;

        int guard = 0;
        while (guard++ < 64 && Progress.StageIndex < Config.Cultivation.Stages.Count - 1)
        {
            StageConfig stage = Progress.Stage(Config);
            if (stage.ExpNext <= 0f || Progress.Exp < stage.ExpNext) break;

            Progress.Exp -= stage.ExpNext;
            Progress.StageIndex++;
            RebuildStats(true);
            SaveProgress();

            StageConfig next = Progress.Stage(Config);
            FloatingText.Spawn(Game.FxLayer, GlobalPosition + new Vector2(0f, -74f),
                $"突破 · {next.DisplayName}", new Color(Palette.Cinnabar, 0.95f), 24);
            InkBurst.Spawn(Game.FxLayer, GlobalPosition, Root?.Color ?? Palette.Jade, 18, 1.6f);
            Game.Shake(4f);
        }

        // 已达满级：不再累积修为。
        if (Progress.StageIndex >= Config.Cultivation.Stages.Count - 1) Progress.Exp = 0f;
    }

    private void RebuildStats(bool healToFull)
    {
        int oldMax = MaxHealth;
        Stats = PlayerStats.Build(Config, Root, Progress);
        MaxHealth = Stats.MaxHealth;
        Health = healToFull
            ? MaxHealth
            : Mathf.Clamp(Health + (MaxHealth - oldMax), 1, MaxHealth);
        Spirit = Mathf.Clamp(Spirit, 0f, Stats.MaxSpirit);
    }

    /// <summary>死亡：修为清零、回到练气一层；天赋、外观与装备保留。</summary>
    public void ApplyDeathReset()
    {
        Progress.StageIndex = 0;
        Progress.Exp = 0f;
        Spirit = 0f;
        _soulStacks = 0;
        _soulTimer = 0f;
        RebuildStats(true);
        SaveProgress();

        FloatingText.Spawn(Game.FxLayer, GlobalPosition + new Vector2(0f, -72f),
            "修为散尽 · 重回练气一层", new Color(Palette.Cinnabar, 0.95f), 20);
    }

    public void SaveProgress()
    {
        if (Progress == null) return;
        SaveService.Save(Config, Progress, Spirit);
    }

    public void TakeDamage(float damage, Vector2 fromDirection)
    {
        if (!Alive || _invulnerable > 0f) return;

        // 灵力不再护体：只按减伤结算气血。
        float remaining = damage * (1f - Stats.DamageReduction);
        int hpLoss = Mathf.RoundToInt(remaining);
        Health = Mathf.Max(0, Health - hpLoss);
        _invulnerable = 0.8f;
        _knockback = fromDirection.Normalized() * 260f;
        CancelCharge();

        Vector2 textPosition = GlobalPosition + new Vector2(0f, -48f);
        if (hpLoss > 0)
        {
            FloatingText.Spawn(Game.FxLayer, textPosition, hpLoss.ToString(), Palette.Cinnabar, 20);
        }

        InkBurst.Spawn(Game.FxLayer, GlobalPosition, new Color("#8C2F2A"), 9, 1f);
        Game.Shake(hpLoss > 0 ? 3.5f : 1.8f);

        if (Health <= 0) Game.OnPlayerDied();
    }

    /// <summary>暗灵根·噬灵：把造成的伤害按比例转化为气血与灵力（练气期封印）。</summary>
    public void OnDamageDealt(float damage)
    {
        SpiritRootConfig? root = RootAwakened ? Root : null;
        if (root == null || (root.DrainHealthPercent <= 0f && root.DrainSpiritPercent <= 0f)) return;

        int healed = Mathf.RoundToInt(damage * root.DrainHealthPercent);
        int spiritGain = Mathf.RoundToInt(damage * root.DrainSpiritPercent);

        if (healed > 0 && Health < MaxHealth) healed = Mathf.Min(healed, MaxHealth - Health);
        else healed = 0;

        if (spiritGain > 0 && Spirit < Stats.MaxSpirit)
        {
            float before = Spirit;
            Spirit = Mathf.Min(Stats.MaxSpirit, Spirit + spiritGain);
            spiritGain = Mathf.RoundToInt(Spirit - before);
        }
        else spiritGain = 0;

        if (healed <= 0 && spiritGain <= 0) return;

        string text = healed > 0 && spiritGain > 0
            ? $"+{healed} 气血 · +{spiritGain} 灵"
            : healed > 0 ? $"+{healed} 气血" : $"+{spiritGain} 灵";
        FloatingText.Spawn(Game.FxLayer, GlobalPosition + new Vector2(0f, -56f), text,
            new Color(root.Color, 0.95f), 13);
        InkBurst.Spawn(Game.FxLayer, GlobalPosition, root.Color, 3, 0.4f);
    }

    /// <summary>暗灵根·夺魄：击杀后吸取精魄，叠加噬魂（练气期封印）。</summary>
    public void OnEnemyKilled()
    {
        SpiritRootConfig? root = RootAwakened ? Root : null;
        if (root == null || root.SoulMaxStacks <= 0 || root.SoulDuration <= 0f) return;

        _soulStacks = Mathf.Min(root.SoulMaxStacks, _soulStacks + 1);
        _soulTimer = root.SoulDuration;
        FloatingText.Spawn(Game.FxLayer, GlobalPosition + new Vector2(0f, -62f),
            $"噬魂 x{_soulStacks}", new Color(root.Color, 0.95f), 16);
        InkBurst.Spawn(Game.FxLayer, GlobalPosition, root.Color, 5, 0.6f);
    }

    /// <summary>击杀掉落：当前大境界的服装，按品质权重生成；更优则自动换装。</summary>
    public void TryDropEquipment()
    {
        CultivationConfig rules = Config.Cultivation;
        if (rules.EquipmentDropChance <= 0f || GD.Randf() > rules.EquipmentDropChance) return;

        StageConfig stage = Progress.Stage(Config);
        var pool = new List<EquipmentConfig>();
        foreach (EquipmentConfig item in Config.Equipment)
        {
            if (item.RealmId == stage.RealmId) pool.Add(item);
        }
        if (pool.Count == 0) return;

        EquipmentConfig template = pool[GD.RandRange(0, pool.Count - 1)];
        EquipmentQuality quality = RollQuality(rules);
        float multiplier = quality switch
        {
            EquipmentQuality.Normal => (float)GD.RandRange(0.90, 0.99),
            EquipmentQuality.Excellent => (float)GD.RandRange(1.01, 1.10),
            _ => 1f,
        };

        var itemDrop = new EquippedItem
        {
            Config = template,
            Quality = quality,
            Multiplier = multiplier,
        };

        EquippedItem? current = Progress.Loadout.Get(template.Slot);
        bool upgrade = current == null || itemDrop.Score > current.Score;
        Color color = EquipmentText.QualityColor(quality);

        if (upgrade)
        {
            Progress.Loadout.Set(itemDrop);
            RebuildStats(false);
            SaveProgress();
        }

        FloatingText.Spawn(Game.FxLayer, GlobalPosition + new Vector2(0f, -70f),
            upgrade
                ? $"换装 · {template.Name} · {EquipmentText.QualityName(quality)}"
                : $"拾得 · {template.Name} · {EquipmentText.QualityName(quality)}",
            color, 16);
        InkBurst.Spawn(Game.FxLayer, GlobalPosition, color, upgrade ? 8 : 4, 0.7f);
    }

    private static EquipmentQuality RollQuality(CultivationConfig rules)
    {
        float total = rules.QualityNormal + rules.QualityFine + rules.QualityExcellent;
        if (total <= 0f) return EquipmentQuality.Fine;

        float roll = GD.Randf() * total;
        if (roll < rules.QualityNormal) return EquipmentQuality.Normal;
        if (roll < rules.QualityNormal + rules.QualityFine) return EquipmentQuality.Fine;
        return EquipmentQuality.Excellent;
    }

    public void ResetForRespawn(Vector2 position)
    {
        Health = MaxHealth;
        Spirit = Stats.MaxSpirit;
        Stamina = MaxStamina;
        GlobalPosition = position;
        Velocity = Vector2.Zero;
        _knockback = Vector2.Zero;
        _moveTarget = position;
        _moving = false;
        _invulnerable = 2.5f;
        _soulStacks = 0;
        _soulTimer = 0f;
        CancelCharge();
        Modulate = Colors.White;
    }

    public override void _Draw()
    {
        float speed = Velocity.Length();
        float bob = Mathf.Sin(_sway * 2f) * (speed > 12f ? 1.3f : 0.5f);

        // 投影
        DrawEllipse(new Vector2(0f, 16f), 15f, 6f, new Color(0.14f, 0.15f, 0.14f, 0.14f), true, -1f, true);

        // 暗灵根·噬魂：环绕身侧的暗色精魄。
        if (RootAwakened && _soulStacks > 0 && Root != null)
        {
            int count = Mathf.Min(_soulStacks, 10);
            for (int i = 0; i < count; i++)
            {
                float angle = _sway * 1.9f + i * Mathf.Tau / count;
                float radius = 21f + 3f * Mathf.Sin(_sway * 3f + i * 1.3f);
                var point = new Vector2(Mathf.Cos(angle) * radius,
                    Mathf.Sin(angle) * radius * 0.6f + 4f);
                DrawCircle(point, 4.6f, new Color(Root.Color, 0.10f));
                DrawCircle(point, 2.2f, new Color(Root.Color, 0.5f));
            }
        }

        // 蓄力气息
        if (_charging)
        {
            float ratio = ChargeRatio;
            Color color = ChargeColor;
            DrawCircle(new Vector2(0f, 5f), 21f + ratio * 11f, new Color(color, 0.05f + 0.07f * ratio));
            DrawArc(new Vector2(0f, 6f), 24f, -Mathf.Pi / 2f, -Mathf.Pi / 2f + Mathf.Tau * ratio,
                44, new Color(color, 0.88f), 3f, true);
            for (int i = 0; i < 6; i++)
            {
                float angle = _sway * 2.4f + i * Mathf.Tau / 6f;
                float radius = 37f - ratio * 13f;
                DrawCircle(new Vector2(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius + 6f),
                    1.5f + ratio * 0.9f, new Color(color, 0.55f));
            }
        }

        DrawSetTransform(new Vector2(0f, bob), 0f, Vector2.One);

        AppearanceState look = Progress?.Appearance ?? new AppearanceState();
        AppearanceColorConfig? baseColor = Config.Appearance.ColorById(look.ColorId);
        EquippedItem? top = Progress?.Loadout.Get(EquipmentSlot.Top);
        EquippedItem? bottom = Progress?.Loadout.Get(EquipmentSlot.Bottom);
        EquippedItem? cloak = Progress?.Loadout.Get(EquipmentSlot.Cloak);
        EquippedItem? head = Progress?.Loadout.Get(EquipmentSlot.Head);
        EquippedItem? shoes = Progress?.Loadout.Get(EquipmentSlot.Shoes);

        Color robeColor = top?.Config.Color ?? baseColor?.Color ?? new Color("#DCD3BE");
        Color lowerColor = bottom?.Config.Color ?? robeColor.Darkened(0.10f);
        string styleId = top?.Config.Style ?? look.StyleId;
        bool female = look.Gender == "女";

        (float shoulder, float hemX, float hemY) = styleId switch
        {
            "tight" => (7.0f, 9.0f, 11f),
            "robe" => (8.6f, 12.6f, 16f),
            "scholar" => (8.2f, 11.6f, 15f),
            "martial" => (7.8f, 10.4f, 12f),
            "cloud" => (8.2f, 12.0f, 15f),
            _ => (8.0f, 11.5f, 14f),
        };
        if (female) shoulder -= 0.9f;

        float skirt = Mathf.Sin(_sway * 7f) * (speed > 12f ? 1.7f : 0f);

        // 披风画在身体之后。
        if (cloak != null)
        {
            Color cloakColor = cloak.Config.Color;
            Vector2[] cape =
            {
                new(-shoulder - 1f, -8f), new(shoulder + 1f, -8f),
                new(shoulder + 5f, hemY - 1f), new(0f, hemY + 4f),
                new(-shoulder - 5f, hemY - 1f),
            };
            DrawColoredPolygon(cape, new Color(cloakColor, 0.92f));
            DrawPolyline(new[]
            {
                cape[0], cape[1], cape[2], cape[3], cape[4], cape[0],
            }, new Color(Palette.Ink, 0.7f), 1.5f, true);
        }

        // 道袍 / 劲装轮廓
        Vector2[] robe =
        {
            new(-shoulder, -10f), new(shoulder, -10f), new(hemX + skirt, 8f),
            new(hemX - 2f, hemY), new(-hemX + 2f, hemY), new(-hemX + skirt, 8f),
        };
        DrawColoredPolygon(robe, robeColor);

        // 下衣覆盖下半身。
        if (bottom != null)
        {
            Vector2[] lower =
            {
                new(-hemX + 1.2f, 3f), new(hemX - 1.2f, 3f),
                new(hemX - 2f, hemY), new(-hemX + 2f, hemY),
            };
            DrawColoredPolygon(lower, lowerColor);
        }

        DrawPolyline(new[]
        {
            robe[0], robe[1], robe[2], robe[3], robe[4], robe[5], robe[0],
        }, Palette.Ink, 1.7f, true);

        // 腰带与衣襟
        DrawLine(new Vector2(-hemX + 1f, 2f), new Vector2(hemX - 1f, 2f),
            new Color(Palette.Cinnabar, 0.9f), 3f, true);
        DrawLine(new Vector2(-4f, -7f), new Vector2(0f, 3f), new Color(Palette.Ink, 0.75f), 1.5f, true);
        DrawLine(new Vector2(4f, -7f), new Vector2(0f, 3f), new Color(Palette.Ink, 0.75f), 1.5f, true);

        DrawHair(look.Hair, head);
        DrawHeadwear(head);

        float eyeShift = AimDirection.X >= 0f ? 1.3f : -1.3f;
        DrawCircle(new Vector2(-2f + eyeShift, -16.5f), 0.85f, Palette.Ink);
        DrawCircle(new Vector2(2f + eyeShift, -16.5f), 0.85f, Palette.Ink);

        // 鞋子
        Color footColor = shoes?.Config.Color ?? Palette.Ink;
        DrawEllipse(new Vector2(-4.5f, 15f), 4.6f, 2.4f, footColor, true, -1f, true);
        DrawEllipse(new Vector2(4.5f, 15f), 4.6f, 2.4f, footColor, true, -1f, true);

        DrawSetTransform(Vector2.Zero, 0f, Vector2.One);

        // 手持兵器 / 空手
        Vector2 hand = new Vector2(0f, bob - 2f) + AimDirection * (8f - 4f * _shotKick)
                       + new Vector2(AimDirection.X >= 0f ? 2f : -2f, 0f);

        if (Weapon != null)
        {
            WeaponVisuals.DrawWeapon(this, hand, AimDirection.Angle(), 0.58f,
                Weapon.Id, Weapon.Tint, IsCharging ? ChargeRatio : 0f);
        }
        else
        {
            // 空手时的掌影与气感
            DrawCircle(hand, 3.4f, new Color(Palette.Ink, 0.55f));
            DrawArc(hand + AimDirection * 3f, 7f + 3f * _shotKick,
                AimDirection.Angle() - 0.9f, AimDirection.Angle() + 0.9f, 14,
                new Color(Palette.Ink, 0.32f + 0.3f * _shotKick), 1.4f, true);
        }
    }

    /// <summary>六种发型：只改头部轮廓，不引入贴图。</summary>
    private void DrawHair(string hair, EquippedItem? head)
    {
        Color hairColor = new("#2A2C28");
        Color skin = new("#E8CDA8");
        var center = new Vector2(0f, -18f);

        if (hair == "光头")
        {
            DrawCircle(center, 8f, skin);
            return;
        }

        DrawCircle(center, 8.2f, hairColor);
        DrawCircle(new Vector2(0f, -16.8f), 6.1f, skin);

        switch (hair)
        {
            case "长散发":
                DrawLine(new Vector2(-6.2f, -20f), new Vector2(-7.2f, -7f), hairColor, 3.2f, true);
                DrawLine(new Vector2(6.2f, -20f), new Vector2(7.2f, -7f), hairColor, 3.2f, true);
                break;
            case "长扎发":
                DrawCircle(new Vector2(0f, -27f), 3.2f, hairColor);
                DrawLine(new Vector2(1.5f, -25f), new Vector2(7f, -6f), hairColor, 3f, true);
                break;
            case "道士发":
                DrawCircle(new Vector2(0f, -26.5f), 3.4f, hairColor);
                if (head == null)
                {
                    DrawLine(new Vector2(-3f, -25.5f), new Vector2(4f, -27.5f),
                        new Color(Palette.Cinnabar, 0.85f), 1.4f, true);
                }
                break;
            case "短散发":
                DrawLine(new Vector2(-6f, -21f), new Vector2(-7.5f, -13f), hairColor, 2.6f, true);
                DrawLine(new Vector2(6f, -21f), new Vector2(7.5f, -13f), hairColor, 2.6f, true);
                break;
            case "寸头":
                break;
        }
    }

    /// <summary>头饰：簪或冠，颜色来自装备。</summary>
    private void DrawHeadwear(EquippedItem? head)
    {
        if (head == null) return;
        Color color = head.Config.Color;
        if (head.Config.Style == "pin")
        {
            DrawLine(new Vector2(-4f, -25f), new Vector2(5f, -27f), color, 1.8f, true);
            DrawCircle(new Vector2(5f, -27f), 1.6f, color);
            return;
        }

        Vector2[] crown =
        {
            new(-5.5f, -24f), new(-3.5f, -28f), new(0f, -25f),
            new(3.5f, -28f), new(5.5f, -24f), new(0f, -23f),
        };
        DrawColoredPolygon(crown, color);
        DrawPolyline(new[]
        {
            crown[0], crown[1], crown[2], crown[3], crown[4], crown[5], crown[0],
        }, new Color(Palette.Ink, 0.65f), 1.2f, true);
    }
}
