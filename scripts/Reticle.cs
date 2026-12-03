using Godot;

namespace InkArcher;

/// <summary>屏幕上的水墨准星，蓄力时收紧并变色。</summary>
public partial class Reticle : Node2D
{
    public Player Player = null!;
    private float _time;

    public override void _Process(double delta)
    {
        _time += (float)delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        bool charging = Player != null && Player.IsCharging;
        float ratio = Player?.ChargeRatio ?? 0f;
        Color color = charging ? Palette.Cinnabar : new Color(Palette.Ink, 0.5f);
        float radius = charging ? 9f + ratio * 4f : 10f;

        DrawArc(Vector2.Zero, radius, 0f, Mathf.Tau, 28, color, 1.6f, true);
        DrawLine(new Vector2(-radius - 5f, 0f), new Vector2(-radius + 2f, 0f), color, 1.6f, true);
        DrawLine(new Vector2(radius - 2f, 0f), new Vector2(radius + 5f, 0f), color, 1.6f, true);
        DrawLine(new Vector2(0f, -radius - 5f), new Vector2(0f, -radius + 2f), color, 1.6f, true);
        DrawLine(new Vector2(0f, radius - 2f), new Vector2(0f, radius + 5f), color, 1.6f, true);
        DrawCircle(Vector2.Zero, 1.4f, color);

        if (charging)
        {
            DrawArc(Vector2.Zero, radius + 4f, -Mathf.Pi / 2f, -Mathf.Pi / 2f + Mathf.Tau * ratio,
                32, new Color(Palette.Cinnabar, 0.6f), 1.4f, true);
        }
    }
}
