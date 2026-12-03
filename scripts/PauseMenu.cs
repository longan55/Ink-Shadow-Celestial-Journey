using Godot;

namespace InkArcher;

/// <summary>游戏中按 Esc 弹出的暂停层：确认是否退出游戏。</summary>
public partial class PauseMenu : Control
{
    private readonly Font _font = new SystemFont
    {
        FontNames = new[] { "Microsoft YaHei UI", "Microsoft YaHei", "SimHei", "Noto Sans CJK SC" },
    };

    private Control _overlay = null!;

    public bool IsOpen { get; private set; }

    public override void _Ready()
    {
        // 暂停时仍需响应 Esc 与按钮点击。
        ProcessMode = ProcessModeEnum.Always;
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        _overlay = new Control { MouseFilter = MouseFilterEnum.Ignore, Visible = false };
        _overlay.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_overlay);

        var dim = new ColorRect
        {
            Color = new Color(0.07f, 0.07f, 0.06f, 0.44f),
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
            ShadowColor = new Color(0f, 0f, 0f, 0.25f),
            ShadowSize = 18,
        };
        panelStyle.SetCornerRadiusAll(12);
        panelStyle.SetBorderWidthAll(2);

        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride("panel", panelStyle);
        center.AddChild(panel);

        var margin = new MarginContainer();
        margin.AddThemeConstantOverride("margin_left", 52);
        margin.AddThemeConstantOverride("margin_right", 52);
        margin.AddThemeConstantOverride("margin_top", 34);
        margin.AddThemeConstantOverride("margin_bottom", 30);
        panel.AddChild(margin);

        var column = new VBoxContainer();
        column.CustomMinimumSize = new Vector2(320f, 0f);
        column.AddThemeConstantOverride("separation", 16);
        margin.AddChild(column);

        column.AddChild(MakeLabel("暂 停", 34, new Color(Palette.Ink, 0.92f)));
        column.AddChild(MakeLabel("是否退出当前仙途？", 17, new Color(Palette.Ink, 0.62f)));

        var spacer = new Control { CustomMinimumSize = new Vector2(0f, 8f) };
        column.AddChild(spacer);

        var continueButton = MakeActionButton("继 续 修 行", false);
        continueButton.Pressed += Resume;
        column.AddChild(continueButton);

        var lobbyButton = MakeActionButton("返 回 游 戏 大 厅", false);
        lobbyButton.Pressed += ReturnToLobby;
        column.AddChild(lobbyButton);

        var quitButton = MakeActionButton("退 出 游 戏", true);
        quitButton.Pressed += () => GetTree().Quit();
        column.AddChild(quitButton);

        var hint = MakeLabel("按 Esc 返回仙途", 13, new Color(Palette.Ink, 0.4f));
        hint.HorizontalAlignment = HorizontalAlignment.Center;
        column.AddChild(hint);
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventKey key && key.Pressed && !key.Echo
            && key.PhysicalKeycode == Key.Escape)
        {
            if (IsOpen) Resume();
            else Open();
            GetViewport().SetInputAsHandled();
        }
    }

    private void Open()
    {
        IsOpen = true;
        _overlay.Visible = true;
        GetTree().Paused = true;
        Input.MouseMode = Input.MouseModeEnum.Visible;
    }

    private void Resume()
    {
        IsOpen = false;
        _overlay.Visible = false;
        GetTree().Paused = false;
        Input.MouseMode = Input.MouseModeEnum.Hidden;
    }

    private void ReturnToLobby()
    {
        IsOpen = false;
        _overlay.Visible = false;
        GetTree().Paused = false;
        Input.MouseMode = Input.MouseModeEnum.Visible;
        GetTree().ChangeSceneToFile("res://scenes/StartMenu.tscn");
    }

    private Label MakeLabel(string text, int fontSize, Color color)
    {
        var label = new Label
        {
            Text = text,
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        label.AddThemeFontOverride("font", _font);
        label.AddThemeFontSizeOverride("font_size", fontSize);
        label.AddThemeColorOverride("font_color", color);
        return label;
    }

    private Button MakeActionButton(string text, bool danger)
    {
        var button = new Button
        {
            Text = text,
            CustomMinimumSize = new Vector2(320f, 56f),
        };
        button.AddThemeFontOverride("font", _font);
        button.AddThemeFontSizeOverride("font_size", 21);
        button.AddThemeColorOverride("font_color",
            danger ? new Color(Palette.Cinnabar, 0.95f) : new Color(Palette.Ink, 0.9f));
        button.AddThemeColorOverride("font_hover_color",
            danger ? Palette.PaperLight : Palette.Cinnabar);
        button.AddThemeColorOverride("font_focus_color",
            danger ? new Color(Palette.Cinnabar, 0.95f) : new Color(Palette.Ink, 0.9f));
        button.AddThemeColorOverride("font_pressed_color", Palette.PaperLight);
        button.AddThemeStyleboxOverride("normal", MakeButtonStyle(danger, false));
        button.AddThemeStyleboxOverride("hover", MakeButtonStyle(danger, true));
        button.AddThemeStyleboxOverride("focus", MakeButtonStyle(danger, false));
        button.AddThemeStyleboxOverride("pressed", MakePressedStyle());
        return button;
    }

    private static StyleBoxFlat MakeButtonStyle(bool danger, bool hover)
    {
        var style = new StyleBoxFlat
        {
            BgColor = hover
                ? new Color(0.96f, 0.93f, 0.85f, 0.98f)
                : new Color(0.96f, 0.93f, 0.85f, 0.7f),
            BorderColor = danger
                ? new Color(Palette.Cinnabar, hover ? 1f : 0.7f)
                : (hover ? new Color(Palette.Cinnabar, 0.95f) : new Color(Palette.Ink, 0.42f)),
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
