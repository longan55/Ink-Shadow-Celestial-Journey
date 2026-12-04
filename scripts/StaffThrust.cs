using System.Collections.Generic;
using Godot;

namespace InkArcher;

/// <summary>棍：不飞行，而是如如意金箍棒般向前伸长戳击，命中后强力击退。</summary>
public partial class StaffThrust : Area2D
{
    private WeaponConfig _weapon = null!;
    private Vector2 _forward = Vector2.Right;
    private float _damage;
    private float _chargeRatio;
    private Color _element = Palette.Ink;
    private bool _crit;
    private bool _spiritCharged = true;
    private float _damageScale = 1f;
    private float _length = 320f;
    private float _width = 18f;
    private float _age;

    private readonly HashSet<Enemy> _hitEnemies = new();

    private const float ExtendTime = 0.07f;
    private const float HoldTime = 0.08f;
    private const float RetractTime = 0.14f;
    private float TotalTime => ExtendTime + HoldTime + RetractTime;

    public void Setup(WeaponConfig weapon, Vector2 direction, float damage, float chargeRatio,
        Color elementTint, bool crit, bool spiritCharged, float damageScale = 1f)
    {
        _weapon = weapon;
        _forward = direction.LengthSquared() > 0.001f ? direction.Normalized() : Vector2.Right;
        _damage = damage;
        _chargeRatio = Mathf.Clamp(chargeRatio, 0f, 1f);
        _element = elementTint;
        _crit = crit;
        _spiritCharged = spiritCharged;
        _damageScale = Mathf.Max(0f, damageScale);
        _length = Mathf.Max(80f, weapon.Range);
        _width = 16f + 10f * _chargeRatio;
    }

    public override void _Ready()
    {
        CollisionLayer = 1u << 2;
        CollisionMask = 1u << 1;
        Monitoring = true;
        ZIndex = 19;
        Rotation = _forward.Angle();

        AddChild(new CollisionShape2D
        {
            Shape = new RectangleShape2D { Size = new Vector2(_length, _width) },
            Position = new Vector2(_length * 0.5f, 0f),
        });

        BodyEntered += OnBodyEntered;
    }

    public override void _PhysicsProcess(double delta)
    {
        _age += (float)delta;
        if (_age >= TotalTime)
        {
            QueueFree();
            return;
        }

        // 伸长与停留阶段可以命中，收棍阶段不再结算。
        if (_age > ExtendTime + HoldTime) Monitoring = false;

        QueueRedraw();
    }

    private float CurrentLength()
    {
        if (_age <= ExtendTime)
        {
            return _length * Mathf.Clamp(_age / ExtendTime, 0f, 1f);
        }
        if (_age <= ExtendTime + HoldTime) return _length;

        float t = Mathf.Clamp((_age - ExtendTime - HoldTime) / RetractTime, 0f, 1f);
        return _length * (1f - t);
    }

    public override void _Draw()
    {
        float length = CurrentLength();
        if (length < 2f) return;

        Color glowColor = _spiritCharged ? _element : new Color(Palette.Ink, 0.65f);

        if (_spiritCharged)
        {
            DrawLine(Vector2.Zero, new Vector2(length, 0f),
                new Color(glowColor, 0.14f + 0.12f * _chargeRatio), _width + 8f, true);
        }

        // 竹棍本体
        DrawLine(Vector2.Zero, new Vector2(length, 0f), new Color("#6F5A3C"), 5.2f, true);
        DrawLine(new Vector2(0f, -1.4f), new Vector2(length, -1.4f),
            new Color(1f, 1f, 1f, 0.22f), 1.2f, true);

        // 竹节
        for (float x = 40f; x < length; x += 40f)
        {
            DrawLine(new Vector2(x, -2.8f), new Vector2(x, 2.8f), Palette.Ink, 1.5f, true);
        }

        // 端头包铜与灵光
        DrawColoredPolygon(new[]
        {
            new Vector2(length, -3.6f), new Vector2(length + 9f, 0f), new Vector2(length, 3.6f),
        }, _spiritCharged ? glowColor : new Color("#8A6B45"));
        DrawCircle(new Vector2(length + 6f, 0f), 2f + _chargeRatio * 1.6f,
            new Color(glowColor, 0.85f));
    }

    private void OnBodyEntered(Node2D body)
    {
        if (!IsInstanceValid(body)) return;
        if (body is not Enemy enemy) return;
        if (_hitEnemies.Contains(enemy)) return;

        _hitEnemies.Add(enemy);

        Color hitElement = _spiritCharged ? _element : Palette.Ink;
        WeaponConfig? effectWeapon = _spiritCharged ? _weapon : null;
        enemy.TakeDamage(_damage, _forward, _chargeRatio, _crit, hitElement,
            effectWeapon, _damageScale);
    }
}
