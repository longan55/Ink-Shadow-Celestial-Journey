using Godot;

namespace InkArcher;

/// <summary>
/// 开发者调试面板：按 F3 开关，可快速调整修为、境界、天赋与状态。
/// 仅用于开发期数值验证，不影响正式玩法。
/// </summary>
public partial class DevConsole : Control
{
    private readonly Font _font = new SystemFont
    {
        FontNames = new[] { "Microsoft YaHei UI", "Microsoft YaHei", "SimHei", "Noto Sans CJK SC" },
    };

    public Player Player = null!;

    private Control _overlay = null!;
    private Label _info = null!;
    private bool _open;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        _overlay = new Control { MouseFilter = MouseFilterEnum.Ignore, Visible = false };
        _overlay.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_overlay);

        var dim = new ColorRect
        {
            Color = new Color(0.05f, 0.05f, 0.05f, 0.5f),
            MouseFilter = MouseFilterEnum.Stop,
        };
        dim.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _overlay.AddChild(dim);

        var center = new CenterContainer();
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _overlay.AddChild(center);

        var panelStyle = new StyleBoxFlat
        {
            BgColor = new Color(0.94f, 0.91f, 0.84f, 0.97f),
            BorderColor = new Color(Palette.Ink, 0.5f),
            ShadowColor = new Color(0f, 0f, 0f, 0.28f),
            ShadowSize = 18,
        };
        panelStyle.SetCornerRadiusAll(12);
        panelStyle.SetBorderWidthAll(2);

        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride("panel", panelStyle);
        center.AddChild(panel);

        var margin = new MarginContainer();
        margin.AddThemeConstantOverride("margin_left", 44);
        margin.AddThemeConstantOverride("margin_right", 44);
        margin.AddThemeConstantOverride("margin_top", 30);
        margin.AddThemeConstantOverride("margin_bottom", 28);
        panel.AddChild(margin);

        var column = new VBoxContainer();
        column.CustomMinimumSize = new Vector2(360f, 0f);
        column.AddThemeConstantOverride("separation", 12);
        margin.AddChild(column);

        column.AddChild(MakeLabel("修 为 调 试 器", 30, new Color(Palette.Ink, 0.92f)));
        column.AddChild(MakeLabel("F3 · 开关此面板（开发者）", 12, new Color(Palette.Ink, 0.4f)));

        _info = MakeLabel("", 15, new Color(Palette.Cinnabar, 0.85f));
        _info.CustomMinimumSize = new Vector2(0f, 26f);
        column.AddChild(_info);

        column.AddChild(MakeSection("修为"));
        column.AddChild(MakeRow(("修为 -100", () => AdjustExp(-100f)),
            ("修为 +100", () => AdjustExp(100f)),
            ("修为 +1000", () => AdjustExp(1000f))));

        column.AddChild(MakeSection("境界"));
        column.AddChild(MakeRow(("降一阶", () => ShiftStage(-1)),
            ("突破一阶", () => ShiftStage(1)),
            ("回练气一层", () => Player.DevSetStage(0))));

        column.AddChild(MakeSection("其它"));
        column.AddChild(MakeRow(("天赋 -0.05", () => Player.DevAdjustTalent(-0.05f)),
            ("天赋 +0.05", () => Player.DevAdjustTalent(0.05f)),
            ("回满状态", () => Player.DevHealFull())));

        var close = MakeActionButton("关 闭（F3）");
        close.Pressed += Close;
        column.AddChild(close);
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventKey key && key.Pressed && !key.Echo
            && key.PhysicalKeycode == Key.F3)
        {
            if (_open) Close();
            else Open();
            GetViewport().SetInputAsHandled();
        }
    }

    private void Open()
    {
        _open = true;
        _overlay.Visible = true;
        GetTree().Paused = true;
        Input.MouseMode = Input.MouseModeEnum.Visible;
        RefreshInfo();
    }

    private void Close()
    {
        _open = false;
        _overlay.Visible = false;
        GetTree().Paused = false;
        Input.MouseMode = Input.MouseModeEnum.Hidden;
    }

    private void AdjustExp(float delta)
    {
        Player.DevAdjustExp(delta);
        RefreshInfo();
    }

    private void ShiftStage(int delta)
    {
        Player.DevSetStage(Player.Progress.StageIndex + delta);
        RefreshInfo();
    }

    private void RefreshInfo()
    {
        CultivationState p = Player.Progress;
        StageConfig stage = p.Stage(Player.Config);
        bool maxed = p.StageIndex >= Player.Config.Cultivation.Stages.Count - 1;
        string exp = maxed ? "圆满" : $"{p.Exp:0} / {stage.ExpNext:0}";
        _info.Text = $"{stage.Realm} · {stage.Stage}    修为 {exp}    天赋 {p.Talent:0.00}（{p.TalentName}）";
    }

    private Label MakeSection(string text)
    {
        var label = MakeLabel(text, 13, new Color(Palette.Ink, 0.55f));
        label.HorizontalAlignment = HorizontalAlignment.Left;
        return label;
    }

    private HBoxContainer MakeRow(params (string text, System.Action action)[] items)
    {
        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        row.AddThemeConstantOverride("separation", 8);
        foreach (var (text, action) in items)
        {
            Button button = MakeActionButton(text);
            button.CustomMinimumSize = new Vector2(108f, 44f);
            button.AddThemeFontSizeOverride("font_size", 14);
            button.Pressed += () =>
            {
                action();
                RefreshInfo();
            };
            row.AddChild(button);
        }
        return row;
    }

    private Label MakeLabel(string text, int fontSize, Color color)
    {
        var label = new Label
        {
            Text = text,
            HorizontalAlignment = HorizontalAlignment.Center,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        label.AddThemeFontOverride("font", _font);
        label.AddThemeFontSizeOverride("font_size", fontSize);
        label.AddThemeColorOverride("font_color", color);
        return label;
    }

    private Button MakeActionButton(string text)
    {
        var button = new Button
        {
            Text = text,
            CustomMinimumSize = new Vector2(0f, 48f),
        };
        button.AddThemeFontOverride("font", _font);
        button.AddThemeFontSizeOverride("font_size", 16);
        button.AddThemeColorOverride("font_color", new Color(Palette.Ink, 0.9f));
        button.AddThemeColorOverride("font_hover_color", Palette.Cinnabar);
        button.AddThemeColorOverride("font_focus_color", new Color(Palette.Ink, 0.9f));
        button.AddThemeColorOverride("font_pressed_color", Palette.PaperLight);
        button.AddThemeStyleboxOverride("normal", MakeButtonStyle(false));
        button.AddThemeStyleboxOverride("hover", MakeButtonStyle(true));
        button.AddThemeStyleboxOverride("focus", MakeButtonStyle(false));
        button.AddThemeStyleboxOverride("pressed", MakePressedStyle());
        button.AddThemeStyleboxOverride("hover_pressed", MakePressedStyle());
        return button;
    }

    private static StyleBoxFlat MakeButtonStyle(bool hover)
    {
        var style = new StyleBoxFlat
        {
            BgColor = hover
                ? new Color(0.96f, 0.93f, 0.85f, 0.98f)
                : new Color(0.96f, 0.93f, 0.85f, 0.7f),
            BorderColor = hover ? new Color(Palette.Cinnabar, 0.95f) : new Color(Palette.Ink, 0.42f),
            ShadowColor = new Color(Palette.Cinnabar, 0.14f),
            ShadowSize = hover ? 9 : 0,
        };
        style.SetCornerRadiusAll(9);
        style.SetBorderWidthAll(hover ? 3 : 2);
        style.SetContentMarginAll(9);
        return style;
    }

    private static StyleBoxFlat MakePressedStyle()
    {
        var style = new StyleBoxFlat
        {
            BgColor = new Color(Palette.Cinnabar, 0.92f),
            BorderColor = Palette.Cinnabar,
        };
        style.SetCornerRadiusAll(9);
        style.SetBorderWidthAll(2);
        style.SetContentMarginAll(9);
        return style;
    }
}
