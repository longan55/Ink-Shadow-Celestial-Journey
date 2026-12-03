using System.Collections.Generic;
using Godot;

namespace InkArcher;

/// <summary>程序化绘制的水墨地图：远山、云雾、水潭、石径、草丛、墨点与竹影。</summary>
public partial class InkMap : Node2D
{
    public Vector2 MapSize = new(2600f, 1800f);

    private readonly RandomNumberGenerator _rng = new();
    private static readonly Color InkColor = new(0.16f, 0.18f, 0.18f);

    public override void _Ready()
    {
        QueueRedraw();
    }

    public override void _Draw()
    {
        _rng.Seed = 20261203;
        float w = MapSize.X;
        float h = MapSize.Y;

        // 兜底纸色（背景 shader 之下）
        DrawRect(new Rect2(0f, 0f, w, h), Palette.Paper);

        DrawMountains(w);
        DrawClouds(w, h);
        DrawWater(w, h);
        DrawStonePath(w, h);
        DrawGrass(w, h);
        DrawSplatters(w, h);
        DrawBamboo(new Vector2(w * 0.10f, h * 0.30f), 4, 330f);
        DrawBamboo(new Vector2(w * 0.92f, h * 0.72f), 3, 290f);
        DrawBamboo(new Vector2(w * 0.17f, h * 0.79f), 3, 240f);
        DrawBamboo(new Vector2(w * 0.79f, h * 0.24f), 2, 210f);
        DrawBirds(w);
        DrawSeal(w, h);
    }

    private void DrawMountains(float w)
    {
        for (int layer = 0; layer < 3; layer++)
        {
            float baseY = 120f + layer * 92f;
            var ridge = new List<Vector2>();
            for (float x = -140f; x <= w + 140f; x += 38f)
            {
                float y = baseY
                          + Mathf.Sin(x * 0.0031f + layer * 2.1f) * 46f
                          + Mathf.Sin(x * 0.011f + layer * 1.3f) * 15f;
                if (layer == 0) y += Mathf.Sin(x * 0.0014f) * 62f;
                ridge.Add(new Vector2(x, y));
            }

            var polygon = new List<Vector2>(ridge)
            {
                new(w + 140f, baseY + 460f),
                new(-140f, baseY + 460f),
            };

            var colors = new List<Color>();
            float topAlpha = 0.05f + layer * 0.022f;
            foreach (var _ in ridge) colors.Add(new Color(InkColor, topAlpha));
            colors.Add(new Color(InkColor, 0f));
            colors.Add(new Color(InkColor, 0f));

            DrawPolygon(polygon.ToArray(), colors.ToArray());
            DrawPolyline(ridge.ToArray(), new Color(InkColor, 0.22f + layer * 0.10f), 2f + layer * 0.7f, true);
        }
    }

    private void DrawClouds(float w, float h)
    {
        for (int i = 0; i < 16; i++)
        {
            var center = new Vector2(_rng.RandfRange(0f, w), _rng.RandfRange(h * 0.12f, h * 0.42f));
            float major = _rng.RandfRange(170f, 470f);
            float minor = _rng.RandfRange(28f, 78f);
            DrawEllipse(center, major, minor, new Color(InkColor, _rng.RandfRange(0.018f, 0.045f)), true, -1f, true);
        }
    }

    private void DrawWater(float w, float h)
    {
        var pond = new Vector2(w * 0.67f, h * 0.61f);
        DrawEllipse(pond, 360f, 205f, new Color(0.32f, 0.44f, 0.45f, 0.10f), true, -1f, true);
        DrawEllipse(pond + new Vector2(18f, -6f), 318f, 172f, new Color(0.28f, 0.40f, 0.41f, 0.07f), true, -1f, true);

        for (int i = 1; i <= 4; i++)
        {
            DrawEllipse(pond + new Vector2(i * 6f, i * 2f), 90f + i * 52f, 44f + i * 30f,
                new Color(0.30f, 0.40f, 0.42f, 0.12f - i * 0.015f), false, 1.2f, true);
        }

        // 荷叶
        for (int i = 0; i < 4; i++)
        {
            var leaf = pond + new Vector2(_rng.RandfRange(-180f, 180f), _rng.RandfRange(-90f, 90f));
            float r = _rng.RandfRange(16f, 30f);
            DrawEllipse(leaf, r, r * 0.72f, new Color(0.20f, 0.30f, 0.22f, 0.25f), true, -1f, true);
            DrawLine(leaf, leaf + new Vector2(r * 0.8f, 1.5f), new Color(0.16f, 0.24f, 0.18f, 0.30f), 1.2f, true);
        }
    }

    private void DrawStonePath(float w, float h)
    {
        var points = new List<Vector2>();
        for (int i = 0; i <= 18; i++)
        {
            float t = i / 18f;
            float x = Mathf.Lerp(w * 0.05f, w * 0.95f, t);
            float y = h * 0.90f
                      - Mathf.Sin(t * Mathf.Pi * 1.25f) * h * 0.30f
                      + Mathf.Sin(t * 7f) * 16f;
            points.Add(new Vector2(x, y));
        }

        DrawPolyline(points.ToArray(), new Color(0.71f, 0.67f, 0.57f, 0.28f), 44f, true);
        DrawPolyline(points.ToArray(), new Color(0.87f, 0.83f, 0.73f, 0.45f), 30f, true);

        // 石径上的碎石
        for (int i = 2; i < points.Count - 2; i += 2)
        {
            Vector2 p = points[i];
            int stones = _rng.RandiRange(2, 4);
            for (int s = 0; s < stones; s++)
            {
                Vector2 o = new(_rng.RandfRange(-13f, 13f), _rng.RandfRange(-9f, 9f));
                float r = _rng.RandfRange(1.2f, 3.2f);
                DrawEllipse(p + o, r, r * 0.7f, new Color(InkColor, 0.14f), true, -1f, true);
            }
        }
    }

    private void DrawGrass(float w, float h)
    {
        for (int i = 0; i < 340; i++)
        {
            var p = new Vector2(_rng.RandfRange(0f, w), _rng.RandfRange(0f, h));
            float lean = _rng.RandfRange(-0.45f, 0.45f);
            var color = new Color(InkColor, _rng.RandfRange(0.07f, 0.20f));
            for (int b = 0; b < 3; b++)
            {
                float angle = -Mathf.Pi / 2f + lean + (b - 1) * 0.34f;
                var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                float len = _rng.RandfRange(4f, 10f);
                DrawLine(p, p + dir * len, color, 1.1f, true);
            }
        }
    }

    private void DrawSplatters(float w, float h)
    {
        for (int i = 0; i < 22; i++)
        {
            var center = new Vector2(_rng.RandfRange(0f, w), _rng.RandfRange(0f, h));
            int blobs = _rng.RandiRange(2, 6);
            for (int b = 0; b < blobs; b++)
            {
                var offset = new Vector2(_rng.RandfRange(-20f, 20f), _rng.RandfRange(-13f, 13f));
                float radius = _rng.RandfRange(3f, 15f);
                DrawCircle(center + offset, radius, new Color(InkColor, _rng.RandfRange(0.010f, 0.030f)));
            }
        }
    }

    private void DrawBamboo(Vector2 basePos, int stalks, float height)
    {
        for (int s = 0; s < stalks; s++)
        {
            float offsetX = _rng.RandfRange(-48f, 48f);
            float lean = _rng.RandfRange(-0.10f, 0.10f);
            var bottom = basePos + new Vector2(offsetX, 0f);
            float stalkHeight = height * _rng.RandfRange(0.75f, 1.15f);
            int segments = Mathf.Max(3, (int)(stalkHeight / 66f));

            Vector2 previous = bottom;
            for (int i = 1; i <= segments; i++)
            {
                float t = i / (float)segments;
                var point = bottom + new Vector2(lean * stalkHeight * t * t, -stalkHeight * t);
                DrawLine(previous, point, new Color(0.16f, 0.19f, 0.15f, 0.60f), 4.4f, true);
                DrawLine(point + new Vector2(-3.5f, 0f), point + new Vector2(3.5f, 0f),
                    new Color(0.11f, 0.13f, 0.11f, 0.65f), 1.7f, true);
                previous = point;
            }

            for (int l = 0; l < 5; l++)
            {
                var anchor = previous + new Vector2(_rng.RandfRange(-34f, 34f), _rng.RandfRange(-24f, 30f));
                float angle = _rng.RandfRange(-2.6f, -0.5f);
                float length = _rng.RandfRange(26f, 52f);
                var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                var side = new Vector2(Mathf.Cos(angle + 0.14f), Mathf.Sin(angle + 0.14f));
                DrawColoredPolygon(new[]
                {
                    anchor,
                    anchor + dir * length,
                    anchor + side * (length * 0.55f),
                }, new Color(0.17f, 0.22f, 0.16f, 0.32f));
            }
        }
    }

    private void DrawBirds(float w)
    {
        for (int i = 0; i < 3; i++)
        {
            var c = new Vector2(w * 0.42f + i * 54f, 118f + i * 24f);
            DrawPolyline(new[]
            {
                c + new Vector2(-12f, 3f), c + new Vector2(-5f, -4f), c + new Vector2(0f, 2f),
                c + new Vector2(5f, -4f), c + new Vector2(12f, 3f),
            }, new Color(InkColor, 0.42f), 1.4f, true);
        }
    }

    private void DrawSeal(float w, float h)
    {
        var origin = new Vector2(w - 132f, h - 132f);
        DrawRect(new Rect2(origin, new Vector2(56f, 56f)), new Color(Palette.Cinnabar, 0.42f));
        DrawRect(new Rect2(origin + new Vector2(6f, 6f), new Vector2(44f, 44f)),
            new Color(Palette.Paper, 0.55f), false, 2f, true);
        DrawLine(origin + new Vector2(16f, 20f), origin + new Vector2(40f, 20f), new Color(Palette.Paper, 0.6f), 2.4f, true);
        DrawLine(origin + new Vector2(16f, 30f), origin + new Vector2(40f, 30f), new Color(Palette.Paper, 0.6f), 2.4f, true);
        DrawLine(origin + new Vector2(28f, 14f), origin + new Vector2(28f, 42f), new Color(Palette.Paper, 0.6f), 2.4f, true);
    }
}
