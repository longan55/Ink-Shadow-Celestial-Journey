using Godot;

namespace InkArcher;

/// <summary>
/// 角色立绘的共享绘制：道袍 / 下衣 / 披风 / 发型 / 头饰 / 鞋履。
/// 游戏内 Player 与大厅 StartMenu 的预览都走这里，保证两处外观一致。
/// 绘制在调用方的局部坐标系中进行（原点位于角色脚下中心），不自行设置变换。
/// </summary>
public static class CharacterArt
{
    /// <summary>绘制角色身体（不含兵器与战斗特效）。</summary>
    /// <param name="c">绘制画布（Player 或预览控件）。</param>
    /// <param name="look">当前外观选择。</param>
    /// <param name="config">全局配置（提供颜色与风格表）。</param>
    /// <param name="loadout">已装备物品，可为空（大厅预览无装备）。</param>
    /// <param name="sway">摆动相位，驱动衣摆与呼吸。</param>
    /// <param name="speed">移动速度，控制衣摆摆动幅度。</param>
    /// <param name="facingRight">朝向，决定眼睛偏移。</param>
    public static void DrawBody(CanvasItem c, AppearanceState look, GameConfig config,
        EquipmentLoadout? loadout, float sway, float speed, bool facingRight)
    {
        AppearanceColorConfig? baseColor = config.Appearance.ColorById(look.ColorId);
        EquippedItem? top = loadout?.Get(EquipmentSlot.Top);
        EquippedItem? bottom = loadout?.Get(EquipmentSlot.Bottom);
        EquippedItem? cloak = loadout?.Get(EquipmentSlot.Cloak);
        EquippedItem? head = loadout?.Get(EquipmentSlot.Head);
        EquippedItem? shoes = loadout?.Get(EquipmentSlot.Shoes);

        Color robeColor = top?.Config.Color ?? baseColor?.Color ?? new Color("#DCD3BE");
        Color lowerColor = bottom?.Config.Color ?? robeColor.Darkened(0.10f);
        string styleId = top?.Config.Style ?? look.StyleId;
        bool female = look.Gender == "女";

        (float shoulder, float hemX, float hemY) = styleId switch
        {
            "tight" => (7.0f, 9.0f, 11f),
            "robe" => (8.6f, 12.6f, 16f),
            "scholar" => (8.2f, 11.6f, 15f),
            "martial" => (7.8f, 10.4f, 12f),
            "cloud" => (8.2f, 12.0f, 15f),
            _ => (8.0f, 11.5f, 14f),
        };
        if (female) shoulder -= 0.9f;

        float skirt = Mathf.Sin(sway * 7f) * (speed > 12f ? 1.7f : 0f);

        // 披风画在身体之后。
        if (cloak != null)
        {
            Color cloakColor = cloak.Config.Color;
            Vector2[] cape =
            {
                new(-shoulder - 1f, -8f), new(shoulder + 1f, -8f),
                new(shoulder + 5f, hemY - 1f), new(0f, hemY + 4f),
                new(-shoulder - 5f, hemY - 1f),
            };
            c.DrawColoredPolygon(cape, new Color(cloakColor, 0.92f));
            c.DrawPolyline(new[]
            {
                cape[0], cape[1], cape[2], cape[3], cape[4], cape[0],
            }, new Color(Palette.Ink, 0.7f), 1.5f, true);
        }

        // 道袍 / 劲装轮廓
        Vector2[] robe =
        {
            new(-shoulder, -10f), new(shoulder, -10f), new(hemX + skirt, 8f),
            new(hemX - 2f, hemY), new(-hemX + 2f, hemY), new(-hemX + skirt, 8f),
        };
        c.DrawColoredPolygon(robe, robeColor);

        // 下衣覆盖下半身。
        if (bottom != null)
        {
            Vector2[] lower =
            {
                new(-hemX + 1.2f, 3f), new(hemX - 1.2f, 3f),
                new(hemX - 2f, hemY), new(-hemX + 2f, hemY),
            };
            c.DrawColoredPolygon(lower, lowerColor);
        }

        c.DrawPolyline(new[]
        {
            robe[0], robe[1], robe[2], robe[3], robe[4], robe[5], robe[0],
        }, Palette.Ink, 1.7f, true);

        // 腰带与衣襟
        c.DrawLine(new Vector2(-hemX + 1f, 2f), new Vector2(hemX - 1f, 2f),
            new Color(Palette.Cinnabar, 0.9f), 3f, true);
        c.DrawLine(new Vector2(-4f, -7f), new Vector2(0f, 3f), new Color(Palette.Ink, 0.75f), 1.5f, true);
        c.DrawLine(new Vector2(4f, -7f), new Vector2(0f, 3f), new Color(Palette.Ink, 0.75f), 1.5f, true);

        DrawHair(c, look.Hair, head);
        DrawHeadwear(c, head);

        float eyeShift = facingRight ? 1.3f : -1.3f;
        c.DrawCircle(new Vector2(-2f + eyeShift, -16.5f), 0.85f, Palette.Ink);
        c.DrawCircle(new Vector2(2f + eyeShift, -16.5f), 0.85f, Palette.Ink);

        // 鞋子
        Color footColor = shoes?.Config.Color ?? Palette.Ink;
        c.DrawEllipse(new Vector2(-4.5f, 15f), 4.6f, 2.4f, footColor, true, -1f, true);
        c.DrawEllipse(new Vector2(4.5f, 15f), 4.6f, 2.4f, footColor, true, -1f, true);
    }

    /// <summary>六种发型：只改头部轮廓，不引入贴图。</summary>
    private static void DrawHair(CanvasItem c, string hair, EquippedItem? head)
    {
        Color hairColor = new("#2A2C28");
        Color skin = new("#E8CDA8");
        var center = new Vector2(0f, -18f);

        if (hair == "光头")
        {
            c.DrawCircle(center, 8f, skin);
            return;
        }

        c.DrawCircle(center, 8.2f, hairColor);
        c.DrawCircle(new Vector2(0f, -16.8f), 6.1f, skin);

        switch (hair)
        {
            case "长散发":
                c.DrawLine(new Vector2(-6.2f, -20f), new Vector2(-7.2f, -7f), hairColor, 3.2f, true);
                c.DrawLine(new Vector2(6.2f, -20f), new Vector2(7.2f, -7f), hairColor, 3.2f, true);
                break;
            case "长扎发":
                c.DrawCircle(new Vector2(0f, -27f), 3.2f, hairColor);
                c.DrawLine(new Vector2(1.5f, -25f), new Vector2(7f, -6f), hairColor, 3f, true);
                break;
            case "道士发":
                c.DrawCircle(new Vector2(0f, -26.5f), 3.4f, hairColor);
                if (head == null)
                {
                    c.DrawLine(new Vector2(-3f, -25.5f), new Vector2(4f, -27.5f),
                        new Color(Palette.Cinnabar, 0.85f), 1.4f, true);
                }
                break;
            case "短散发":
                c.DrawLine(new Vector2(-6f, -21f), new Vector2(-7.5f, -13f), hairColor, 2.6f, true);
                c.DrawLine(new Vector2(6f, -21f), new Vector2(7.5f, -13f), hairColor, 2.6f, true);
                break;
            case "寸头":
                break;
        }
    }

    /// <summary>头饰：簪或冠，颜色来自装备。</summary>
    private static void DrawHeadwear(CanvasItem c, EquippedItem? head)
    {
        if (head == null) return;
        Color color = head.Config.Color;
        if (head.Config.Style == "pin")
        {
            c.DrawLine(new Vector2(-4f, -25f), new Vector2(5f, -27f), color, 1.8f, true);
            c.DrawCircle(new Vector2(5f, -27f), 1.6f, color);
            return;
        }

        Vector2[] crown =
        {
            new(-5.5f, -24f), new(-3.5f, -28f), new(0f, -25f),
            new(3.5f, -28f), new(5.5f, -24f), new(0f, -23f),
        };
        c.DrawColoredPolygon(crown, color);
        c.DrawPolyline(new[]
        {
            crown[0], crown[1], crown[2], crown[3], crown[4], crown[5], crown[0],
        }, new Color(Palette.Ink, 0.65f), 1.2f, true);
    }
}
