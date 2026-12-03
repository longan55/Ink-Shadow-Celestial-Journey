using Godot;

namespace InkArcher;

/// <summary>三种武器的程序化水墨造型，供弹体、人物手持与 HUD 图标复用。</summary>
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
            case "sword":
                DrawSword(canvas, tint, glow);
                break;
            case "dao":
                DrawDao(canvas, tint, glow);
                break;
            default:
                DrawArrow(canvas, tint, glow);
                break;
        }
        canvas.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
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
}
