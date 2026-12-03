using Godot;

namespace InkArcher;

/// <summary>墨魇：缓缓逼近的墨色妖影，碰到玩家会造成伤害。</summary>
public partial class Enemy : CharacterBody2D
{
    public Main Game = null!;
    public float MaxHealth = 100f;
    public float Health = 100f;
    public float Speed = 112f;

    private readonly RandomNumberGenerator _rng = new();
    private float _time;
    private float _hitFlash;
    private float _contactTimer;
    private float _spawnGrace;
    private float _wanderTimer;
    private Vector2 _wanderDirection = Vector2.Right;
    private Vector2 _knockback;

    public override void _Ready()
    {
        CollisionLayer = 1u << 1;
        CollisionMask = 0u;

        AddChild(new CollisionShape2D
        {
            Shape = new CircleShape2D { Radius = 14f },
        });

        _rng.Randomize();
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

        Vector2 desired = Vector2.Zero;
        Vector2 toPlayer = Game.Player.GlobalPosition - GlobalPosition;
        float distance = toPlayer.Length();
        Vector2 directionToPlayer = distance > 0.1f ? toPlayer / distance : Vector2.Zero;

        if (Game.IsPlayerAlive && distance < 860f)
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

        // 简单分离，避免墨魇完全重叠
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

        Velocity = desired + _knockback;
        MoveAndSlide();

        GlobalPosition = new Vector2(
            Mathf.Clamp(GlobalPosition.X, 60f, Main.MapSize.X - 60f),
            Mathf.Clamp(GlobalPosition.Y, 60f, Main.MapSize.Y - 60f));

        if (Game.IsPlayerAlive && distance < 34f && _contactTimer <= 0f && _spawnGrace <= 0f)
        {
            _contactTimer = 0.9f;
            Game.Player.TakeDamage(12f, directionToPlayer);
        }

        QueueRedraw();
    }

    public void TakeDamage(float damage, Vector2 fromDirection, float chargeRatio = 0f)
    {
        Health -= damage;
        _hitFlash = 1f;
        _knockback = fromDirection.Normalized() * 240f;

        Color color = chargeRatio > 0.75f ? Palette.Cinnabar : Palette.Ink;
        int fontSize = chargeRatio > 0.75f ? 26 : 19;
        FloatingText.Spawn(Game.FxLayer, GlobalPosition + new Vector2(0f, -42f),
            Mathf.RoundToInt(damage).ToString(), color, fontSize);

        InkBurst.Spawn(Game.FxLayer, GlobalPosition, Palette.Ink, 8 + (int)(chargeRatio * 8), 0.9f + chargeRatio * 0.6f);

        if (Health <= 0f) Die();
    }

    private void Die()
    {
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

        // 血色双目
        var eye = new Color("#C8402F");
        float eyePulse = 0.5f + 0.5f * Mathf.Sin(_time * 3.4f);
        DrawCircle(new Vector2(-5f, -2f), 4f, new Color(eye, 0.16f + 0.08f * eyePulse));
        DrawCircle(new Vector2(5f, -2f), 4f, new Color(eye, 0.16f + 0.08f * eyePulse));
        DrawCircle(new Vector2(-5f, -2f), 1.7f, eye);
        DrawCircle(new Vector2(5f, -2f), 1.7f, eye);

        if (_hitFlash > 0.01f)
        {
            var flash = new Color(1f, 1f, 1f, 0.32f * _hitFlash);
            DrawCircle(new Vector2(0f, 0f), 15f, flash);
            DrawCircle(new Vector2(-9f, 2f), 10f, flash);
            DrawCircle(new Vector2(9f, 2f), 10f, flash);
            DrawCircle(new Vector2(0f, -8f), 10f, flash);
        }

        DrawSetTransform(Vector2.Zero, 0f, Vector2.One);

        if (Health < MaxHealth)
        {
            float ratio = Mathf.Clamp(Health / MaxHealth, 0f, 1f);
            DrawRect(new Rect2(-19f, -38f, 38f, 4f), new Color(0.10f, 0.10f, 0.10f, 0.35f));
            DrawRect(new Rect2(-19f, -38f, 38f * ratio, 4f), new Color(Palette.Cinnabar, 0.9f));
        }
    }
}
