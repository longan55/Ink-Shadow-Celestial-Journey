using Godot;

namespace InkArcher;

/// <summary>启动界面：选择灵根，再踏入仙途。</summary>
public partial class StartMenu : Control
{
    private const string GameScenePath = "res://scenes/Main.tscn";

    private readonly Font _font = new SystemFont
    {
        FontNames = new[] { "Microsoft YaHei UI", "Microsoft YaHei", "SimHei", "Noto Sans CJK SC" },
    };

    private readonly ButtonGroup _rootGroup = new();

    private GameConfig _config = null!;
    private SpiritRootConfig? _selected;
    private Label _description = null!;

    public override void _Ready()
    {
        Input.MouseMode = Input.MouseModeEnum.Visible;
        _config = GameConfig.Load();

        // 背景放在负层，避免盖住根节点 _Draw 绘制的标题与月色。
        var paperLayer = new CanvasLayer { Name = "PaperLayer", Layer = -1 };
        AddChild(paperLayer);

        var paper = InkPaper.Create(GetViewportRect().Size);
        paper.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        paperLayer.AddChild(paper);

        _selected = ResolveInitialRoot();
        BuildMenu();
        QueueRedraw();
    }

    private SpiritRootConfig? ResolveInitialRoot()
    {
        SpiritRootConfig? chosen = _config.SpiritRootById(RunState.SelectedSpiritRootId);
        if (chosen is { Implemented: true }) return chosen;

        foreach (SpiritRootConfig root in _config.SpiritRoots)
        {
            if (root.Implemented) return root;
        }
        return _config.SpiritRoots.Count > 0 ? _config.SpiritRoots[0] : null;
    }

    private void BuildMenu()
    {
        var center = new CenterContainer();
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        center.OffsetTop = 218f;
        AddChild(center);

        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 12);
        center.AddChild(column);

        column.AddChild(MakeLabel("选 择 灵 根", 17, new Color(Palette.Ink, 0.55f)));

        var row = new HBoxContainer();
        row.Alignment = BoxContainer.AlignmentMode.Center;
        row.AddThemeConstantOverride("separation", 12);
        column.AddChild(row);

        foreach (SpiritRootConfig root in _config.SpiritRoots)
        {
            if (root.Implemented) row.AddChild(MakeRootCard(root));
        }

        _description = MakeLabel("", 14, new Color(Palette.Ink, 0.6f));
        _description.CustomMinimumSize = new Vector2(760f, 44f);
        _description.VerticalAlignment = VerticalAlignment.Center;
        _description.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        column.AddChild(_description);

        column.AddChild(MakeLabel("五行灵根 · 异灵根（雷 / 风 / 暗）· 皆可参悟", 12,
            new Color(Palette.Ink, 0.3f)));

        Button start = MakeMenuButton("踏 入 仙 途");
        start.Pressed += StartGame;
        column.AddChild(start);

        Button quit = MakeMenuButton("退 出 游 戏");
        quit.Pressed += () => GetTree().Quit();
        column.AddChild(quit);

        UpdateDescription();
        start.GrabFocus();
    }

    private Button MakeRootCard(SpiritRootConfig root)
    {
        var button = new Button
        {
            CustomMinimumSize = new Vector2(132f, 86f),
            ToggleMode = true,
            ButtonGroup = _rootGroup,
        };
        button.AddThemeStyleboxOverride("normal", MakeButtonStyle(false));
        button.AddThemeStyleboxOverride("hover", MakeButtonStyle(true));
        button.AddThemeStyleboxOverride("focus", MakeButtonStyle(true));
        button.AddThemeStyleboxOverride("pressed", MakeRootSelectedStyle(root.Color));
        button.AddThemeStyleboxOverride("hover_pressed", MakeRootSelectedStyle(root.Color));

        // 子控件只负责显示，鼠标事件仍由按钮接收。
        var content = new VBoxContainer
        {
            MouseFilter = MouseFilterEnum.Ignore,
            Alignment = BoxContainer.AlignmentMode.Center,
        };
        content.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        content.AddThemeConstantOverride("separation", 2);
        button.AddChild(content);

        content.AddChild(MakeLabel(root.Name, 20, root.Color));
        content.AddChild(MakeLabel(root.Summary, 11, new Color(Palette.Ink, 0.58f)));

        button.Pressed += () =>
        {
            _selected = root;
            UpdateDescription();
        };

        if (_selected != null && _selected.Id == root.Id) button.ButtonPressed = true;
        return button;
    }

    private void UpdateDescription()
    {
        _description.Text = _selected == null
            ? ""
            : $"{_selected.Name} · {_selected.Description}";
    }

    private void StartGame()
    {
        if (_selected != null) RunState.SelectedSpiritRootId = _selected.Id;
        GetTree().ChangeSceneToFile(GameScenePath);
    }

    private Label MakeLabel(string text, int fontSize, Color color)
    {
        var label = new Label
        {
            Text = text,
            HorizontalAlignment = HorizontalAlignment.Center,
            MouseFilter = MouseFilterEnum.Ignore,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        label.AddThemeFontOverride("font", _font);
        label.AddThemeFontSizeOverride("font_size", fontSize);
        label.AddThemeColorOverride("font_color", color);
        return label;
    }

    private Button MakeMenuButton(string text)
    {
        var button = new Button
        {
            Text = text,
            CustomMinimumSize = new Vector2(320f, 58f),
        };
        button.AddThemeFontOverride("font", _font);
        button.AddThemeFontSizeOverride("font_size", 22);
        button.AddThemeColorOverride("font_color", new Color(Palette.Ink, 0.9f));
        button.AddThemeColorOverride("font_hover_color", Palette.Cinnabar);
        button.AddThemeColorOverride("font_focus_color", new Color(Palette.Ink, 0.9f));
        button.AddThemeColorOverride("font_pressed_color", Palette.PaperLight);
        button.AddThemeStyleboxOverride("normal", MakeButtonStyle(false));
        button.AddThemeStyleboxOverride("hover", MakeButtonStyle(true));
        button.AddThemeStyleboxOverride("focus", MakeButtonStyle(true));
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
                : new Color(0.96f, 0.93f, 0.85f, 0.82f),
            BorderColor = hover
                ? new Color(Palette.Cinnabar, 0.95f)
                : new Color(Palette.Ink, 0.45f),
            ShadowColor = new Color(Palette.Cinnabar, 0.15f),
            ShadowSize = hover ? 10 : 0,
        };
        style.SetCornerRadiusAll(10);
        style.SetBorderWidthAll(hover ? 3 : 2);
        style.SetContentMarginAll(8);
        return style;
    }

    private static StyleBoxFlat MakeRootSelectedStyle(Color accent)
    {
        var style = new StyleBoxFlat
        {
            BgColor = new Color(0.97f, 0.94f, 0.86f, 0.99f),
            BorderColor = new Color(accent, 0.95f),
            ShadowColor = new Color(accent, 0.22f),
            ShadowSize = 10,
        };
        style.SetCornerRadiusAll(10);
        style.SetBorderWidthAll(3);
        style.SetContentMarginAll(8);
        return style;
    }

    private static StyleBoxFlat MakePressedStyle()
    {
        var style = new StyleBoxFlat
        {
            BgColor = new Color(Palette.Cinnabar, 0.92f),
            BorderColor = Palette.Cinnabar,
        };
        style.SetCornerRadiusAll(10);
        style.SetBorderWidthAll(2);
        style.SetContentMarginAll(8);
        return style;
    }

    public override void _Draw()
    {
        Vector2 size = Size;

        // 淡墨圆月
        var moon = new Vector2(size.X * 0.5f, size.Y * 0.20f + 10f);
        DrawCircle(moon, 132f, new Color(Palette.Ink, 0.03f));
        DrawArc(moon, 132f, 0f, Mathf.Tau, 96, new Color(Palette.Ink, 0.08f), 1.5f, true);

        // 标题与副题
        float titleBaseline = size.Y * 0.20f;
        Text("墨 影 仙 途", new Vector2(0f, titleBaseline), 58, new Color(Palette.Ink, 0.92f),
            HorizontalAlignment.Center, size.X);
        Text("一纸水墨 · 半卷仙途", new Vector2(0f, titleBaseline + 40f), 18,
            new Color(Palette.Ink, 0.55f), HorizontalAlignment.Center, size.X);

        // 副题两侧淡墨横线
        float lineY = titleBaseline + 54f;
        DrawLine(new Vector2(size.X * 0.5f - 230f, lineY), new Vector2(size.X * 0.5f - 152f, lineY),
            new Color(Palette.Ink, 0.28f), 1.5f, true);
        DrawLine(new Vector2(size.X * 0.5f + 152f, lineY), new Vector2(size.X * 0.5f + 230f, lineY),
            new Color(Palette.Ink, 0.28f), 1.5f, true);

        // 底部提示
        Text("ESC · 游戏中暂停并确认退出", new Vector2(0f, size.Y - 46f), 13,
            new Color(Palette.Ink, 0.38f), HorizontalAlignment.Center, size.X);
        Text("墨影仙途 · Demo", new Vector2(0f, size.Y - 24f), 12,
            new Color(Palette.Ink, 0.26f), HorizontalAlignment.Center, size.X);
    }

    private void Text(string content, Vector2 position, int fontSize, Color color,
        HorizontalAlignment alignment = HorizontalAlignment.Left, float width = -1f)
    {
        DrawString(_font, position, content, alignment, width, fontSize, color);
    }
}
