using Godot;

namespace InkArcher;

/// <summary>灵力球：随机刷新于战场，靠近自动采集；存在时间与所含灵力成正比。</summary>
public partial class SpiritOrb : Area2D
{
    public Main Game = null!;
    public Player Player = null!;
    public float Value = 15f;
    public float Lifetime = 5f;

    public bool Collected { get; private set; }

    private float _age;
    private float _time;

    public override void _Ready()
    {
        CollisionLayer = 1u << 4;
        CollisionMask = 0u;
        Monitoring = false;
        ZIndex = 7;
        _time = GD.Randf() * Mathf.Tau;
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _age += dt;
        _time += dt;

        if (_age >= Lifetime)
        {
            Expire();
            return;
        }

        if (!Collected && Player != null && Player.Alive &&
            GlobalPosition.DistanceTo(Player.GlobalPosition) <= Game.Config.OrbPickupRadius)
        {
            Collect();
            return;
        }

        QueueRedraw();
    }

    private void Collect()
    {
        if (Collected) return;
        Collected = true;

        Player.AddSpirit(Value);
        InkBurst.Spawn(Game.FxLayer, GlobalPosition, Palette.Jade, 8, 0.7f);
        Game.OnSpiritOrbRemoved(this);
        QueueFree();
    }

    private void Expire()
    {
        if (Collected) return;
        Collected = true;

        InkBurst.Spawn(Game.FxLayer, GlobalPosition, new Color(Palette.Jade, 0.55f), 4, 0.4f);
        Game?.OnSpiritOrbRemoved(this);
        QueueFree();
    }

    public override void _Draw()
    {
        float remain = Mathf.Clamp(1f - _age / Mathf.Max(0.1f, Lifetime), 0f, 1f);
        // 最后 25% 存在时间内淡出提示。
        float fade = Mathf.Clamp(remain / 0.25f, 0f, 1f);
        float pulse = 0.5f + 0.5f * Mathf.Sin(_time * 3.2f);
        Color tint = Palette.Jade;

        float bob = Mathf.Sin(_time * 2.4f) * 2.5f;
        var center = new Vector2(0f, bob);

        DrawEllipse(new Vector2(0f, 14f), 13f, 5f, new Color(0.14f, 0.15f, 0.14f, 0.12f * fade),
            true, -1f, true);

        float radius = 7f + pulse * 1.6f;
        DrawCircle(center, radius + 9f, new Color(tint, 0.07f * fade));
        DrawCircle(center, radius + 4f, new Color(tint, 0.16f * fade));
        DrawCircle(center, radius, new Color(tint, 0.72f * fade));
        DrawCircle(center, radius * 0.46f, new Color(0.95f, 0.98f, 0.94f, 0.85f * fade));

        // 外圈灵息与剩余时间环。
        DrawArc(center, radius + 6f, 0f, Mathf.Tau, 28, new Color(tint, 0.35f * fade), 1.2f, true);
        DrawArc(center, radius + 6f, -Mathf.Pi / 2f,
            -Mathf.Pi / 2f + Mathf.Tau * remain, 28, new Color(tint, 0.8f * fade), 1.6f, true);
    }
}
