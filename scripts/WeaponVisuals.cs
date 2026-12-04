using Godot;

namespace InkArcher;

/// <summary>五种兵器的程序化水墨造型，供拾取物、人物手持与 HUD 图标复用。</summary>
public static class WeaponVisuals
{
    /// <summary>在指定位置以指定朝向绘制武器（本地坐标朝 +X）。</summary>
    public static void DrawWeapon(CanvasItem canvas, Vector2 origin, float rotation, float scale,
        string id, Color tint, float glow = 0f)
    {
        if (scale <= 0.001f) return;
        canvas.DrawSetTransform(origin, rotation, new Vector2(scale, scale));
        switch (id)
        {
            case "bow":
                DrawBow(canvas, tint, glow);
                break;
            case "sword":
                DrawSword(canvas, tint, glow);
                break;
            case "dao":
                DrawDao(canvas, tint, glow);
                break;
            case "hammer":
                DrawHammer(canvas, tint, glow);
                break;
            case "staff":
                DrawStaff(canvas, tint, glow);
                break;
            default:
                DrawBow(canvas, tint, glow);
                break;
        }
        canvas.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
    }

    /// <summary>飞行中的箭矢：供箭类虚影弹体使用。</summary>
    public static void DrawArrowProjectile(CanvasItem canvas, Color tint, float glow)
    {
        DrawArrow(canvas, tint, glow);
    }

    /// <summary>弓：手持时保持弓形，弦随蓄力向后拉。</summary>
    private static void DrawBow(CanvasItem canvas, Color tint, float glow)
    {
        float pull = -6f - 10f * Mathf.Clamp(glow, 0f, 1f);

        if (glow > 0.01f)
        {
            canvas.DrawArc(new Vector2(5f, 0f), 33f, -1.12f, 1.12f, 24,
                new Color(tint, 0.12f + 0.16f * glow), 9f, true);
        }

        // 上下弓臂
        Vector2[] upper = { new(0f, -2f), new(7f, -12f), new(11f, -22f), new(9f, -28f) };
        Vector2[] lower = { new(0f, 2f), new(7f, 12f), new(11f, 22f), new(9f, 28f) };
        canvas.DrawPolyline(upper, new Color("#6F5A3C"), 3.6f, true);
        canvas.DrawPolyline(lower, new Color("#6F5A3C"), 3.6f, true);
        canvas.DrawPolyline(upper, new Color(tint, 0.85f), 1.8f, true);
        canvas.DrawPolyline(lower, new Color(tint, 0.85f), 1.8f, true);

        // 弓梢包铜
        canvas.DrawCircle(new Vector2(9f, -28f), 2.2f, tint);
        canvas.DrawCircle(new Vector2(9f, 28f), 2.2f, tint);

        // 弓弦
        Color stringColor = new Color(Palette.Ink, 0.8f);
        canvas.DrawLine(new Vector2(9f, -28f), new Vector2(pull, 0f), stringColor, 1.2f, true);
        canvas.DrawLine(new Vector2(pull, 0f), new Vector2(9f, 28f), stringColor, 1.2f, true);

        // 握把
        canvas.DrawLine(new Vector2(-1f, -6f), new Vector2(-1f, 6f), Palette.Wood, 3.6f, true);
        canvas.DrawCircle(new Vector2(0f, 0f), 2.2f, tint);
        canvas.DrawLine(new Vector2(-14f, 0f), new Vector2(-4f, 0f),
            new Color(Palette.Cinnabar, 0.85f), 1.6f, true);

        // 蓄力时搭上的箭
        if (glow > 0.45f)
        {
            canvas.DrawLine(new Vector2(pull, 0f), new Vector2(24f, 0f), Palette.Ink, 2.2f, true);
            canvas.DrawColoredPolygon(new[]
            {
                new Vector2(23f, -4f), new Vector2(33f, 0f), new Vector2(23f, 4f),
            }, new Color(tint, 0.95f));
        }
    }

    private static void DrawArrow(CanvasItem canvas, Color tint, float glow)
    {
        if (glow > 0.01f)
        {
            canvas.DrawLine(new Vector2(-20f, 0f), new Vector2(26f, 0f), new Color(tint, 0.18f * glow), 11f, true);
        }

        // 箭杆
        canvas.DrawLine(new Vector2(-18f, 0f), new Vector2(13f, 0f), Palette.Ink, 2.4f, true);
        // 箭头
        canvas.DrawColoredPolygon(new[]
        {
            new Vector2(12f, -5f), new Vector2(25f, 0f), new Vector2(12f, 5f),
        }, Palette.Ink);
        // 尾羽
        canvas.DrawColoredPolygon(new[]
        {
            new Vector2(-18f, 0f), new Vector2(-9f, -7f), new Vector2(-6f, -2f),
        }, new Color(Palette.Ink, 0.75f));
        canvas.DrawColoredPolygon(new[]
        {
            new Vector2(-18f, 0f), new Vector2(-9f, 7f), new Vector2(-6f, 2f),
        }, new Color(Palette.Ink, 0.75f));
        // 缠丝
        canvas.DrawLine(new Vector2(-9f, 0f), new Vector2(-6f, 0f), tint, 2f, true);
    }

    private static void DrawSword(CanvasItem canvas, Color tint, float glow)
    {
        Vector2[] blade =
        {
            new(-3f, -3.4f), new(29f, -2.8f), new(40f, 0f), new(29f, 2.8f), new(-3f, 3.4f),
        };

        if (glow > 0.01f)
        {
            canvas.DrawColoredPolygon(blade, new Color(tint, 0.16f * glow));
            canvas.DrawLine(new Vector2(0f, 0f), new Vector2(44f, 0f), new Color(tint, 0.22f * glow), 10f, true);
        }

        canvas.DrawColoredPolygon(blade, Palette.Steel);
        canvas.DrawLine(new Vector2(0f, -2.1f), new Vector2(31f, -1.5f), new Color(1f, 1f, 1f, 0.5f), 1f, true);
        canvas.DrawPolyline(new[]
        {
            blade[0], blade[1], blade[2], blade[3], blade[4], blade[0],
        }, Palette.Ink, 1.3f, true);

        // 护手与剑柄
        canvas.DrawLine(new Vector2(-4f, -7f), new Vector2(-4f, 7f), Palette.Ink, 3f, true);
        canvas.DrawLine(new Vector2(-4f, 0f), new Vector2(-16f, 0f), Palette.Wood, 3.4f, true);
        canvas.DrawCircle(new Vector2(-17f, 0f), 2.6f, tint);
    }

    private static void DrawDao(CanvasItem canvas, Color tint, float glow)
    {
        Vector2[] blade =
        {
            new(0f, -3.6f), new(14f, -8.2f), new(28f, -7f), new(39f, -1.4f),
            new(38f, 4.2f), new(26f, 8.2f), new(12f, 7f), new(0f, 3.6f),
        };

        if (glow > 0.01f)
        {
            canvas.DrawColoredPolygon(blade, new Color(tint, 0.17f * glow));
            canvas.DrawLine(new Vector2(0f, 0f), new Vector2(42f, 0f), new Color(tint, 0.2f * glow), 11f, true);
        }

        canvas.DrawColoredPolygon(blade, new Color("#AEBCB9"));
        canvas.DrawPolyline(new[]
        {
            blade[0], blade[1], blade[2], blade[3], blade[4], blade[5], blade[6], blade[7], blade[0],
        }, Palette.Ink, 1.3f, true);
        // 刀背厚线
        canvas.DrawPolyline(new[]
        {
            new Vector2(1f, -3f), new Vector2(15f, -7f), new Vector2(28f, -6f), new Vector2(37f, -1f),
        }, new Color(Palette.Ink, 0.85f), 2.4f, true);

        // 刀柄、护手与刀穗
        canvas.DrawLine(new Vector2(0f, 0f), new Vector2(-15f, 0f), Palette.Wood, 3.8f, true);
        canvas.DrawLine(new Vector2(-1f, -5f), new Vector2(-1f, 5f), Palette.Ink, 2.6f, true);
        canvas.DrawLine(new Vector2(-14f, 0f), new Vector2(-16f, 7f), new Color(Palette.Cinnabar, 0.9f), 1.6f, true);
        canvas.DrawCircle(new Vector2(-16.5f, 8f), 2.1f, Palette.Cinnabar);
    }

    private static void DrawHammer(CanvasItem canvas, Color tint, float glow)
    {
        Vector2[] head =
        {
            new(12f, -13f), new(34f, -11f), new(39f, 0f), new(34f, 11f), new(12f, 13f),
        };

        if (glow > 0.01f)
        {
            canvas.DrawLine(new Vector2(-20f, 0f), new Vector2(28f, 0f), new Color(tint, 0.18f * glow), 18f, true);
            canvas.DrawColoredPolygon(head, new Color(tint, 0.2f * glow));
        }

        // 木柄与缠绳
        canvas.DrawLine(new Vector2(-21f, 0f), new Vector2(16f, 0f), Palette.Wood, 5f, true);
        for (int i = 0; i < 3; i++)
        {
            float x = -18f + i * 6f;
            canvas.DrawLine(new Vector2(x, -2.8f), new Vector2(x, 2.8f), tint, 1.3f, true);
        }

        // 锤头
        canvas.DrawColoredPolygon(head, new Color("#6E6257"));
        canvas.DrawPolyline(new[]
        {
            head[0], head[1], head[2], head[3], head[4], head[0],
        }, Palette.Ink, 1.4f, true);
        canvas.DrawLine(new Vector2(23f, -11.5f), new Vector2(23f, 11.5f), new Color(Palette.Ink, 0.8f), 3f, true);
        canvas.DrawLine(new Vector2(15f, -1f), new Vector2(31f, -1f), new Color(1f, 1f, 1f, 0.28f), 1.2f, true);
        canvas.DrawCircle(new Vector2(-22f, 0f), 2.4f, tint);
    }

    private static void DrawStaff(CanvasItem canvas, Color tint, float glow)
    {
        if (glow > 0.01f)
        {
            canvas.DrawLine(new Vector2(-34f, 0f), new Vector2(34f, 0f), new Color(tint, 0.16f * glow), 13f, true);
        }

        // 竹棍
        canvas.DrawLine(new Vector2(-34f, 0f), new Vector2(34f, 0f), new Color("#6F5A3C"), 4.6f, true);
        canvas.DrawLine(new Vector2(-33f, -1.2f), new Vector2(33f, -1.2f), new Color(1f, 1f, 1f, 0.24f), 1f, true);

        // 竹节
        for (int i = 0; i < 5; i++)
        {
            float x = -26f + i * 13f;
            canvas.DrawLine(new Vector2(x, -2.6f), new Vector2(x, 2.6f), Palette.Ink, 1.6f, true);
        }

        // 两端包铜与流苏
        canvas.DrawColoredPolygon(new[]
        {
            new Vector2(28f, -2.8f), new Vector2(35f, 0f), new Vector2(28f, 2.8f),
        }, tint);
        canvas.DrawColoredPolygon(new[]
        {
            new Vector2(-28f, -2.8f), new Vector2(-35f, 0f), new Vector2(-28f, 2.8f),
        }, tint);
        canvas.DrawLine(new Vector2(31f, 2f), new Vector2(34f, 8f), new Color(Palette.Cinnabar, 0.85f), 1.5f, true);
        canvas.DrawCircle(new Vector2(34.4f, 9f), 1.9f, Palette.Cinnabar);
    }
}
