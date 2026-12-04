using Godot;

namespace InkArcher;

/// <summary>水墨风界面：境界、气血、灵力、修为、装备、兵器与提示。</summary>
public partial class Hud : Control
{
    public Main Game = null!;
    public Player Player = null!;

    private readonly Font _font = new SystemFont
    {
        FontNames = new[] { "Microsoft YaHei UI", "Microsoft YaHei", "SimHei", "Noto Sans CJK SC" },
    };

    private const float StatusBarWidth = 200f;

    private StyleBoxFlat _panelPaper = null!;
    private StyleBoxFlat _weaponPanel = null!;
    private StyleBoxFlat _weaponPanelActive = null!;
    private StyleBoxFlat _barTrack = null!;
    private StyleBoxFlat _barHp = null!;
    private StyleBoxFlat _barSpirit = null!;
    private StyleBoxFlat _barStamina = null!;
    private StyleBoxFlat _barExp = null!;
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

        _weaponPanel = new StyleBoxFlat
        {
            BgColor = new Color(0.93f, 0.90f, 0.83f, 0.48f),
            BorderColor = new Color(Palette.Ink, 0.26f),
        };
        _weaponPanel.SetCornerRadiusAll(9);
        _weaponPanel.SetBorderWidthAll(1);

        _weaponPanelActive = new StyleBoxFlat
        {
            BgColor = new Color(0.96f, 0.93f, 0.85f, 0.62f),
            BorderColor = new Color(Palette.Cinnabar, 0.68f),
            ShadowColor = new Color(Palette.Cinnabar, 0.10f),
            ShadowSize = 7,
        };
        _weaponPanelActive.SetCornerRadiusAll(9);
        _weaponPanelActive.SetBorderWidthAll(2);

        _barTrack = new StyleBoxFlat { BgColor = new Color(Palette.Ink, 0.16f) };
        _barTrack.SetCornerRadiusAll(5);

        _barHp = new StyleBoxFlat { BgColor = new Color(0.66f, 0.25f, 0.19f, 0.92f) };
        _barHp.SetCornerRadiusAll(5);

        _barSpirit = new StyleBoxFlat { BgColor = new Color(Palette.Jade, 0.9f) };
        _barSpirit.SetCornerRadiusAll(4);

        _barStamina = new StyleBoxFlat { BgColor = new Color(Palette.MovingCharge, 0.88f) };
        _barStamina.SetCornerRadiusAll(4);

        _barExp = new StyleBoxFlat { BgColor = new Color(0.72f, 0.58f, 0.29f, 0.9f) };
        _barExp.SetCornerRadiusAll(4);

        _barCharge = new StyleBoxFlat { BgColor = Palette.Cinnabar };
        _barCharge.SetCornerRadiusAll(4);
    }

    public override void _Draw()
    {
        if (Player == null || Game == null || Player.Progress == null) return;

        DrawCultivation();
        DrawHp();
        DrawSpirit();
        DrawStamina();
        DrawExp();
        DrawStats();
        DrawEquipment();
        DrawKills();
        DrawHeader();
        DrawWeaponCard();
        DrawChargeBar();
        DrawHints();
        DrawDeathOverlay();
    }

    private void DrawCultivation()
    {
        StageConfig stage = Player.Progress.Stage(Game.Config);
        Text($"{stage.Realm} · {stage.Stage}", new Vector2(28f, 36f), 21, new Color(Palette.Ink, 0.9f));
        Text($"境界 {stage.Level}", new Vector2(28f, 56f), 13, new Color(Palette.Cinnabar, 0.8f));

        string rootName = Player.RootAwakened ? Player.Root?.Name ?? "无灵根" : "封印";
        Color rootColor = Player.RootAwakened ? Player.Root?.Color ?? Palette.Ink : new Color(Palette.InkSoft, 0.55f);
        Text($"灵根 · {rootName}", new Vector2(150f, 56f), 13, rootColor);

        Text($"天赋 {Player.Progress.TalentName} ×{Player.Progress.Talent:0.00}",
            new Vector2(300f, 56f), 12, new Color(Palette.Ink, 0.5f));
    }

    private void DrawHp()
    {
        float x = 28f;
        float y = 74f;
        Text("气血", new Vector2(x, y), 13, new Color(Palette.Ink, 0.85f));

        var track = new Rect2(x, y + 9f, StatusBarWidth, 9f);
        DrawStyleBox(_barTrack, track);
        float ratio = Mathf.Clamp(Player.Health / (float)Mathf.Max(1, Player.MaxHealth), 0f, 1f);
        if (ratio > 0f)
        {
            DrawStyleBox(_barHp, new Rect2(track.Position,
                new Vector2(Mathf.Max(3f, StatusBarWidth * ratio), 9f)));
        }

        Text($"{Player.Health} / {Player.MaxHealth}", new Vector2(x + StatusBarWidth + 10f, y + 17f), 11,
            new Color(Palette.Ink, 0.62f));
    }

    private void DrawSpirit()
    {
        float x = 28f;
        float y = 102f;
        Color rootColor = Player.ElementTint;

        Text("灵力", new Vector2(x, y), 12, new Color(Palette.Ink, 0.78f));

        var track = new Rect2(x, y + 8f, StatusBarWidth, 7f);
        DrawStyleBox(_barTrack, track);

        float ratio = Mathf.Clamp(Player.Spirit / Mathf.Max(1f, Player.Stats.MaxSpirit), 0f, 1f);
        if (ratio > 0f)
        {
            _barSpirit.BgColor = new Color(rootColor, 0.88f);
            DrawStyleBox(_barSpirit, new Rect2(track.Position,
                new Vector2(Mathf.Max(3f, StatusBarWidth * ratio), 7f)));
        }

        Text($"{Player.Spirit:0} / {Player.Stats.MaxSpirit:0}",
            new Vector2(x + StatusBarWidth + 10f, y + 16f), 11, new Color(Palette.Ink, 0.58f));
    }

    private void DrawStamina()
    {
        float x = 28f;
        float y = 128f;
        bool exhausted = Player.Stamina <= 0.5f;

        Text("体力", new Vector2(x, y), 12,
            new Color(exhausted ? Palette.Cinnabar : Palette.Ink, 0.78f));

        var track = new Rect2(x, y + 10f, StatusBarWidth, 7f);
        DrawStyleBox(_barTrack, track);

        float ratio = Mathf.Clamp(Player.Stamina / Mathf.Max(1f, Player.MaxStamina), 0f, 1f);
        if (ratio > 0f)
        {
            _barStamina.BgColor = new Color(Palette.MovingCharge, 0.88f);
            DrawStyleBox(_barStamina, new Rect2(track.Position,
                new Vector2(Mathf.Max(3f, StatusBarWidth * ratio), 7f)));
        }

        string value = $"{Player.Stamina:0} / {Player.MaxStamina:0}";
        Text(value, new Vector2(x + StatusBarWidth + 10f, y + 18f), 11, new Color(Palette.Ink, 0.58f));
        if (exhausted)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(_time * 8f);
            Text("力竭", new Vector2(x + StatusBarWidth + 10f, y), 11, new Color(Palette.Cinnabar, pulse));
        }
    }

    private void DrawExp()
    {
        float x = 28f;
        float y = 154f;
        StageConfig stage = Player.Progress.Stage(Game.Config);
        bool maxed = Player.Progress.StageIndex >= Game.Config.Cultivation.Stages.Count - 1;

        Text("修为", new Vector2(x, y), 12, new Color(Palette.Ink, 0.7f));

        var track = new Rect2(x, y + 7f, StatusBarWidth, 5f);
        DrawStyleBox(_barTrack, track);

        float ratio = maxed || stage.ExpNext <= 0f
            ? 1f
            : Mathf.Clamp(Player.Progress.Exp / stage.ExpNext, 0f, 1f);
        DrawStyleBox(_barExp, new Rect2(track.Position,
            new Vector2(Mathf.Max(3f, StatusBarWidth * ratio), 5f)));

        string value = maxed ? "圆满" : $"{Player.Progress.Exp:0} / {stage.ExpNext:0}";
        Text(value, new Vector2(x + StatusBarWidth + 10f, y + 13f), 11, new Color(Palette.Ink, 0.55f));
    }

    private void DrawStats()
    {
        PlayerStats stats = Player.Stats;
        string line1 = $"移速 {stats.MoveSpeedPoints:0}    攻速 {stats.AttackSpeed:0.00}    " +
                       $"暴击 {stats.CritRate * 100f:0}%    暴伤 {1f + stats.CritEffect:0.0}x";
        Text(line1, new Vector2(28f, 184f), 11, new Color(Palette.Ink, 0.5f));

        string line2 = $"伤害 ×{Player.DamageMultiplier:0.00}    减伤 {stats.DamageReduction * 100f:0}%    " +
                       $"灵力回复 {stats.SpiritRegen:0.0}/s";
        Text(line2, new Vector2(28f, 199f), 11, new Color(Palette.Ink, 0.38f));

        if (Player.RootAwakened && Player.Root?.Id == "dark")
        {
            string soul = Player.SoulStacks > 0
                ? $"噬魂 x{Player.SoulStacks}   伤害 +{Player.SoulDamageBonus * 100f:0}% · " +
                  $"移速 +{Player.SoulMoveBonus * 100f:0}%   余 {Player.SoulTimeLeft:0.0}s"
                : "噬魂 未积 · 击杀敌人可吸取精魄";
            Text(soul, new Vector2(28f, 214f), 11,
                new Color(Player.Root.Color, Player.SoulStacks > 0 ? 0.9f : 0.55f));
        }
    }

    private void DrawEquipment()
    {
        float x = 28f;
        float y = 238f;
        Text("装备", new Vector2(x, y), 12, new Color(Palette.Ink, 0.62f));

        y += 15f;
        foreach (EquipmentSlot slot in new[]
                 {
                     EquipmentSlot.Armor, EquipmentSlot.Legs, EquipmentSlot.Boots,
                     EquipmentSlot.Gloves, EquipmentSlot.Pouch,
                 })
        {
            EquippedItem? item = Player.Progress.Loadout.Get(slot);
            string value = item == null
                ? "—"
                : $"{item.Config.Name} · {item.QualityName}";
            Color color = item == null
                ? new Color(Palette.Ink, 0.28f)
                : item.QualityColor;
            Text($"{EquipmentText.SlotName(slot)}  {value}", new Vector2(x, y), 11, color);
            y += 15f;
        }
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

    private void DrawWeaponCard()
    {
        const float width = 300f;
        const float height = 82f;
        float x = Size.X - width - 24f;
        float y = Size.Y - height - 24f;
        var rect = new Rect2(x, y, width, height);

        WeaponConfig? weapon = Player.CurrentWeapon;
        DrawStyleBox(weapon != null ? _weaponPanelActive : _weaponPanel, rect);

        if (weapon != null)
        {
            WeaponVisuals.DrawWeapon(this, rect.Position + new Vector2(35f, height * 0.5f - 2f),
                -0.5f, 0.72f, weapon.Category, weapon.Tint, 0f);
            Text(weapon.Name, new Vector2(x + 72f, y + 29f), 16, new Color(Palette.Ink, 0.9f));
            Text(weapon.Description, new Vector2(x + 72f, y + 51f), 10, new Color(Palette.Ink, 0.58f));
            string tag = string.IsNullOrEmpty(weapon.EffectName) ? "兵器" : weapon.EffectName;
            Text(tag, new Vector2(x + width - 82f, y + 20f), 10, new Color(Palette.Cinnabar, 0.82f),
                HorizontalAlignment.Right, 70f);

            string costText = Player.Progress.IsQiRefining(Game.Config)
                ? "练气 · 无灵力效果"
                : $"耗灵 {Player.AttackSpiritCost:0.0} / {weapon.SpiritCostPct * 100f:0.#}%";
            Color costColor = Player.Progress.IsQiRefining(Game.Config)
                ? new Color(Palette.Ink, 0.42f)
                : new Color(Palette.Jade, 0.85f);
            Text(costText, new Vector2(x + 72f, y + 70f), 9, costColor,
                HorizontalAlignment.Right, width - 84f);
        }
        else
        {
            var icon = new Vector2(x + 35f, y + height * 0.5f);
            for (int i = 0; i < 3; i++)
            {
                DrawArc(icon, 8f + i * 7f, -1.1f, 1.1f, 20,
                    new Color(Palette.Ink, 0.55f - i * 0.13f), 2.4f - i * 0.5f, true);
            }
            Text("空手", new Vector2(x + 72f, y + 31f), 16, new Color(Palette.Ink, 0.9f));
            Text("徒手 · 气浪冲击", new Vector2(x + 72f, y + 54f), 11, new Color(Palette.Ink, 0.58f));
            Text("待拾取", new Vector2(x + width - 82f, y + 20f), 10, new Color(Palette.Cinnabar, 0.82f),
                HorizontalAlignment.Right, 70f);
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
            "右键 · 移动（耗体力）",
            "左键 · 攻击 / 蓄力（耗体力 · 灵力）",
            "E · 拾取 / 更换兵器",
            "灵力球 · 靠近自动采集",
        };

        float y = Size.Y - 118f;
        foreach (string line in lines)
        {
            Text(line, new Vector2(28f, y), 13, new Color(Palette.Ink, 0.45f));
            y += 19f;
        }
    }

    private void DrawDeathOverlay()
    {
        if (Player.Health > 0) return;

        DrawRect(new Rect2(Vector2.Zero, Size), new Color(0.07f, 0.07f, 0.06f, 0.34f));
        Text("道 心 破 碎", new Vector2(0f, Size.Y * 0.42f), 46, new Color(Palette.Cinnabar, 0.95f),
            HorizontalAlignment.Center, Size.X);
        Text("修为清零 · 重回练气一层 · 装备保留",
            new Vector2(0f, Size.Y * 0.42f + 40f), 18,
            new Color(Palette.PaperLight, 0.9f), HorizontalAlignment.Center, Size.X);
        Text("正在重整旗鼓……", new Vector2(0f, Size.Y * 0.42f + 70f), 15,
            new Color(Palette.PaperLight, 0.7f), HorizontalAlignment.Center, Size.X);
    }

    private void Text(string content, Vector2 position, int fontSize, Color color,
        HorizontalAlignment alignment = HorizontalAlignment.Left, float width = -1f)
    {
        DrawString(_font, position, content, alignment, width, fontSize, color);
    }
}
