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
    private int _genderIndex;
    private int _hairIndex;
    private int _colorIndex;
    private int _styleIndex;

    private float _previewTime;
    private StyleBoxFlat? _previewPanel;
    private StyleBoxFlat? _previewInner;

    public override void _Ready()
    {
        Input.MouseMode = Input.MouseModeEnum.Visible;
        _config = GameConfig.Load();
        InitAppearanceSelection();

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

    public override void _Process(double delta)
    {
        // 驱动左侧形象预览的呼吸与衣摆摆动；选择器变化时也即时重绘。
        _previewTime += (float)delta;
        QueueRedraw();
    }

    private void InitAppearanceSelection()
    {
        AppearanceState look = RunState.SelectedAppearance ?? new AppearanceState();
        _genderIndex = Mathf.Max(0, _config.Appearance.Genders.IndexOf(look.Gender));
        _hairIndex = Mathf.Max(0, _config.Appearance.Hairs.IndexOf(look.Hair));
        _colorIndex = IndexOfColor(look.ColorId);
        _styleIndex = IndexOfStyle(look.StyleId);
        SyncAppearance();
    }

    private int IndexOfColor(string id)
    {
        for (int i = 0; i < _config.Appearance.Colors.Count; i++)
        {
            if (_config.Appearance.Colors[i].Id == id) return i;
        }
        return 0;
    }

    private int IndexOfStyle(string id)
    {
        for (int i = 0; i < _config.Appearance.Styles.Count; i++)
        {
            if (_config.Appearance.Styles[i].Id == id) return i;
        }
        return 0;
    }

    private void SyncAppearance()
    {
        AppearanceState look = RunState.SelectedAppearance ??= new AppearanceState();
        if (_config.Appearance.Genders.Count > 0)
            look.Gender = _config.Appearance.Genders[_genderIndex];
        if (_config.Appearance.Hairs.Count > 0)
            look.Hair = _config.Appearance.Hairs[_hairIndex];
        if (_config.Appearance.Colors.Count > 0)
            look.ColorId = _config.Appearance.Colors[_colorIndex].Id;
        if (_config.Appearance.Styles.Count > 0)
            look.StyleId = _config.Appearance.Styles[_styleIndex].Id;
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
        center.OffsetTop = 186f;
        AddChild(center);

        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 8);
        center.AddChild(column);

        column.AddChild(MakeLabel("选 择 灵 根", 17, new Color(Palette.Ink, 0.55f)));

        var row = new HBoxContainer();
        row.Alignment = BoxContainer.AlignmentMode.Center;
        row.AddThemeConstantOverride("separation", 10);
        column.AddChild(row);

        foreach (SpiritRootConfig root in _config.SpiritRoots)
        {
            if (root.Implemented) row.AddChild(MakeRootCard(root));
        }

        _description = MakeLabel("", 14, new Color(Palette.Ink, 0.6f));
        _description.CustomMinimumSize = new Vector2(760f, 36f);
        _description.VerticalAlignment = VerticalAlignment.Center;
        _description.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        column.AddChild(_description);

        column.AddChild(MakeLabel("塑 形 与 服 饰", 15, new Color(Palette.Ink, 0.5f)));

        var grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", 18);
        grid.AddThemeConstantOverride("v_separation", 6);
        column.AddChild(grid);

        grid.AddChild(MakePicker("性别", () => CurrentGender(), delta =>
        {
            _genderIndex = Wrap(_genderIndex + delta, _config.Appearance.Genders.Count);
            SyncAppearance();
        }));
        grid.AddChild(MakePicker("发型", () => CurrentHair(), delta =>
        {
            _hairIndex = Wrap(_hairIndex + delta, _config.Appearance.Hairs.Count);
            SyncAppearance();
        }));
        grid.AddChild(MakePicker("服饰颜色", () => CurrentColor(), delta =>
        {
            _colorIndex = Wrap(_colorIndex + delta, _config.Appearance.Colors.Count);
            SyncAppearance();
        }));
        grid.AddChild(MakePicker("服饰风格", () => CurrentStyle(), delta =>
        {
            _styleIndex = Wrap(_styleIndex + delta, _config.Appearance.Styles.Count);
            SyncAppearance();
        }));

        column.AddChild(MakeLabel("服饰风格会影响移速、灵力上限与回复；装备会覆盖对应部位",
            11, new Color(Palette.Ink, 0.32f)));

        if (SaveService.HasSave)
        {
            Button continueButton = MakeMenuButton("继 续 修 行");
            continueButton.Pressed += ContinueGame;
            column.AddChild(continueButton);
        }

        var buttons = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        buttons.AddThemeConstantOverride("separation", 16);
        column.AddChild(buttons);

        Button start = MakeMenuButton(SaveService.HasSave ? "新 开 一 世" : "踏 入 仙 途");
        start.Pressed += StartGame;
        buttons.AddChild(start);

        Button quit = MakeMenuButton("退 出 游 戏");
        quit.Pressed += () => GetTree().Quit();
        buttons.AddChild(quit);

        UpdateDescription();
        start.GrabFocus();
    }

    private string CurrentGender() => _config.Appearance.Genders.Count > 0
        ? _config.Appearance.Genders[_genderIndex]
        : "男";

    private string CurrentHair() => _config.Appearance.Hairs.Count > 0
        ? _config.Appearance.Hairs[_hairIndex]
        : "长散发";

    private string CurrentColor() => _config.Appearance.Colors.Count > 0
        ? _config.Appearance.Colors[_colorIndex].Name
        : "玄墨";

    private string CurrentStyle() => _config.Appearance.Styles.Count > 0
        ? _config.Appearance.Styles[_styleIndex].Name
        : "宽松长袍";

    private static int Wrap(int value, int count) => count <= 0 ? 0 : (value % count + count) % count;

    private HBoxContainer MakePicker(string title, System.Func<string> value, System.Action<int> cycle)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 6);
        row.CustomMinimumSize = new Vector2(430f, 32f);

        Label label = MakeLabel(title, 13, new Color(Palette.Ink, 0.62f));
        label.CustomMinimumSize = new Vector2(76f, 30f);
        label.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        label.HorizontalAlignment = HorizontalAlignment.Left;
        row.AddChild(label);

        Button prev = MakeSmallButton("‹");
        row.AddChild(prev);

        Button current = MakeSmallButton(value());
        current.CustomMinimumSize = new Vector2(170f, 30f);
        row.AddChild(current);

        Button next = MakeSmallButton("›");
        row.AddChild(next);

        prev.Pressed += () =>
        {
            cycle(-1);
            current.Text = value();
        };
        next.Pressed += () =>
        {
            cycle(1);
            current.Text = value();
        };
        current.Pressed += () =>
        {
            cycle(1);
            current.Text = value();
        };

        return row;
    }

    private Button MakeSmallButton(string text)
    {
        var button = new Button
        {
            Text = text,
            CustomMinimumSize = new Vector2(34f, 30f),
        };
        button.AddThemeFontOverride("font", _font);
        button.AddThemeFontSizeOverride("font_size", 14);
        button.AddThemeColorOverride("font_color", new Color(Palette.Ink, 0.85f));
        button.AddThemeColorOverride("font_hover_color", Palette.Cinnabar);
        button.AddThemeColorOverride("font_pressed_color", Palette.PaperLight);
        button.AddThemeStyleboxOverride("normal", MakeButtonStyle(false));
        button.AddThemeStyleboxOverride("hover", MakeButtonStyle(true));
        button.AddThemeStyleboxOverride("focus", MakeButtonStyle(true));
        button.AddThemeStyleboxOverride("pressed", MakePressedStyle());
        button.AddThemeStyleboxOverride("hover_pressed", MakePressedStyle());
        return button;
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
        SyncAppearance();
        RunState.ContinueRequested = false;
        GetTree().ChangeSceneToFile(GameScenePath);
    }

    private void ContinueGame()
    {
        RunState.ContinueRequested = true;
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

        DrawCharacterPreview();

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

    private void EnsurePreviewStyles()
    {
        if (_previewPanel != null) return;
        _previewPanel = new StyleBoxFlat
        {
            BgColor = new Color(0.95f, 0.92f, 0.84f, 0.94f),
            BorderColor = new Color(Palette.Ink, 0.5f),
            ShadowColor = new Color(0f, 0f, 0f, 0.22f),
            ShadowSize = 14,
        };
        _previewPanel.SetCornerRadiusAll(12);
        _previewPanel.SetBorderWidthAll(2);
        _previewPanel.SetContentMarginAll(10);

        _previewInner = new StyleBoxFlat { BgColor = new Color(Palette.Ink, 0.05f) };
        _previewInner.SetCornerRadiusAll(8);
    }

    /// <summary>大厅左侧的角色形象预览：随性别/发型/服色/风格实时变化。</summary>
    private void DrawCharacterPreview()
    {
        EnsurePreviewStyles();
        Vector2 size = Size;
        AppearanceState look = RunState.SelectedAppearance ?? new AppearanceState();
        AppearanceStyleConfig? style = _config.Appearance.StyleById(look.StyleId);
        AppearanceColorConfig? colorCfg = _config.Appearance.ColorById(look.ColorId);
        Color aura = _selected?.Color ?? Palette.Jade;

        const float pw = 170f;
        const float ph = 336f;
        float px = 20f;
        float py = size.Y * 0.5f - ph * 0.5f + 4f;
        var panel = new Rect2(px, py, pw, ph);
        DrawStyleBox(_previewPanel!, panel);

        var inner = new Rect2(px + 12f, py + 40f, pw - 24f, ph - 56f);
        DrawStyleBox(_previewInner!, inner);

        Text("当 前 形 象", new Vector2(px, py + 20f), 15, new Color(Palette.Ink, 0.78f),
            HorizontalAlignment.Center, pw);

        // 灵气光环：颜色随所选灵根。
        var chest = new Vector2(px + pw * 0.5f, py + ph * 0.46f);
        DrawCircle(chest, 72f, new Color(aura, 0.06f));
        DrawCircle(chest, 46f, new Color(aura, 0.10f));

        // 角色立绘：脚下中心位于面板下部，带轻微呼吸浮动与衣摆摆动。
        const float scale = 4.2f;
        var feet = new Vector2(px + pw * 0.5f, py + ph * 0.74f);
        float bob = Mathf.Sin(_previewTime * 2f) * 1.6f;
        DrawSetTransform(feet + new Vector2(0f, bob), 0f, new Vector2(scale, scale));
        CharacterArt.DrawBody(this, look, _config, null, _previewTime, 0f, true);
        DrawSetTransform(Vector2.Zero, 0f, Vector2.One);

        // 地面投影
        DrawEllipse(feet + new Vector2(0f, 3f), 24f, 6f, new Color(0.1f, 0.1f, 0.1f, 0.16f),
            true, -1f, true);

        // 风格名称 + 属性加成
        float infoY = py + ph + 12f;
        Text(style?.Name ?? look.StyleId, new Vector2(px, infoY), 14,
            colorCfg?.Color ?? Palette.Ink, HorizontalAlignment.Center, pw);

        float move = (style?.MovePct ?? 0f) * 100f;
        float spirit = (style?.SpiritPct ?? 0f) * 100f;
        float regen = (style?.RegenPct ?? 0f) * 100f;
        string bonus = $"移速 {move:+0;-0;0}  灵力 {spirit:+0;-0;0}  回复 {regen:+0;-0;0}";
        Text(bonus, new Vector2(px, infoY + 19f), 11, new Color(Palette.Ink, 0.5f),
            HorizontalAlignment.Center, pw);

        // 衣色色板：圆点指示当前选择。
        int colorCount = _config.Appearance.Colors.Count;
        if (colorCount > 0)
        {
            float dotY = infoY + 42f;
            float totalW = (colorCount - 1) * 22f;
            float startX = px + pw * 0.5f - totalW * 0.5f;
            for (int i = 0; i < colorCount; i++)
            {
                AppearanceColorConfig c = _config.Appearance.Colors[i];
                var dot = new Vector2(startX + i * 22f, dotY);
                DrawCircle(dot, 7f, c.Color);
                if (c.Id == look.ColorId)
                {
                    DrawArc(dot, 9.5f, 0f, Mathf.Tau, 28, Palette.Cinnabar, 2f, true);
                }
            }
        }
    }

    private void Text(string content, Vector2 position, int fontSize, Color color,
        HorizontalAlignment alignment = HorizontalAlignment.Left, float width = -1f)
    {
        DrawString(_font, position, content, alignment, width, fontSize, color);
    }
}
