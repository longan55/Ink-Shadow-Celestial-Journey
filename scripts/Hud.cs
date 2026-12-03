using Godot;

namespace InkArcher;

/// <summary>水墨风界面：气血、击杀数、武器栏、蓄力条与提示。</summary>
public partial class Hud : Control
{
    public Main Game = null!;
    public Player Player = null!;
    public GameConfig Config = null!;

    private readonly Font _font = new SystemFont
    {
        FontNames = new[] { "Microsoft YaHei UI", "Microsoft YaHei", "SimHei", "Noto Sans CJK SC" },
    };

    private StyleBoxFlat _panelPaper = null!;
    private StyleBoxFlat _panelActive = null!;
    private StyleBoxFlat _barTrack = null!;
    private StyleBoxFlat _barHp = null!;
    private StyleBoxFlat _barCharge = null!;
    private float _time;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Position = Vector2.Zero;
        Size = GetViewportRect().Size;
        BuildStyles();
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        QueueRedraw();
    }

    private void BuildStyles()
    {
        _panelPaper = new StyleBoxFlat
        {
            BgColor = new Color(0.93f, 0.90f, 0.83f, 0.86f),
            BorderColor = new Color(Palette.Ink, 0.42f),
        };
        _panelPaper.SetCornerRadiusAll(9);
        _panelPaper.SetBorderWidthAll(2);

        _panelActive = new StyleBoxFlat
        {
            BgColor = new Color(0.96f, 0.93f, 0.85f, 0.96f),
            BorderColor = new Color(Palette.Cinnabar, 0.95f),
            ShadowColor = new Color(Palette.Cinnabar, 0.16f),
            ShadowSize = 9,
        };
        _panelActive.SetCornerRadiusAll(9);
        _panelActive.SetBorderWidthAll(3);

        _barTrack = new StyleBoxFlat { BgColor = new Color(Palette.Ink, 0.16f) };
        _barTrack.SetCornerRadiusAll(5);

        _barHp = new StyleBoxFlat { BgColor = new Color(0.66f, 0.25f, 0.19f, 0.92f) };
        _barHp.SetCornerRadiusAll(5);

        _barCharge = new StyleBoxFlat { BgColor = Palette.Cinnabar };
        _barCharge.SetCornerRadiusAll(4);
    }

    public override void _Draw()
    {
        if (Player == null || Config == null || Game == null) return;

        DrawHp();
        DrawKills();
        DrawHeader();
        DrawWeaponSlots();
        DrawChargeBar();
        DrawHints();
        DrawDeathOverlay();
    }

    private void DrawHp()
    {
        float x = 28f;
        float y = 42f;
        Text("气血", new Vector2(x, y), 16, new Color(Palette.Ink, 0.85f));

        var track = new Rect2(x, y + 12f, 250f, 13f);
        DrawStyleBox(_barTrack, track);
        float ratio = Mathf.Clamp(Player.Health / (float)Mathf.Max(1, Player.MaxHealth), 0f, 1f);
        if (ratio > 0f)
        {
            DrawStyleBox(_barHp, new Rect2(track.Position, new Vector2(Mathf.Max(4f, 250f * ratio), 13f)));
        }

        Text($"{Player.Health} / {Player.MaxHealth}", new Vector2(x + 260f, y + 24f), 13,
            new Color(Palette.Ink, 0.62f));
    }

    private void DrawKills()
    {
        Text($"斩妖  {Game.Kills}", new Vector2(Size.X - 270f, 52f), 18,
            new Color(Palette.Ink, 0.72f), HorizontalAlignment.Right, 240f);
    }

    private void DrawHeader()
    {
        Text("墨 影 仙 途", new Vector2(0f, 40f), 17, new Color(Palette.Ink, 0.28f),
            HorizontalAlignment.Center, Size.X);
    }

    private void DrawWeaponSlots()
    {
        int count = Mathf.Min(3, Config.Weapons.Count);
        if (count == 0) return;

        const float slotWidth = 108f;
        const float slotHeight = 78f;
        const float gap = 16f;
        float totalWidth = count * slotWidth + (count - 1) * gap;
        float startX = (Size.X - totalWidth) * 0.5f;
        float y = Size.Y - 112f;

        for (int i = 0; i < count; i++)
        {
            WeaponConfig? weapon = Config.WeaponAt(i);
            if (weapon == null) continue;

            var rect = new Rect2(startX + i * (slotWidth + gap), y, slotWidth, slotHeight);
            bool active = i == Player.WeaponIndex;
            DrawStyleBox(active ? _panelActive : _panelPaper, rect);

            WeaponVisuals.DrawWeapon(this, rect.Position + new Vector2(slotWidth * 0.5f, 30f),
                -0.55f, 0.78f, weapon.Id, weapon.Tint, 0f);

            Text(weapon.Name, new Vector2(rect.Position.X + 6f, rect.End.Y - 11f), 13,
                new Color(Palette.Ink, active ? 0.9f : 0.58f), HorizontalAlignment.Center, slotWidth - 12f);
            Text((i + 1).ToString(), rect.Position + new Vector2(9f, 18f), 12,
                new Color(Palette.Ink, 0.4f));

            if (active)
            {
                DrawRect(new Rect2(rect.Position.X + 24f, rect.End.Y - 6f, slotWidth - 48f, 2f),
                    new Color(Palette.Cinnabar, 0.8f));
            }
        }

        WeaponConfig? current = Player.CurrentWeapon;
        if (current != null)
        {
            Text($"{current.Name} · {current.Description}", new Vector2(0f, Size.Y - 12f), 13,
                new Color(Palette.Ink, 0.5f), HorizontalAlignment.Center, Size.X);
        }
    }

    private void DrawChargeBar()
    {
        if (!Player.IsCharging) return;

        const float barWidth = 330f;
        float x = (Size.X - barWidth) * 0.5f;
        float y = Size.Y - 190f;

        DrawStyleBox(_panelPaper, new Rect2(x - 18f, y - 30f, barWidth + 36f, 62f));

        float ratio = Player.ChargeRatio;
        Color fillColor = Player.ChargeColor;

        Text("蓄力", new Vector2(x, y - 8f), 15, new Color(Palette.Ink, 0.85f));
        Text(Player.ChargeStationary ? "定身" : "移步", new Vector2(x + 48f, y - 8f), 14,
            new Color(Player.ChargeStationary ? Palette.Jade : Palette.MovingCharge, 0.9f));

        string multiplier = $"x{Player.CurrentMultiplier:0.00}";
        Text(multiplier, new Vector2(x + barWidth - 150f, y - 8f), 15, fillColor,
            HorizontalAlignment.Right, 150f);

        DrawStyleBox(_barTrack, new Rect2(x, y, barWidth, 15f));
        _barCharge.BgColor = fillColor;
        DrawStyleBox(_barCharge, new Rect2(x, y, Mathf.Max(3f, barWidth * ratio), 15f));

        if (ratio >= 0.999f)
        {
            float pulse = 0.55f + 0.45f * Mathf.Sin(_time * 9f);
            Text("蓄满", new Vector2(x + barWidth + 8f, y + 13f), 13, new Color(Palette.Cinnabar, pulse));
        }
    }

    private void DrawHints()
    {
        string[] lines =
        {
            "右键 · 移动",
            "左键 · 攻击（长按蓄力）",
            "1 / 2 / 3 · 切换武器",
        };

        float y = Size.Y - 100f;
        foreach (string line in lines)
        {
            Text(line, new Vector2(28f, y), 13, new Color(Palette.Ink, 0.45f));
            y += 20f;
        }
    }

    private void DrawDeathOverlay()
    {
        if (Player.Health > 0) return;

        DrawRect(new Rect2(Vector2.Zero, Size), new Color(0.07f, 0.07f, 0.06f, 0.34f));
        Text("道 心 破 碎", new Vector2(0f, Size.Y * 0.44f), 46, new Color(Palette.Cinnabar, 0.95f),
            HorizontalAlignment.Center, Size.X);
        Text("正在重整旗鼓……", new Vector2(0f, Size.Y * 0.44f + 46f), 18,
            new Color(Palette.PaperLight, 0.9f), HorizontalAlignment.Center, Size.X);
    }

    private void Text(string content, Vector2 position, int fontSize, Color color,
        HorizontalAlignment alignment = HorizontalAlignment.Left, float width = -1f)
    {
        DrawString(_font, position, content, alignment, width, fontSize, color);
    }
}
