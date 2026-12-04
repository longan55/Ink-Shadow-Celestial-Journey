using System.Collections.Generic;
using Godot;

namespace InkArcher;

/// <summary>飞行中的虚影武器：命中敌人造成伤害后消散。</summary>
public partial class Projectile : Area2D
{
    private WeaponConfig _weapon = null!;
    private Vector2 _velocity;
    private float _damage;
    private float _chargeRatio;
    private Color _element = Palette.Ink;
    private bool _crit;
    private bool _spiritCharged = true;
    private float _lifetime = 1f;
    private float _age;
    private bool _dead;
    private float _damageScale = 1f;
    private int _hitCount;

    private readonly HashSet<Enemy> _hitEnemies = new();
    private readonly List<Vector2> _trail = new();
    private float _trailTimer;

    public void Setup(WeaponConfig weapon, Vector2 direction, float damage, float chargeRatio,
        Color elementTint, bool crit, float damageScale = 1f, bool spiritCharged = true)
    {
        _weapon = weapon;
        _velocity = direction.Normalized() * weapon.ProjectileSpeed;
        _damage = damage;
        _chargeRatio = Mathf.Clamp(chargeRatio, 0f, 1f);
        _element = elementTint;
        _crit = crit;
        _damageScale = Mathf.Max(0f, damageScale);
        _spiritCharged = spiritCharged;
        _lifetime = weapon.Lifetime;
    }

    public override void _Ready()
    {
        CollisionLayer = 1u << 2;
        CollisionMask = 1u << 1;
        Monitoring = true;
        ZIndex = 20;

        var shape = new CollisionShape2D
        {
            Shape = new CapsuleShape2D { Radius = 8f, Height = 46f },
            Rotation = _velocity.Angle() - Mathf.Pi / 2f,
        };
        AddChild(shape);

        BodyEntered += OnBodyEntered;
        _trail.Add(GlobalPosition);
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _age += dt;
        if (_age >= _lifetime)
        {
            QueueFree();
            return;
        }

        GlobalPosition += _velocity * dt;

        _trailTimer += dt;
        if (_trailTimer >= 0.018f)
        {
            _trailTimer = 0f;
            _trail.Insert(0, GlobalPosition);
            if (_trail.Count > 9) _trail.RemoveAt(_trail.Count - 1);
        }

        QueueRedraw();
    }

    public override void _Draw()
    {
        Color trailBase = _spiritCharged ? _element : new Color(Palette.Ink, 0.75f);

        // 灵根属性的墨迹拖尾
        if (_trail.Count >= 2)
        {
            var points = new Vector2[_trail.Count];
            var colors = new Color[_trail.Count];
            for (int i = 0; i < _trail.Count; i++)
            {
                points[i] = _trail[i] - GlobalPosition;
                float t = 1f - i / (float)_trail.Count;
                colors[i] = new Color(trailBase, 0.18f * t * (0.4f + _chargeRatio));
            }
            DrawPolylineColors(points, colors, 6f + 6f * _chargeRatio, true);
        }

        if (_chargeRatio > 0.01f || _crit)
        {
            float pulse = _crit ? 1.15f : 1f;
            DrawCircle(Vector2.Zero, (9f + 9f * _chargeRatio) * pulse,
                new Color(trailBase, 0.08f * _chargeRatio + (_crit ? 0.06f : 0f)));
        }

        float scale = _weapon.ProjectileScale * (1f + _chargeRatio * 0.15f + (_crit ? 0.12f : 0f));
        Color qiTint = _weapon.Tint.Lerp(trailBase, 0.5f);

        // 虚影固定朝向飞行方向，绝不在空中旋转。
        DrawSetTransform(Vector2.Zero, _velocity.Angle(), new Vector2(scale, scale));
        switch (_weapon.Category)
        {
            case "bow":
                WeaponVisuals.DrawArrowProjectile(this, qiTint, 0.35f + _chargeRatio * 0.6f);
                break;
            case "dao":
                DrawDaoQi(qiTint);
                break;
            case "hammer":
                DrawHammerQi(qiTint);
                break;
            default:
                DrawSwordQi(qiTint);
                break;
        }
        DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
    }

    /// <summary>剑：细长锋锐的剑气月牙。</summary>
    private void DrawSwordQi(Color tint)
    {
        Vector2[] shape =
        {
            new(-30f, 0f), new(-8f, -5.2f), new(30f, -1.2f),
            new(36f, 0f), new(30f, 1.2f), new(-8f, 5.2f),
        };
        DrawColoredPolygon(shape, new Color(tint, 0.26f + 0.2f * _chargeRatio));
        DrawPolyline(new[]
        {
            new Vector2(-26f, 0f), new Vector2(-6f, -4f), new Vector2(28f, -0.9f),
            new Vector2(34f, 0f), new Vector2(28f, 0.9f), new Vector2(-6f, 4f),
        }, new Color(tint, 0.85f), 1.6f, true);
        DrawLine(new Vector2(-24f, 0f), new Vector2(30f, 0f),
            new Color(1f, 1f, 1f, 0.5f), 1.3f, true);
        DrawLine(new Vector2(-38f, 0f), new Vector2(-24f, 0f),
            new Color(tint, 0.32f), 2f, true);
    }

    /// <summary>刀：更宽更厚的刀气。</summary>
    private void DrawDaoQi(Color tint)
    {
        Vector2[] shape =
        {
            new(-26f, 0f), new(-12f, -8f), new(18f, -9f), new(34f, -2f),
            new(37f, 0f), new(34f, 2f), new(18f, 9f), new(-12f, 8f),
        };
        DrawColoredPolygon(shape, new Color(tint, 0.3f + 0.2f * _chargeRatio));
        DrawPolyline(new[]
        {
            new Vector2(-24f, 0f), new Vector2(-11f, -7f), new Vector2(18f, -8f),
            new Vector2(32f, -1.8f), new Vector2(35f, 0f), new Vector2(32f, 1.8f),
            new Vector2(18f, 8f), new Vector2(-11f, 7f),
        }, new Color(tint, 0.9f), 1.8f, true);
        DrawLine(new Vector2(-16f, -5f), new Vector2(24f, -6f),
            new Color(Palette.Ink, 0.7f), 2.4f, true);
        DrawLine(new Vector2(-18f, 0f), new Vector2(30f, 0f),
            new Color(1f, 1f, 1f, 0.3f), 1.2f, true);
    }

    /// <summary>锤：厚重的锤罡团块，附带短促冲击尾迹。</summary>
    private void DrawHammerQi(Color tint)
    {
        DrawCircle(Vector2.Zero, 15f + 3f * _chargeRatio, new Color(tint, 0.14f));
        DrawCircle(Vector2.Zero, 9f + 2f * _chargeRatio, new Color(tint, 0.35f + 0.2f * _chargeRatio));
        DrawLine(new Vector2(-22f, 0f), new Vector2(14f, 0f),
            new Color(tint, 0.35f), 9f + 3f * _chargeRatio, true);

        Vector2[] head =
        {
            new(8f, -7f), new(22f, -5f), new(24f, 0f), new(22f, 5f), new(8f, 7f),
        };
        DrawColoredPolygon(head, new Color(tint, 0.5f));
        DrawPolyline(new[]
        {
            head[0], head[1], head[2], head[3], head[4], head[0],
        }, new Color(Palette.Ink, 0.7f), 1.4f, true);
        DrawCircle(new Vector2(-6f, 0f), 2.5f, new Color(1f, 1f, 1f, 0.35f));
    }

    private void OnBodyEntered(Node2D body)
    {
        if (_dead || !IsInstanceValid(body)) return;
        if (body is not Enemy enemy) return;
        if (_hitEnemies.Contains(enemy)) return;

        _hitEnemies.Add(enemy);

        float falloff = _weapon.Effect == "pierce"
            ? Mathf.Pow(Mathf.Clamp(_weapon.PierceFalloff, 0.1f, 1f), _hitCount)
            : 1f;
        Color hitElement = _spiritCharged ? _element : Palette.Ink;
        WeaponConfig? effectWeapon = _spiritCharged ? _weapon : null;
        enemy.TakeDamage(_damage * falloff, _velocity.Normalized(), _chargeRatio, _crit,
            hitElement, effectWeapon, _damageScale);

        _hitCount++;
        bool canPierce = _weapon.Effect == "pierce" && _hitCount <= _weapon.PierceCount;
        if (canPierce)
        {
            if (_hitCount > 1)
            {
                FloatingText.Spawn(GetParent(), GlobalPosition + new Vector2(0f, -24f),
                    "穿透", new Color(_element, 0.9f), 13);
            }
            return;
        }

        _dead = true;
        QueueFree();
    }
}
