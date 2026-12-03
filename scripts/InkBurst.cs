using System.Collections.Generic;
using Godot;

namespace InkArcher;

/// <summary>一次性墨点飞溅特效。</summary>
public partial class InkBurst : Node2D
{
    private struct Particle
    {
        public Vector2 Direction;
        public float Speed;
        public float Size;
        public float Delay;
    }

    private readonly List<Particle> _particles = new();
    private Color _color = Palette.Ink;
    private float _life = 0.55f;
    private float _age;

    public static void Spawn(Node parent, Vector2 position, Color color, int count = 10, float power = 1f)
    {
        var burst = new InkBurst
        {
            Position = position,
            ZIndex = 45,
            _color = color,
            _life = 0.42f + 0.16f * power,
        };

        var rng = new RandomNumberGenerator();
        rng.Randomize();
        for (int i = 0; i < count; i++)
        {
            float angle = rng.RandfRange(0f, Mathf.Tau);
            burst._particles.Add(new Particle
            {
                Direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.82f),
                Speed = rng.RandfRange(40f, 135f) * power,
                Size = rng.RandfRange(1.5f, 4.6f) * (0.8f + 0.28f * power),
                Delay = rng.RandfRange(0f, 0.07f),
            });
        }

        parent.AddChild(burst);
    }

    public override void _Process(double delta)
    {
        _age += (float)delta;
        if (_age >= _life)
        {
            QueueFree();
            return;
        }
        QueueRedraw();
    }

    public override void _Draw()
    {
        foreach (var particle in _particles)
        {
            float localTime = Mathf.Clamp((_age - particle.Delay) / Mathf.Max(0.001f, _life - particle.Delay), 0f, 1f);
            if (localTime <= 0f) continue;

            float ease = 1f - Mathf.Pow(1f - localTime, 2.1f);
            Vector2 position = particle.Direction * (particle.Speed * ease);
            float alpha = (1f - localTime) * 0.85f;
            DrawCircle(position, particle.Size * (1f - 0.45f * localTime), new Color(_color, alpha));
        }
    }
}
