using Godot;

namespace InkArcher;

/// <summary>空手打出的墨色气浪：向前推进，命中一名敌人后消散。</summary>
public partial class Shockwave : Area2D
{
    private Vector2 _velocity;
    private Vector2 _forward = Vector2.Right;
    private float _damage;
    private float _chargeRatio;
    private Color _element = Palette.Ink;
    private bool _crit;
    private float _life = 0.6f;
    private float _age;
    private bool _dead;

    public void Setup(float damage, Vector2 direction, float speed, float range, float chargeRatio,
        Color elementTint, bool crit)
    {
        _forward = direction.LengthSquared() > 0.001f ? direction.Normalized() : Vector2.Right;
        _velocity = _forward * Mathf.Max(1f, speed);
        _damage = damage;
        _life = Mathf.Max(0.1f, range / Mathf.Max(1f, speed));
        _chargeRatio = Mathf.Clamp(chargeRatio, 0f, 1f);
        _element = elementTint;
        _crit = crit;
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
            Shape = new CircleShape2D { Radius = 24f + 10f * _chargeRatio },
            Position = new Vector2(8f, 0f),
        });

        BodyEntered += OnBodyEntered;
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _age += dt;
        if (_age >= _life)
        {
            QueueFree();
            return;
        }

        Position += _velocity * dt;
        QueueRedraw();
    }

    public override void _Draw()
    {
        float t = Mathf.Clamp(_age / _life, 0f, 1f);
        float fade = 1f - t;
        float radius = 15f + t * (34f + 22f * _chargeRatio);
        float span = 0.95f + 0.25f * _chargeRatio;

        // 层层推进的灵根墨弧
        for (int i = 0; i < 3; i++)
        {
            float r = radius - i * 6f;
            if (r <= 2f) continue;
            float alpha = fade * (0.55f - i * 0.14f);
            DrawArc(new Vector2(-6f - t * 10f, 0f), r, -span + i * 0.06f, span - i * 0.06f,
                26, new Color(_element, alpha), 3.2f - i * 0.7f, true);
        }

        // 中心墨团
        DrawCircle(new Vector2(-4f, 0f), 9f * fade + 3f, new Color(Palette.Ink, 0.04f + 0.12f * fade));

        // 飞散灵滴
        for (int i = 0; i < 5; i++)
        {
            float angle = -span + i * (span * 2f / 4f);
            var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            Vector2 point = new Vector2(-10f, 0f) + dir * (radius + 4f);
            DrawCircle(point, 1.8f + (i % 2) * 1.2f, new Color(_element, 0.35f * fade));
        }
    }

    private void OnBodyEntered(Node2D body)
    {
        if (_dead || !IsInstanceValid(body)) return;
        if (body is not Enemy enemy) return;

        _dead = true;
        enemy.TakeDamage(_damage, _forward, _chargeRatio, _crit, _element);
        QueueFree();
    }
}
