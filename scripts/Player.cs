using Godot;

namespace InkArcher;

/// <summary>玩家：右键移动，左键攻击，长按左键蓄力。</summary>
public partial class Player : CharacterBody2D
{
    public GameConfig Config = null!;
    public Main Game = null!;
    public int MaxHealth = 100;
    public int Health = 100;
    public int WeaponIndex;
    public Vector2 AimDirection = Vector2.Right;

    private bool _moving;
    private Vector2 _moveTarget;
    private float _cooldown;
    private bool _charging;
    private float _chargeTime;
    private bool _movedWhileCharging;
    private float _invulnerable;
    private Vector2 _knockback;
    private float _shotKick;
    private float _sway;

    public bool Alive => Health > 0;
    public bool IsCharging => _charging;
    public bool ChargeStationary => !_movedWhileCharging;
    public WeaponConfig? CurrentWeapon => Config?.WeaponAt(WeaponIndex);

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
        MaxHealth = Config?.MaxHealth ?? 100;
        Health = MaxHealth;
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
        _shotKick = Mathf.Max(0f, _shotKick - dt * 7f);
        _knockback *= Mathf.Exp(-7f * dt);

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

        Velocity = moveDirection * Config.MovementSpeed + _knockback;
        MoveAndSlide();

        if (_charging)
        {
            if (Velocity.Length() > 12f) _movedWhileCharging = true;
            _chargeTime = Mathf.Min(_chargeTime + dt, Config.ChargeMaxTime);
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
            else if (mouseButton.Pressed && mouseButton.ButtonIndex == MouseButton.WheelUp)
            {
                CycleWeapon(-1);
            }
            else if (mouseButton.Pressed && mouseButton.ButtonIndex == MouseButton.WheelDown)
            {
                CycleWeapon(1);
            }
        }
        else if (@event is InputEventKey key && key.Pressed && !key.Echo)
        {
            if (key.PhysicalKeycode == Key.Key1) SetWeapon(0);
            else if (key.PhysicalKeycode == Key.Key2) SetWeapon(1);
            else if (key.PhysicalKeycode == Key.Key3) SetWeapon(2);
        }
    }

    private void BeginCharge()
    {
        if (!Alive || _cooldown > 0f || Config.Weapons.Count == 0) return;
        _charging = true;
        _chargeTime = 0f;
        _movedWhileCharging = Velocity.Length() > 12f;
    }

    private void ReleaseCharge()
    {
        if (!_charging) return;
        _charging = false;
        if (!Alive || _cooldown > 0f) return;

        WeaponConfig? weapon = CurrentWeapon;
        if (weapon == null) return;

        float ratio = ChargeRatio;
        float multiplier = 1f + (MaxChargeMultiplier - 1f) * ratio;
        Fire(weapon, weapon.BaseDamage * multiplier, ratio);

        _chargeTime = 0f;
        _movedWhileCharging = false;
    }

    private void Fire(WeaponConfig weapon, float damage, float ratio)
    {
        var projectile = new Projectile { Name = "Projectile" };
        projectile.Setup(weapon, AimDirection, damage, ratio);
        projectile.Position = GlobalPosition + AimDirection * 18f;
        Game.ProjectileLayer.AddChild(projectile);

        _cooldown = Config.AttackInterval;
        _shotKick = 1f;

        Game.Shake(1.2f + ratio * 3.2f);
        InkBurst.Spawn(Game.FxLayer, GlobalPosition + AimDirection * 20f, weapon.Tint,
            4 + (int)(ratio * 7f), 0.55f + ratio * 0.7f);
    }

    public void SetWeapon(int index)
    {
        if (Config.Weapons.Count == 0) return;
        int clamped = Mathf.Clamp(index, 0, Config.Weapons.Count - 1);
        if (clamped == WeaponIndex) return;
        WeaponIndex = clamped;
        CancelCharge();
        QueueRedraw();
    }

    private void CycleWeapon(int step)
    {
        int count = Config.Weapons.Count;
        if (count == 0) return;
        SetWeapon((WeaponIndex + step % count + count) % count);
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

        Health = Mathf.Max(0, Health - Mathf.RoundToInt(damage));
        _invulnerable = 0.8f;
        _knockback = fromDirection.Normalized() * 260f;
        CancelCharge();

        FloatingText.Spawn(Game.FxLayer, GlobalPosition + new Vector2(0f, -48f),
            Mathf.RoundToInt(damage).ToString(), Palette.Cinnabar, 20);
        InkBurst.Spawn(Game.FxLayer, GlobalPosition, new Color("#8C2F2A"), 9, 1f);
        Game.Shake(3.5f);

        if (Health <= 0) Game.OnPlayerDied();
    }

    public void ResetForRespawn(Vector2 position)
    {
        Health = MaxHealth;
        GlobalPosition = position;
        Velocity = Vector2.Zero;
        _knockback = Vector2.Zero;
        _moveTarget = position;
        _moving = false;
        _invulnerable = 2.5f;
        CancelCharge();
        Modulate = Colors.White;
    }

    public override void _Draw()
    {
        float speed = Velocity.Length();
        float bob = Mathf.Sin(_sway * 2f) * (speed > 12f ? 1.3f : 0.5f);

        // 投影
        DrawEllipse(new Vector2(0f, 16f), 15f, 6f, new Color(0.14f, 0.15f, 0.14f, 0.14f), true, -1f, true);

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

        // 手持兵器
        WeaponConfig? weapon = CurrentWeapon;
        if (weapon != null)
        {
            Vector2 hand = new Vector2(0f, bob - 2f) + AimDirection * (8f - 4f * _shotKick)
                           + new Vector2(AimDirection.X >= 0f ? 2f : -2f, 0f);
            WeaponVisuals.DrawWeapon(this, hand, AimDirection.Angle(), 0.58f,
                weapon.Id, weapon.Tint, IsCharging ? ChargeRatio : 0f);
        }
    }
}
