using Godot;

namespace InkArcher;

/// <summary>天然灵力球：随机刷新、随时间消散，靠近自动采集。</summary>
public partial class SpiritOrb : Node2D
{
    public Main Game = null!;
    public float Value = 5f;
    public float Lifetime = 18f;
    public Color Tint = Palette.Jade;

    private float _time;
    private bool _collected;

    public void Setup(Main game, float value, float lifetime, Color tint)
    {
        Game = game;
        Value = Mathf.Max(0.5f, value);
        Lifetime = Mathf.Max(2f, lifetime);
        Tint = tint;
        ZIndex = 6;
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        _time += dt;

        if (_collected) return;

        if (Game.Player != null && Game.Player.Alive
            && GlobalPosition.DistanceTo(Game.Player.GlobalPosition) < 28f)
        {
            Collect();
            return;
        }

        if (_time >= Lifetime)
        {
            Game.OnOrbRemoved(this);
            QueueFree();
            return;
        }

        QueueRedraw();
    }

    private void Collect()
    {
        _collected = true;
        Game.Player.GainSpirit(Value, false);
        FloatingText.Spawn(Game.FxLayer, GlobalPosition + new Vector2(0f, -26f),
            $"+{Mathf.RoundToInt(Value)} 灵", new Color(Tint, 0.95f), 16);
        InkBurst.Spawn(Game.FxLayer, GlobalPosition, Tint, 7, 0.8f);
        Game.OnOrbRemoved(this);
        QueueFree();
    }

    public override void _Draw()
    {
        float bob = Mathf.Sin(_time * 2.4f) * 3f;
        float pulse = 0.5f + 0.5f * Mathf.Sin(_time * 4f);

        float fade = 1f;
        float remaining = Lifetime - _time;
        if (remaining < 3f) fade = Mathf.Clamp(remaining / 3f, 0f, 1f);

        var center = new Vector2(0f, bob);
        DrawCircle(center, 15f + pulse * 2f, new Color(Tint, 0.08f * fade));
        DrawCircle(center, 10f, new Color(Tint, 0.16f * fade));
        DrawCircle(center, 5f + pulse * 1.2f, new Color(Tint.Lightened(0.25f), 0.75f * fade));
        DrawCircle(center, 2.2f, new Color(1f, 1f, 1f, 0.8f * fade));
        DrawArc(center, 13f, 0f, Mathf.Tau, 26, new Color(Tint, 0.4f * fade), 1.4f, true);

        for (int i = 0; i < 3; i++)
        {
            float angle = _time * 2.2f + i * Mathf.Tau / 3f;
            Vector2 point = center + new Vector2(Mathf.Cos(angle) * 17f, Mathf.Sin(angle) * 8f);
            DrawCircle(point, 1.6f, new Color(Tint, 0.55f * fade));
        }
    }
}
