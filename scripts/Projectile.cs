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
    private float _lifetime = 1f;
    private float _age;
    private bool _dead;
    private float _damageScale = 1f;
    private int _hitCount;

    private readonly HashSet<Enemy> _hitEnemies = new();
    private readonly List<Vector2> _trail = new();
    private float _trailTimer;

    public void Setup(WeaponConfig weapon, Vector2 direction, float damage, float chargeRatio,
        Color elementTint, bool crit, float damageScale = 1f)
    {
        _weapon = weapon;
        _velocity = direction.Normalized() * weapon.ProjectileSpeed;
        _damage = damage;
        _chargeRatio = Mathf.Clamp(chargeRatio, 0f, 1f);
        _element = elementTint;
        _crit = crit;
        _damageScale = Mathf.Max(0f, damageScale);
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
        // 灵根属性的墨迹拖尾
        if (_trail.Count >= 2)
        {
            var points = new Vector2[_trail.Count];
            var colors = new Color[_trail.Count];
            for (int i = 0; i < _trail.Count; i++)
            {
                points[i] = _trail[i] - GlobalPosition;
                float t = 1f - i / (float)_trail.Count;
                colors[i] = new Color(_element, 0.18f * t * (0.4f + _chargeRatio));
            }
            DrawPolylineColors(points, colors, 6f + 6f * _chargeRatio, true);
        }

        if (_chargeRatio > 0.01f || _crit)
        {
            float pulse = _crit ? 1.15f : 1f;
            DrawCircle(Vector2.Zero, (9f + 9f * _chargeRatio) * pulse,
                new Color(_element, 0.08f * _chargeRatio + (_crit ? 0.06f : 0f)));
        }

        float rotation = _weapon.Id == "arrow" ? _velocity.Angle() : _age * 11f;
        float scale = _weapon.ProjectileScale * (1f + _chargeRatio * 0.15f + (_crit ? 0.12f : 0f));
        Color weaponTint = _weapon.Tint.Lerp(_element, 0.45f);

        // 剑的穿透：沿飞行方向拖出一道凌厉的寒光。
        if (_weapon.Effect == "pierce")
        {
            Vector2 forward = _velocity.Normalized();
            DrawLine(-forward * 34f, forward * 34f, new Color(_element, 0.35f), 3f, true);
            DrawLine(-forward * 18f, forward * 18f, new Color(1f, 1f, 1f, 0.28f), 1.2f, true);
        }

        WeaponVisuals.DrawWeapon(this, Vector2.Zero, rotation, scale, _weapon.Id, weaponTint, _chargeRatio);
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
        enemy.TakeDamage(_damage * falloff, _velocity.Normalized(), _chargeRatio, _crit,
            _element, _weapon, _damageScale);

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
