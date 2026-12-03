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
    private float _lifetime = 1f;
    private float _age;
    private bool _dead;

    private readonly List<Vector2> _trail = new();
    private float _trailTimer;

    public void Setup(WeaponConfig weapon, Vector2 direction, float damage, float chargeRatio)
    {
        _weapon = weapon;
        _velocity = direction.Normalized() * weapon.ProjectileSpeed;
        _damage = damage;
        _chargeRatio = Mathf.Clamp(chargeRatio, 0f, 1f);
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
        // 墨迹拖尾
        if (_trail.Count >= 2)
        {
            var points = new Vector2[_trail.Count];
            var colors = new Color[_trail.Count];
            for (int i = 0; i < _trail.Count; i++)
            {
                points[i] = _trail[i] - GlobalPosition;
                float t = 1f - i / (float)_trail.Count;
                colors[i] = new Color(_weapon.Tint, 0.16f * t * (0.4f + _chargeRatio));
            }
            DrawPolylineColors(points, colors, 6f + 6f * _chargeRatio, true);
        }

        if (_chargeRatio > 0.01f)
        {
            DrawCircle(Vector2.Zero, 9f + 9f * _chargeRatio,
                new Color(_weapon.Tint, 0.07f * _chargeRatio));
        }

        float rotation = _weapon.Id == "arrow" ? _velocity.Angle() : _age * 11f;
        float scale = _weapon.ProjectileScale * (1f + _chargeRatio * 0.15f);
        WeaponVisuals.DrawWeapon(this, Vector2.Zero, rotation, scale, _weapon.Id, _weapon.Tint, _chargeRatio);
    }

    private void OnBodyEntered(Node2D body)
    {
        if (_dead || !IsInstanceValid(body)) return;
        if (body is not Enemy enemy) return;

        _dead = true;
        enemy.TakeDamage(_damage, _velocity.Normalized(), _chargeRatio);
        QueueFree();
    }
}
