using Godot;

namespace InkArcher;

/// <summary>玩家：右键移动，左键攻击，长按左键蓄力。</summary>
public partial class Player : CharacterBody2D
{
    public GameConfig Config = null!;
    public Main Game = null!;
    public PlayerStats Stats = null!;
    public SpiritRootConfig? Root;
    public int MaxHealth = 100;
    public int Health = 100;
    public float Spirit = 100f;
    public float MaxStamina = 100f;
    public float Stamina = 100f;
    public WeaponConfig? Weapon { get; private set; }
    public Vector2 AimDirection = Vector2.Right;

    public Color ElementTint => Root?.Color ?? Palette.Ink;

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

    // 暗灵根：击杀叠加的噬魂层数与剩余时间。
    private int _soulStacks;
    private float _soulTimer;

    public bool Alive => Health > 0;
    public bool IsCharging => _charging;
    public bool ChargeStationary => !_movedWhileCharging;
    public WeaponConfig? CurrentWeapon => Weapon;

    // 暗灵根状态，供 HUD 与伤害结算读取。
    public int SoulStacks => _soulStacks;
    public float SoulTimeLeft => _soulTimer;
    public float SoulDamageBonus => _soulStacks * (Root?.SoulStackDamageBonus ?? 0f);
    public float SoulMoveBonus => _soulStacks * (Root?.SoulStackMoveBonus ?? 0f);

    /// <summary>实际伤害倍率 = 灵根增伤 × 噬魂层数加成。</summary>
    public float DamageMultiplier => Stats.DamageMultiplier * (1f + SoulDamageBonus);

    /// <summary>实际移速（像素/秒）= 灵根基础移速 × 噬魂层数加成。</summary>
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
        Stats ??= PlayerStats.Build(Config, Root);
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

        // 静止时缓慢恢复灵力与体力；蓄力与移动都不算静止。
        bool stationary = Velocity.Length() < 12f && !_charging;
        if (Alive && stationary)
        {
            Spirit = Mathf.Min(Stats.MaxSpirit, Spirit + Stats.SpiritRegen * dt);
            Stamina = Mathf.Min(MaxStamina, Stamina + Stats.StaminaRegen * dt);
        }

        _sway += dt * (Velocity.Length() > 12f ? 2.2f : 0.9f);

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

        // 最终伤害 = 基础伤害 × 蓄力 × 灵根增伤（含噬魂）；暴击再乘 (1 + 暴击效果)。
        float damage = baseDamage * DamageMultiplier;
        bool crit = GD.Randf() < Stats.CritRate;
        if (crit) damage *= 1f + Stats.CritEffect;

        // 附灵攻击消耗灵力；灵力不足时攻击失去灵力效果。
        bool spiritCharged = true;
        if (Weapon != null && Weapon.SpiritCost > 0f)
        {
            if (Spirit >= Weapon.SpiritCost)
            {
                Spirit -= Weapon.SpiritCost;
            }
            else
            {
                spiritCharged = false;
                damage *= Stats.NoSpiritDamageMultiplier;
                if (_noSpiritNotice <= 0f)
                {
                    _noSpiritNotice = 0.7f;
                    FloatingText.Spawn(Game.FxLayer, GlobalPosition + new Vector2(0f, -58f),
                        "灵力不足", new Color(Palette.Ink, 0.72f), 14);
                }
            }
        }

        if (Weapon == null) FireUnarmed(damage, ratio, crit);
        else Fire(Weapon, damage, ratio, crit, spiritCharged);

        _chargeTime = 0f;
        _movedWhileCharging = false;
    }

    private void FireUnarmed(float damage, float ratio, bool crit)
    {
        var wave = new Shockwave { Name = "Shockwave" };
        wave.Setup(damage, AimDirection, Config.UnarmedSpeed, Config.UnarmedRange, ratio,
            ElementTint, crit);
        wave.GlobalPosition = GlobalPosition + AimDirection * 18f;
        Game.ProjectileLayer.AddChild(wave);

        _cooldown = Config.UnarmedInterval / Stats.AttackSpeed;
        _shotKick = 1f;

        Game.Shake(1f + ratio * 2.8f);
        InkBurst.Spawn(Game.FxLayer, GlobalPosition + AimDirection * 22f, ElementTint,
            5 + (int)(ratio * 6f), 0.55f + ratio * 0.5f);
    }

    private void Fire(WeaponConfig weapon, float damage, float ratio, bool crit, bool spiritCharged)
    {
        // 无灵力时虚影褪为墨色，仅保留兵器本身的物理攻击。
        Color tint = spiritCharged ? ElementTint : new Color(Palette.Ink, 0.85f);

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
        if (weapon.Effect == "hammer") shake += 1.4f;
        else if (weapon.Effect == "staff") shake += 0.7f;
        Game.Shake(shake);
        InkBurst.Spawn(Game.FxLayer, GlobalPosition + AimDirection * 20f,
            weapon.Tint.Lerp(tint, 0.55f),
            4 + (int)(ratio * 7f), 0.55f + ratio * 0.7f);
    }

    /// <summary>拾取后直接装备，并替换当前兵器。</summary>
    public void EquipWeapon(WeaponConfig weapon)
    {
        Weapon = weapon;
        CancelCharge();
        QueueRedraw();
    }

    private void CancelCharge()
    {
        _charging = false;
        _chargeTime = 0f;
        _movedWhileCharging = false;
    }

    public void TakeDamage(float damage, Vector2 fromDirection)
    {
        if (!Alive || _invulnerable > 0f) return;

        // 仅按土灵根减伤结算；灵力不再提供护体抵挡。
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

    /// <summary>采集灵力球：恢复灵力并给出反馈。</summary>
    public void AddSpirit(float amount)
    {
        float before = Spirit;
        Spirit = Mathf.Min(Stats.MaxSpirit, Spirit + amount);
        float gained = Spirit - before;
        if (gained <= 0.5f) return;

        FloatingText.Spawn(Game.FxLayer, GlobalPosition + new Vector2(0f, -56f),
            $"+{Mathf.RoundToInt(gained)} 灵", ElementTint, 16);
        InkBurst.Spawn(Game.FxLayer, GlobalPosition, ElementTint, 6, 0.6f);
    }

    /// <summary>暗灵根·噬灵：把造成的伤害按比例转化为气血与灵力。</summary>
    public void OnDamageDealt(float damage)
    {
        SpiritRootConfig? root = Root;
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

    /// <summary>暗灵根·夺魄：击杀后吸取精魄，叠加噬魂。</summary>
    public void OnEnemyKilled()
    {
        SpiritRootConfig? root = Root;
        if (root == null || root.SoulMaxStacks <= 0 || root.SoulDuration <= 0f) return;

        _soulStacks = Mathf.Min(root.SoulMaxStacks, _soulStacks + 1);
        _soulTimer = root.SoulDuration;
        FloatingText.Spawn(Game.FxLayer, GlobalPosition + new Vector2(0f, -62f),
            $"噬魂 x{_soulStacks}", new Color(root.Color, 0.95f), 16);
        InkBurst.Spawn(Game.FxLayer, GlobalPosition, root.Color, 5, 0.6f);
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
        if (_soulStacks > 0 && Root != null)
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

        // 道袍
        float skirt = Mathf.Sin(_sway * 7f) * (speed > 12f ? 1.7f : 0f);
        Vector2[] robe =
        {
            new(-8f, -10f), new(8f, -10f), new(12f + skirt, 10f),
            new(7f, 15f), new(-7f, 15f), new(-12f + skirt, 10f),
        };
        DrawColoredPolygon(robe, new Color("#DCD3BE"));
        DrawPolyline(new[]
        {
            robe[0], robe[1], robe[2], robe[3], robe[4], robe[5], robe[0],
        }, Palette.Ink, 1.7f, true);

        // 腰带与衣襟
        DrawLine(new Vector2(-11f, 2f), new Vector2(11f, 2f), new Color(Palette.Cinnabar, 0.9f), 3f, true);
        DrawLine(new Vector2(-4f, -7f), new Vector2(0f, 3f), new Color(Palette.Ink, 0.75f), 1.5f, true);
        DrawLine(new Vector2(4f, -7f), new Vector2(0f, 3f), new Color(Palette.Ink, 0.75f), 1.5f, true);

        // 头与发髻
        DrawCircle(new Vector2(0f, -18f), 8f, new Color("#2A2C28"));
        DrawCircle(new Vector2(0f, -16.5f), 6f, new Color("#E8CDA8"));
        DrawCircle(new Vector2(0f, -26f), 3.2f, new Color("#2A2C28"));
        DrawLine(new Vector2(0f, -22f), new Vector2(0f, -23.5f), Palette.Ink, 2f, true);

        float eyeShift = AimDirection.X >= 0f ? 1.3f : -1.3f;
        DrawCircle(new Vector2(-2f + eyeShift, -16.5f), 0.85f, Palette.Ink);
        DrawCircle(new Vector2(2f + eyeShift, -16.5f), 0.85f, Palette.Ink);

        // 发簪
        DrawLine(new Vector2(-3f, -25f), new Vector2(4f, -27f), new Color(Palette.Cinnabar, 0.85f), 1.4f, true);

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
}
