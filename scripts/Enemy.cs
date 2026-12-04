using Godot;

namespace InkArcher;

/// <summary>墨魇：缓缓逼近的墨色妖影，碰到玩家会造成伤害。</summary>
public partial class Enemy : CharacterBody2D
{
    public Main Game = null!;
    public StageConfig Stage = new();
    public float MaxHealth = 100f;
    public float Health = 100f;
    public float Speed = 112f;

    private static readonly Font NameFont = new SystemFont
    {
        FontNames = new[] { "Microsoft YaHei UI", "Microsoft YaHei", "SimHei", "Noto Sans CJK SC" },
    };

    private readonly RandomNumberGenerator _rng = new();
    private float _time;
    private float _hitFlash;
    private float _contactTimer;
    private float _spawnGrace;
    private float _wanderTimer;
    private Vector2 _wanderDirection = Vector2.Right;
    private Vector2 _knockback;

    // 武器特效状态。
    private float _stunTimer;
    private Color _stunTint = new("#C08A3E");
    private float _paralysis;
    private float _woundTimer;
    private float _woundBonus;
    private float _dotTimer;
    private float _dotTickTimer;
    private float _dotTickDamage;
    private float _dotInterval = 0.5f;
    private Color _dotTint = Palette.Jade;
    private bool _dead;

    public void Setup(Main game, StageConfig stage)
    {
        Game = game;
        Stage = stage;
    }

    public override void _Ready()
    {
        CollisionLayer = 1u << 1;
        CollisionMask = 0u;

        AddChild(new CollisionShape2D
        {
            Shape = new CircleShape2D { Radius = 14f },
        });

        _rng.Randomize();
        float scale = Mathf.Max(0.05f, Stage.Scale);
        MaxHealth = 100f * scale * _rng.RandfRange(0.9f, 1.1f);
        Health = MaxHealth;
        Speed = 112f * Mathf.Max(0.1f, Stage.MoveScale);

        _time = _rng.RandfRange(0f, 10f);
        _spawnGrace = 0.8f;
        _contactTimer = 0f;
        _wanderTimer = _rng.RandfRange(1.2f, 3f);
        _wanderDirection = RandomDirection();

        Modulate = new Color(1f, 1f, 1f, 0f);
        var tween = CreateTween();
        tween.TweenProperty(this, "modulate:a", 1f, 0.35f);
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _time += dt;
        _hitFlash = Mathf.Max(0f, _hitFlash - dt * 4.5f);
        _contactTimer = Mathf.Max(0f, _contactTimer - dt);
        _spawnGrace = Mathf.Max(0f, _spawnGrace - dt);
        _knockback *= Mathf.Exp(-7f * dt);
        _stunTimer = Mathf.Max(0f, _stunTimer - dt);
        _woundTimer = Mathf.Max(0f, _woundTimer - dt);
        if (_woundTimer <= 0f) _woundBonus = 0f;

        // 雷灵根：未命中时麻痹值随时间衰减。
        if (_paralysis > 0f)
        {
            float decay = Game.Player?.Root?.ParalysisDecay ?? 0f;
            _paralysis = Mathf.Max(0f, _paralysis - decay * dt);
        }

        TickDot(dt);

        bool stunned = _stunTimer > 0f;
        Vector2 desired = Vector2.Zero;
        Vector2 toPlayer = Game.Player.GlobalPosition - GlobalPosition;
        float distance = toPlayer.Length();
        Vector2 directionToPlayer = distance > 0.1f ? toPlayer / distance : Vector2.Zero;

        if (stunned)
        {
            desired = Vector2.Zero;
        }
        else if (Game.IsPlayerAlive && distance < 860f)
        {
            desired = directionToPlayer * Speed;
        }
        else
        {
            _wanderTimer -= dt;
            if (_wanderTimer <= 0f)
            {
                _wanderTimer = _rng.RandfRange(1.6f, 3.6f);
                _wanderDirection = RandomDirection();
            }
            desired = _wanderDirection * Speed * 0.42f;
        }

        // 简单分离，避免墨魇完全重叠（眩晕时被定住，不参与推挤）
        if (!stunned)
        {
            var enemies = Game.Enemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                Enemy other = enemies[i];
                if (other == this || !IsInstanceValid(other)) continue;
                Vector2 offset = GlobalPosition - other.GlobalPosition;
                float length = offset.Length();
                if (length < 36f)
                {
                    Vector2 push = length > 0.1f ? offset / length : new Vector2(1f, 0f);
                    desired += push * (36f - length) * 2.4f;
                }
            }
        }

        Velocity = desired + _knockback;
        MoveAndSlide();

        GlobalPosition = new Vector2(
            Mathf.Clamp(GlobalPosition.X, 60f, Main.MapSize.X - 60f),
            Mathf.Clamp(GlobalPosition.Y, 60f, Main.MapSize.Y - 60f));

        if (Game.IsPlayerAlive && distance < 34f && _contactTimer <= 0f && _spawnGrace <= 0f && !stunned)
        {
            _contactTimer = 0.9f;
            Game.Player.TakeDamage(10f * Mathf.Max(0.05f, Stage.Scale), directionToPlayer);
        }

        QueueRedraw();
    }

    public void TakeDamage(float damage, Vector2 fromDirection, float chargeRatio = 0f,
        bool crit = false, Color? elementTint = null, WeaponConfig? weapon = null,
        float damageScale = 1f)
    {
        if (_dead) return;

        Color element = elementTint ?? Palette.Ink;

        // 刀的重伤：目标处于重伤状态时，本次伤害提高。
        if (_woundTimer > 0f) damage *= 1f + _woundBonus;

        Health -= damage;
        _hitFlash = 1f;

        SpiritRootConfig? root = Game.Player?.RootAwakened == true ? Game.Player.Root : null;

        // 击退：默认按暴击区分，武器配置了 knockback 时取更强值并随蓄力提升。
        float push = crit ? 300f : 240f;
        if (weapon != null && weapon.Knockback > 0f)
        {
            push = Mathf.Max(push, weapon.Knockback * Mathf.Lerp(0.7f, 1.4f, Mathf.Clamp(chargeRatio, 0f, 1f)));
        }

        // 风灵根：所有攻击的击退效果按倍率增强。
        if (root != null && root.KnockbackMultiplier > 0f) push *= root.KnockbackMultiplier;
        _knockback = fromDirection.Normalized() * push;

        Color color = crit
            ? element.Lightened(0.22f)
            : (chargeRatio > 0.75f ? Palette.Cinnabar : element);
        int fontSize = crit ? 27 : (chargeRatio > 0.75f ? 26 : 19);
        string text = crit ? $"暴击 {Mathf.RoundToInt(damage)}" : Mathf.RoundToInt(damage).ToString();
        FloatingText.Spawn(Game.FxLayer, GlobalPosition + new Vector2(0f, -42f), text, color, fontSize);

        InkBurst.Spawn(Game.FxLayer, GlobalPosition, element,
            8 + (int)(chargeRatio * 8) + (crit ? 4 : 0), 0.9f + chargeRatio * 0.6f);

        if (weapon != null) ApplyWeaponEffect(weapon, element, damageScale);

        // 雷灵根：累积麻痹值，达到阈值时触发眩晕并清零。
        if (root != null && root.ParalysisPerHit > 0f)
        {
            _paralysis += root.ParalysisPerHit;
            if (_paralysis >= Mathf.Max(1f, root.ParalysisThreshold))
            {
                _paralysis = 0f;
                _stunTint = root.Color;
                _stunTimer = Mathf.Max(_stunTimer, root.ThunderStunDuration);
                FloatingText.Spawn(Game.FxLayer, GlobalPosition + new Vector2(0f, -58f),
                    "麻痹 · 眩晕", new Color(root.Color, 0.95f), 16);
                InkBurst.Spawn(Game.FxLayer, GlobalPosition, root.Color, 8, 0.9f);
                Game.Shake(1.6f);
            }
        }

        // 暗灵根：按实际伤害吸取气血与灵力。
        Game.Player?.OnDamageDealt(damage);

        if (Health <= 0f) Die();
    }

    /// <summary>把武器的特殊效果施加到墨魇身上，并给出对应的命中反馈。</summary>
    private void ApplyWeaponEffect(WeaponConfig weapon, Color element, float damageScale)
    {
        switch (weapon.Effect)
        {
            case "stun":
                _stunTimer = Mathf.Max(_stunTimer, weapon.StunDuration);
                _stunTint = new Color("#C08A3E");
                FloatingText.Spawn(Game.FxLayer, GlobalPosition + new Vector2(0f, -58f),
                    "眩晕", new Color("#C08A3E"), 16);
                InkBurst.Spawn(Game.FxLayer, GlobalPosition + new Vector2(0f, -12f),
                    new Color("#C08A3E"), 6, 0.6f);
                Game.Shake(1.6f);
                break;

            case "wound":
                _woundTimer = Mathf.Max(_woundTimer, weapon.WoundDuration);
                _woundBonus = Mathf.Max(_woundBonus, weapon.WoundBonus);
                FloatingText.Spawn(Game.FxLayer, GlobalPosition + new Vector2(0f, -58f),
                    "重伤", new Color("#8C2F2A"), 16);
                break;

            case "dot":
                _dotTimer = Mathf.Max(_dotTimer, weapon.DotDuration);
                _dotTickDamage = Mathf.Max(1f, weapon.DotDamage * damageScale);
                _dotInterval = Mathf.Max(0.1f, weapon.DotInterval);
                if (_dotTickTimer <= 0f) _dotTickTimer = _dotInterval;
                _dotTint = element;
                FloatingText.Spawn(Game.FxLayer, GlobalPosition + new Vector2(0f, -58f),
                    "蚀伤", _dotTint, 15);
                break;

            case "knockback":
                FloatingText.Spawn(Game.FxLayer, GlobalPosition + new Vector2(0f, -58f),
                    "击退", new Color(element.Lightened(0.2f), 0.9f), 15);
                break;
        }
    }

    /// <summary>弓的持续伤害：按配置间隔结算，伤害随玩家灵根增伤缩放。</summary>
    private void TickDot(float dt)
    {
        if (_dotTimer <= 0f) return;

        _dotTimer -= dt;
        _dotTickTimer -= dt;
        while (_dotTickTimer <= 0f && _dotTimer > 0f && !_dead)
        {
            _dotTickTimer += Mathf.Max(0.1f, _dotInterval);
            Health -= _dotTickDamage;
            _hitFlash = Mathf.Max(_hitFlash, 0.35f);

            Vector2 textPosition = GlobalPosition + new Vector2(GD.Randf() * 22f - 11f, -30f);
            FloatingText.Spawn(Game.FxLayer, textPosition,
                $"蚀 {Mathf.RoundToInt(_dotTickDamage)}", _dotTint, 14);
            InkBurst.Spawn(Game.FxLayer, GlobalPosition, _dotTint, 3, 0.35f);

            if (Health <= 0f)
            {
                Die();
                break;
            }
        }
    }

    private void Die()
    {
        if (_dead) return;
        _dead = true;
        Game.OnEnemyKilled(this);
        InkBurst.Spawn(Game.FxLayer, GlobalPosition, Palette.Ink, 20, 1.7f);
        FloatingText.Spawn(Game.FxLayer, GlobalPosition + new Vector2(0f, -18f), "斩", Palette.Cinnabar, 24);
        Game.Shake(2.5f);
        QueueFree();
    }

    private Vector2 RandomDirection()
    {
        float angle = _rng.RandfRange(0f, Mathf.Tau);
        return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
    }

    public override void _Draw()
    {
        float bob = Mathf.Sin(_time * 2.1f) * 2.6f;
        var ink = new Color(0.095f, 0.105f, 0.105f, 0.94f);

        DrawEllipse(new Vector2(0f, 12f), 17f, 6f, new Color(0.14f, 0.15f, 0.14f, 0.13f), true, -1f, true);

        DrawSetTransform(new Vector2(0f, bob), 0f, Vector2.One);

        // 飘散的下摆
        for (int i = 0; i < 3; i++)
        {
            float sway = Mathf.Sin(_time * 2.3f + i * 1.8f) * 4f;
            DrawPolyline(new[]
            {
                new Vector2(-7f + i * 7f, 9f),
                new Vector2(-9f + i * 8f + sway * 0.5f, 19f),
                new Vector2(-11f + i * 9f + sway, 29f),
            }, new Color(0.10f, 0.11f, 0.11f, 0.32f - i * 0.06f), 3.2f - i * 0.6f, true);
        }

        // 墨团本体
        DrawCircle(new Vector2(0f, 0f), 15f, ink);
        DrawCircle(new Vector2(-9f, 2f), 10f, ink);
        DrawCircle(new Vector2(9f, 2f), 10f, ink);
        DrawCircle(new Vector2(0f, -8f), 10f, ink);
        DrawCircle(new Vector2(-4f, 8f), 7f, ink);
        DrawCircle(new Vector2(5f, 7f), 7f, ink);
        DrawArc(new Vector2(0f, 0f), 15f, 0f, Mathf.Tau, 28,
            new Color(0.27f, 0.29f, 0.28f, 0.28f), 2f, true);

        // 血色双目；眩晕时神志涣散，变成灰白。
        bool stunned = _stunTimer > 0f;
        Color eye = stunned ? new Color(0.52f, 0.52f, 0.48f) : new Color("#C8402F");
        float eyePulse = 0.5f + 0.5f * Mathf.Sin(_time * 3.4f);
        DrawCircle(new Vector2(-5f, -2f), 4f, new Color(eye, 0.16f + 0.08f * eyePulse));
        DrawCircle(new Vector2(5f, -2f), 4f, new Color(eye, 0.16f + 0.08f * eyePulse));
        DrawCircle(new Vector2(-5f, -2f), 1.7f, eye);
        DrawCircle(new Vector2(5f, -2f), 1.7f, eye);

        // 被棍击退时的残影速度线。
        if (_knockback.Length() > 90f)
        {
            Vector2 dir = _knockback.Normalized();
            Vector2 perp = new Vector2(-dir.Y, dir.X);
            for (int i = -1; i <= 1; i++)
            {
                Vector2 offset = perp * (i * 8f);
                DrawLine(offset - dir * 8f, offset - dir * (20f + Mathf.Abs(i) * 6f),
                    new Color(0.10f, 0.11f, 0.11f, 0.34f), 2f, true);
            }
        }

        DrawParalysisMark();
        if (_woundTimer > 0f) DrawWoundMark();
        if (_stunTimer > 0f) DrawStunMark();
        if (_dotTimer > 0f) DrawDotMark();

        if (_hitFlash > 0.01f)
        {
            var flash = new Color(1f, 1f, 1f, 0.32f * _hitFlash);
            DrawCircle(new Vector2(0f, 0f), 15f, flash);
            DrawCircle(new Vector2(-9f, 2f), 10f, flash);
            DrawCircle(new Vector2(9f, 2f), 10f, flash);
            DrawCircle(new Vector2(0f, -8f), 10f, flash);
        }

        DrawSetTransform(Vector2.Zero, 0f, Vector2.One);

        // 境界名与数字等级，便于判断越级风险。
        string stageLabel = $"{Stage.Realm} · {Stage.Stage}  Lv.{Stage.Level}";
        DrawString(NameFont, new Vector2(-70f, -50f), stageLabel, HorizontalAlignment.Center,
            140f, 11, new Color(0.16f, 0.17f, 0.16f, 0.62f));

        if (Health < MaxHealth)
        {
            float ratio = Mathf.Clamp(Health / MaxHealth, 0f, 1f);
            DrawRect(new Rect2(-19f, -38f, 38f, 4f), new Color(0.10f, 0.10f, 0.10f, 0.35f));
            DrawRect(new Rect2(-19f, -38f, 38f * ratio, 4f), new Color(Palette.Cinnabar, 0.9f));
        }

        // 状态小标记：伤（红）/ 晕（金或雷紫）/ 蚀（灵根色）/ 麻痹（雷色），便于一眼分辨。
        float pipX = -19f;
        if (_woundTimer > 0f)
        {
            DrawRect(new Rect2(pipX, -33f, 8f, 3f), new Color("#8C2F2A", 0.95f));
            pipX += 10f;
        }
        if (_stunTimer > 0f)
        {
            DrawRect(new Rect2(pipX, -33f, 8f, 3f), new Color(_stunTint, 0.95f));
            pipX += 10f;
        }
        if (_dotTimer > 0f)
        {
            DrawRect(new Rect2(pipX, -33f, 8f, 3f), new Color(_dotTint, 0.95f));
            pipX += 10f;
        }
        if (_paralysis > 0f)
        {
            Color paralysisTint = Game.Player?.Root?.Color ?? new Color("#7C67C4");
            DrawRect(new Rect2(pipX, -33f, 8f, 3f), new Color(paralysisTint, 0.95f));
        }
    }

    /// <summary>刀的重伤：暗红裂痕与脉动伤环。</summary>
    private void DrawWoundMark()
    {
        float pulse = 0.5f + 0.5f * Mathf.Sin(_time * 6f);
        DrawArc(Vector2.Zero, 17f, 0f, Mathf.Tau, 28,
            new Color("#8C2F2A", 0.35f + 0.25f * pulse), 2f, true);
        DrawPolyline(new[]
        {
            new Vector2(-11f, -6f), new Vector2(-4f, -1f), new Vector2(-7f, 7f),
        }, new Color("#7A2420", 0.75f), 1.6f, true);
        DrawPolyline(new[]
        {
            new Vector2(2f, -10f), new Vector2(6f, -2f), new Vector2(2f, 6f),
        }, new Color("#7A2420", 0.65f), 1.4f, true);
        DrawPolyline(new[]
        {
            new Vector2(9f, -4f), new Vector2(13f, 2f), new Vector2(10f, 9f),
        }, new Color("#7A2420", 0.55f), 1.3f, true);
    }

    /// <summary>眩晕：头顶环绕晕圈与墨点；金色来自锤，紫色来自雷灵根麻痹。</summary>
    private void DrawStunMark()
    {
        float cx = 0f;
        float cy = -24f;
        DrawArc(new Vector2(cx, cy), 13f, 0f, Mathf.Tau, 24,
            new Color(_stunTint, 0.45f), 1.4f, true);
        for (int i = 0; i < 3; i++)
        {
            float angle = _time * 8f + i * Mathf.Tau / 3f;
            Vector2 point = new Vector2(cx + Mathf.Cos(angle) * 13f, cy + Mathf.Sin(angle) * 5f);
            DrawCircle(point, 2f, new Color(_stunTint, 0.85f));
        }
    }

    /// <summary>雷灵根：麻痹值越高，身周电弧越密集。</summary>
    private void DrawParalysisMark()
    {
        SpiritRootConfig? root = Game.Player?.RootAwakened == true ? Game.Player.Root : null;
        if (root == null || root.ParalysisPerHit <= 0f) return;

        float ratio = Mathf.Clamp(_paralysis / Mathf.Max(1f, root.ParalysisThreshold), 0f, 1f);
        if (ratio <= 0.01f) return;

        Color arcColor = new Color(root.Color, 0.25f + 0.45f * ratio);
        int arcs = 2 + (int)(ratio * 3f);
        for (int i = 0; i < arcs; i++)
        {
            float angle = _time * 6f + i * Mathf.Tau / arcs;
            float radius = 16f + 3f * Mathf.Sin(_time * 9f + i);
            Vector2 a = new(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius * 0.7f);
            Vector2 b = new(Mathf.Cos(angle + 0.5f) * (radius + 4f),
                Mathf.Sin(angle + 0.5f) * (radius + 4f) * 0.7f);
            DrawLine(a, b, arcColor, 1.4f, true);
            DrawCircle(b, 1.2f + ratio, new Color(root.Color, 0.7f * ratio));
        }
    }

    /// <summary>弓的蚀伤：灵根色的上升墨泡与脉动环。</summary>
    private void DrawDotMark()
    {
        float pulse = 0.5f + 0.5f * Mathf.Sin(_time * 5f);
        DrawArc(Vector2.Zero, 18f, 0f, Mathf.Tau, 28,
            new Color(_dotTint, 0.25f + 0.18f * pulse), 2f, true);
        for (int i = 0; i < 4; i++)
        {
            float t = Mathf.PosMod(_time * 0.8f + i * 0.25f, 1f);
            float angle = i * Mathf.Tau / 4f + _time;
            Vector2 point = new Vector2(Mathf.Cos(angle) * 11f, 5f - t * 26f);
            DrawCircle(point, 1.8f * (1f - 0.5f * t), new Color(_dotTint, 0.55f * (1f - t)));
        }
    }
}
