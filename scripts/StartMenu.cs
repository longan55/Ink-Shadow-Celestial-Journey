using System.Collections.Generic;
using Godot;

namespace InkArcher;

/// <summary>启动大厅：左侧导航、中部常驻人物形象、右侧分页配置。</summary>
public partial class StartMenu : Control
{
    private const string GameScenePath = "res://scenes/Main.tscn";

    private readonly Font _font = new SystemFont
    {
        FontNames = new[] { "Microsoft YaHei UI", "Microsoft YaHei", "SimHei", "Noto Sans CJK SC" },
    };

    private readonly ButtonGroup _rootGroup = new();
    private readonly ButtonGroup _pageGroup = new();
    private readonly ButtonGroup _assetGroup = new();
    private readonly ButtonGroup _enemyGroup = new();
    private readonly List<Control> _pages = new();
    private readonly List<Button> _navButtons = new();
    private readonly List<Button> _assetTabs = new();
    private readonly List<string> _pageTitles = new()
    {
        "角色形象", "灵根天赋", "装备资产", "妖兽图鉴", "数据配置", "修为启程",
    };
    private readonly List<string> _realmIds = new();
    private readonly List<int> _stageOptionIndices = new();
    private readonly Dictionary<TuningEntry, Label> _tuningValues = new();
    private readonly Dictionary<string, Label> _enemyValues = new();

    private GameConfig _config = null!;
    private SpiritRootConfig? _selected;
    private Label _description = null!;
    private Label _assetDetail = null!;
    private Label _pageHint = null!;
    private Label _tuningNotice = null!;
    private Label? _summaryRoot;
    private Label? _summaryStage;
    private Label? _summaryLook;
    private Label? _summaryStats;
    private Label? _summaryGear;
    private Label _enemyName = null!;
    private Label _enemyDescription = null!;
    private Label _enemyShapeValue = null!;
    private Label _enemyNotice = null!;
    private Control? _enemyPreview;
    private OptionButton _realmOptions = null!;
    private OptionButton _stageOptions = null!;
    private VBoxContainer _assetList = null!;
    private Control? _preview;
    private int _genderIndex;
    private int _hairIndex;
    private int _stageIndex;
    private int _currentPage;
    private int _assetTab = 4;
    private int _enemyIndex;

    private float _previewTime;
    private StyleBoxFlat? _previewPanel;
    private StyleBoxFlat? _previewInner;

    public override void _Ready()
    {
        Input.MouseMode = Input.MouseModeEnum.Visible;
        _config = GameConfig.Load();
        InitAppearanceSelection();
        _stageIndex = Mathf.Clamp(RunState.SelectedStageIndex, 0,
            Mathf.Max(0, _config.Cultivation.Stages.Count - 1));

        var paperLayer = new CanvasLayer { Name = "PaperLayer", Layer = -1 };
        AddChild(paperLayer);
        var paper = InkPaper.Create(GetViewportRect().Size);
        paper.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        paperLayer.AddChild(paper);

        _selected = ResolveInitialRoot();
        EnsureDefaultLoadout();
        BuildMenu();
        QueueRedraw();
    }

    public override void _Process(double delta)
    {
        _previewTime += (float)delta;
        _preview?.QueueRedraw();
        _enemyPreview?.QueueRedraw();
    }

    private void InitAppearanceSelection()
    {
        AppearanceState look = RunState.SelectedAppearance ?? new AppearanceState();
        _genderIndex = Mathf.Max(0, _config.Appearance.Genders.IndexOf(look.Gender));
        _hairIndex = Mathf.Max(0, _config.Appearance.Hairs.IndexOf(look.Hair));
        SyncAppearance();
    }

    private void SyncAppearance()
    {
        AppearanceState look = RunState.SelectedAppearance ??= new AppearanceState();
        if (_config.Appearance.Genders.Count > 0)
            look.Gender = _config.Appearance.Genders[_genderIndex];
        if (_config.Appearance.Hairs.Count > 0)
            look.Hair = _config.Appearance.Hairs[_hairIndex];
        UpdateSummary();
    }

    /// <summary>首次进入大厅时配好一套练气入门装备，避免空身开局。</summary>
    private void EnsureDefaultLoadout()
    {
        foreach (EquippedItem _ in RunState.SelectedLoadout.Items) return;

        foreach (EquipmentConfig item in _config.Equipment)
        {
            if (item.Tier != 1) continue;
            RunState.SelectedLoadout.Set(new EquippedItem
            {
                Config = item,
                Quality = EquipmentQuality.Fine,
                Multiplier = 1f,
            });
        }

        if (!string.IsNullOrEmpty(RunState.SelectedWeaponId)) return;
        WeaponConfig? starter = _config.Weapons.Find(w => w.Tier == 1 && w.Category == "bow");
        RunState.SelectedWeaponId = starter?.Id ??
            (_config.Weapons.Count > 0 ? _config.Weapons[0].Id : "");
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
        var frame = new MarginContainer();
        frame.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        frame.OffsetLeft = 36f;
        frame.OffsetTop = 118f;
        frame.OffsetRight = -36f;
        frame.OffsetBottom = -46f;
        AddChild(frame);

        var outer = new VBoxContainer();
        outer.AddThemeConstantOverride("separation", 10);
        frame.AddChild(outer);

        var main = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        main.AddThemeConstantOverride("separation", 14);
        outer.AddChild(main);

        main.AddChild(BuildSidebar());
        main.AddChild(BuildPreviewColumn());

        var content = new PanelContainer
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill,
        };
        content.AddThemeStyleboxOverride("panel", MakePanelStyle(0.88f));
        main.AddChild(content);

        var contentMargin = new MarginContainer();
        contentMargin.AddThemeConstantOverride("margin_left", 22);
        contentMargin.AddThemeConstantOverride("margin_top", 18);
        contentMargin.AddThemeConstantOverride("margin_right", 22);
        contentMargin.AddThemeConstantOverride("margin_bottom", 18);
        content.AddChild(contentMargin);

        var pageHost = new Control
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill,
        };
        contentMargin.AddChild(pageHost);

        AddPage(pageHost, BuildAppearancePage());
        AddPage(pageHost, BuildSpiritRootPage());
        AddPage(pageHost, BuildAssetPage());
        AddPage(pageHost, BuildEnemyPage());
        AddPage(pageHost, BuildTuningPage());
        AddPage(pageHost, BuildCultivationPage());

        var footer = new HBoxContainer();
        footer.AddThemeConstantOverride("separation", 10);
        outer.AddChild(footer);

        _pageHint = MakeLabel("", 12, new Color(Palette.Ink, 0.5f));
        _pageHint.HorizontalAlignment = HorizontalAlignment.Left;
        footer.AddChild(_pageHint);

        if (SaveService.HasSave)
        {
            Button continueButton = MakeMenuButton("继 续 修 行", 176f);
            continueButton.Pressed += ContinueGame;
            footer.AddChild(continueButton);
        }

        Button quit = MakeMenuButton("退 出", 110f);
        quit.Pressed += () => GetTree().Quit();
        footer.AddChild(quit);

        Button start = MakeMenuButton(SaveService.HasSave ? "新 开 一 世" : "踏 入 仙 途", 200f);
        start.Pressed += StartGame;
        footer.AddChild(start);

        _navButtons[0].ButtonPressed = true;
        SelectPage(0);
        UpdateDescription();
        UpdateCultivationDetails();
        UpdateSummary();
        RebuildAssetList();
        RefreshEnemyDetail();
        start.GrabFocus();
    }

    private Control BuildSidebar()
    {
        var panel = new PanelContainer { CustomMinimumSize = new Vector2(196f, 0f) };
        panel.AddThemeStyleboxOverride("panel", MakePanelStyle(0.76f));

        var margin = new MarginContainer();
        margin.AddThemeConstantOverride("margin_left", 14);
        margin.AddThemeConstantOverride("margin_top", 16);
        margin.AddThemeConstantOverride("margin_right", 14);
        margin.AddThemeConstantOverride("margin_bottom", 16);
        panel.AddChild(margin);

        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 8);
        margin.AddChild(column);

        Label guide = MakeLabel("仙 途 指 引", 12, new Color(Palette.Ink, 0.46f));
        guide.HorizontalAlignment = HorizontalAlignment.Left;
        column.AddChild(guide);

        for (int i = 0; i < _pageTitles.Count; i++)
        {
            Button nav = MakeNavButton($"0{i + 1}   {_pageTitles[i]}", i);
            _navButtons.Add(nav);
            column.AddChild(nav);
        }

        column.AddChild(new HSeparator());
        Label current = MakeLabel("当 前 道 途", 11, new Color(Palette.Ink, 0.42f));
        current.HorizontalAlignment = HorizontalAlignment.Left;
        column.AddChild(current);

        _summaryRoot = MakeSummaryLabel();
        _summaryStage = MakeSummaryLabel();
        _summaryLook = MakeSummaryLabel();
        column.AddChild(_summaryRoot);
        column.AddChild(_summaryStage);
        column.AddChild(_summaryLook);

        var spacer = new Control { SizeFlagsVertical = SizeFlags.ExpandFill };
        column.AddChild(spacer);

        Label note = MakeLabel("形象常驻显示\n切换分页不消失", 10, new Color(Palette.Ink, 0.34f));
        note.HorizontalAlignment = HorizontalAlignment.Left;
        column.AddChild(note);
        return panel;
    }

    /// <summary>中部常驻人物形象：任何分页下都显示，装备变化即时反映。</summary>
    private Control BuildPreviewColumn()
    {
        var panel = new PanelContainer { CustomMinimumSize = new Vector2(252f, 0f) };
        panel.AddThemeStyleboxOverride("panel", MakePanelStyle(0.82f));

        var margin = new MarginContainer();
        margin.AddThemeConstantOverride("margin_left", 12);
        margin.AddThemeConstantOverride("margin_top", 14);
        margin.AddThemeConstantOverride("margin_right", 12);
        margin.AddThemeConstantOverride("margin_bottom", 14);
        panel.AddChild(margin);

        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 8);
        margin.AddChild(column);

        var preview = new Control
        {
            CustomMinimumSize = new Vector2(0f, 228f),
            SizeFlagsVertical = SizeFlags.ExpandFill,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        preview.Draw += () => DrawCharacterPreview(preview);
        column.AddChild(preview);
        _preview = preview;

        Label statsTitle = MakeLabel("人 物 属 性", 11, new Color(Palette.Ink, 0.44f));
        statsTitle.HorizontalAlignment = HorizontalAlignment.Left;
        column.AddChild(statsTitle);

        _summaryStats = MakeSummaryLabel();
        _summaryStats.AddThemeFontSizeOverride("font_size", 10);
        column.AddChild(_summaryStats);

        Label gearTitle = MakeLabel("已 装 备", 11, new Color(Palette.Ink, 0.44f));
        gearTitle.HorizontalAlignment = HorizontalAlignment.Left;
        column.AddChild(gearTitle);

        _summaryGear = MakeSummaryLabel();
        _summaryGear.AddThemeFontSizeOverride("font_size", 10);
        column.AddChild(_summaryGear);
        return panel;
    }

    private VBoxContainer MakePage(string title, string subtitle)
    {
        var page = new VBoxContainer();
        page.AddThemeConstantOverride("separation", 10);

        Label heading = MakeLabel(title, 23, new Color(Palette.Ink, 0.9f));
        heading.HorizontalAlignment = HorizontalAlignment.Left;
        page.AddChild(heading);

        Label subheading = MakeLabel(subtitle, 11, new Color(Palette.Ink, 0.46f));
        subheading.HorizontalAlignment = HorizontalAlignment.Left;
        page.AddChild(subheading);
        page.AddChild(new HSeparator());
        return page;
    }

    private void AddPage(Control host, Control page)
    {
        page.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        page.Visible = false;
        host.AddChild(page);
        _pages.Add(page);
    }

    private Control BuildAppearancePage()
    {
        VBoxContainer page = MakePage("角色形象", "性别与发型可自由切换；服饰、护具与兵器全部来自装备资产。");

        var settings = new VBoxContainer
        {
            Alignment = BoxContainer.AlignmentMode.Center,
            SizeFlagsVertical = SizeFlags.ExpandFill,
        };
        settings.AddThemeConstantOverride("separation", 14);
        page.AddChild(settings);

        Label section = MakeLabel("形 体 选 项", 13, new Color(Palette.Ink, 0.56f));
        section.HorizontalAlignment = HorizontalAlignment.Left;
        settings.AddChild(section);

        settings.AddChild(MakePicker("性别", () => CurrentGender(), delta =>
        {
            _genderIndex = Wrap(_genderIndex + delta, _config.Appearance.Genders.Count);
            SyncAppearance();
        }));
        settings.AddChild(MakePicker("发型", () => CurrentHair(), delta =>
        {
            _hairIndex = Wrap(_hairIndex + delta, _config.Appearance.Hairs.Count);
            SyncAppearance();
        }));

        Label note = MakeLabel("服饰配色与外形由「装备资产」中的护甲、护腿、靴子、手套决定；\n人物形象在左侧常驻显示，切页时不会消失。",
            11, new Color(Palette.Ink, 0.4f));
        note.HorizontalAlignment = HorizontalAlignment.Left;
        note.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        settings.AddChild(note);
        return page;
    }

    private Control BuildSpiritRootPage()
    {
        VBoxContainer page = MakePage("灵根天赋", "选择一道先天灵根。练气期暂时封印，踏入筑基后觉醒。");

        var grid = new GridContainer { Columns = 4, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        grid.AddThemeConstantOverride("h_separation", 8);
        grid.AddThemeConstantOverride("v_separation", 8);
        page.AddChild(grid);

        foreach (SpiritRootConfig root in _config.SpiritRoots)
        {
            if (root.Implemented) grid.AddChild(MakeRootCard(root));
        }

        var detailPanel = new PanelContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        detailPanel.AddThemeStyleboxOverride("panel", MakeInsetStyle());
        page.AddChild(detailPanel);

        var margin = new MarginContainer();
        margin.AddThemeConstantOverride("margin_left", 14);
        margin.AddThemeConstantOverride("margin_top", 10);
        margin.AddThemeConstantOverride("margin_right", 14);
        margin.AddThemeConstantOverride("margin_bottom", 10);
        detailPanel.AddChild(margin);

        _description = MakeLabel("", 12, new Color(Palette.Ink, 0.65f));
        _description.HorizontalAlignment = HorizontalAlignment.Left;
        _description.VerticalAlignment = VerticalAlignment.Center;
        _description.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        margin.AddChild(_description);
        return page;
    }

    private Control BuildAssetPage()
    {
        VBoxContainer page = MakePage("装备资产", "按类别查看全部资产，点击即可穿戴；右侧形象与属性实时更新。");

        var tabs = new HBoxContainer();
        tabs.AddThemeConstantOverride("separation", 6);
        page.AddChild(tabs);

        string[] tabNames = { "护甲", "护腿", "靴子", "手套", "储物袋", "兵器" };
        for (int i = 0; i < tabNames.Length; i++)
        {
            int index = i;
            Button tab = MakeSmallButton(tabNames[i]);
            tab.CustomMinimumSize = new Vector2(76f, 32f);
            tab.ToggleMode = true;
            tab.ButtonGroup = _assetGroup;
            tab.Pressed += () =>
            {
                _assetTab = index;
                RebuildAssetList();
            };
            if (i == 4) tab.ButtonPressed = true;
            _assetTabs.Add(tab);
            tabs.AddChild(tab);
        }

        var scroll = new ScrollContainer
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill,
        };
        page.AddChild(scroll);

        _assetList = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _assetList.AddThemeConstantOverride("separation", 5);
        scroll.AddChild(_assetList);

        var detailPanel = new PanelContainer { CustomMinimumSize = new Vector2(0f, 46f) };
        detailPanel.AddThemeStyleboxOverride("panel", MakeInsetStyle());
        page.AddChild(detailPanel);

        var margin = new MarginContainer();
        margin.AddThemeConstantOverride("margin_left", 12);
        margin.AddThemeConstantOverride("margin_top", 6);
        margin.AddThemeConstantOverride("margin_right", 12);
        margin.AddThemeConstantOverride("margin_bottom", 6);
        detailPanel.AddChild(margin);

        _assetDetail = MakeLabel("选择一件资产查看属性。", 11, new Color(Palette.Ink, 0.6f));
        _assetDetail.HorizontalAlignment = HorizontalAlignment.Left;
        _assetDetail.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        margin.AddChild(_assetDetail);
        return page;
    }

    /// <summary>妖兽图鉴：左侧按境界选择，右侧配置形象与强度。</summary>
    private Control BuildEnemyPage()
    {
        VBoxContainer page = MakePage("妖兽图鉴", "查看各境界妖兽的形象与强度；调整后保存，重新进入战斗生效。");

        var body = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        body.AddThemeConstantOverride("separation", 14);
        page.AddChild(body);

        var leftScroll = new ScrollContainer
        {
            CustomMinimumSize = new Vector2(228f, 0f),
            SizeFlagsVertical = SizeFlags.ExpandFill,
        };
        body.AddChild(leftScroll);

        var leftList = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        leftList.AddThemeConstantOverride("separation", 4);
        leftScroll.AddChild(leftList);

        // 按境界分组，每行两只，12 只妖兽在一屏内即可选完。
        int cursor = 0;
        while (cursor < _config.Enemies.Count)
        {
            EnemyConfig first = _config.Enemies[cursor];
            Label header = MakeLabel(
                $"{EnemyTuningStore.RealmName(first.RealmId)} · {first.Tier} 阶",
                10, new Color(Palette.Ink, 0.5f));
            header.HorizontalAlignment = HorizontalAlignment.Left;
            leftList.AddChild(header);

            var grid = new GridContainer { Columns = 2, SizeFlagsHorizontal = SizeFlags.ExpandFill };
            grid.AddThemeConstantOverride("h_separation", 4);
            grid.AddThemeConstantOverride("v_separation", 4);

            int end = cursor;
            while (end < _config.Enemies.Count && _config.Enemies[end].RealmId == first.RealmId) end++;

            for (int i = cursor; i < end; i++)
            {
                EnemyConfig kind = _config.Enemies[i];
                int index = i;
                Button entry = MakeSmallButton(kind.Name);
                entry.CustomMinimumSize = new Vector2(0f, 28f);
                entry.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                entry.Alignment = HorizontalAlignment.Center;
                entry.ToggleMode = true;
                entry.ButtonGroup = _enemyGroup;
                entry.Pressed += () =>
                {
                    _enemyIndex = index;
                    RefreshEnemyDetail();
                };
                if (i == 0) entry.ButtonPressed = true;
                grid.AddChild(entry);
            }

            leftList.AddChild(grid);
            cursor = end;
        }

        var detail = new PanelContainer
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill,
        };
        detail.AddThemeStyleboxOverride("panel", MakeInsetStyle());
        body.AddChild(detail);

        var margin = new MarginContainer();
        margin.AddThemeConstantOverride("margin_left", 16);
        margin.AddThemeConstantOverride("margin_top", 10);
        margin.AddThemeConstantOverride("margin_right", 16);
        margin.AddThemeConstantOverride("margin_bottom", 10);
        detail.AddChild(margin);

        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 5);
        margin.AddChild(column);

        var icon = new Control
        {
            CustomMinimumSize = new Vector2(0f, 112f),
            MouseFilter = MouseFilterEnum.Ignore,
        };
        icon.Draw += () => DrawEnemyPreview(icon);
        column.AddChild(icon);
        _enemyPreview = icon;

        _enemyName = MakeLabel("", 17, new Color(Palette.Ink, 0.88f));
        _enemyName.HorizontalAlignment = HorizontalAlignment.Left;
        column.AddChild(_enemyName);

        _enemyDescription = MakeLabel("", 10, new Color(Palette.Ink, 0.56f));
        _enemyDescription.HorizontalAlignment = HorizontalAlignment.Left;
        _enemyDescription.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        column.AddChild(_enemyDescription);

        column.AddChild(new HSeparator());

        column.AddChild(MakeEnemyStatRow("气血倍率", "hp", 0.05f, 0.2f, 4f,
            kind => kind.HealthMul, (kind, value) => kind.HealthMul = value));
        column.AddChild(MakeEnemyStatRow("伤害倍率", "damage", 0.05f, 0.2f, 4f,
            kind => kind.DamageMul, (kind, value) => kind.DamageMul = value));
        column.AddChild(MakeEnemyStatRow("移速倍率", "speed", 0.05f, 0.2f, 3f,
            kind => kind.SpeedMul, (kind, value) => kind.SpeedMul = value));
        column.AddChild(MakeEnemyStatRow("体型大小", "scale", 0.05f, 0.6f, 2.2f,
            kind => kind.Scale, (kind, value) => kind.Scale = value));
        column.AddChild(MakeEnemyShapeRow());

        var actions = new HBoxContainer();
        actions.AddThemeConstantOverride("separation", 8);
        column.AddChild(actions);

        _enemyNotice = MakeLabel("调整仅影响之后的战斗", 10, new Color(Palette.Ink, 0.42f));
        _enemyNotice.HorizontalAlignment = HorizontalAlignment.Left;
        _enemyNotice.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        actions.AddChild(_enemyNotice);

        Button reset = MakeSmallButton("恢复默认");
        reset.CustomMinimumSize = new Vector2(96f, 30f);
        reset.Pressed += () =>
        {
            EnemyTuningStore.ResetToFileDefaults();
            GetTree().ReloadCurrentScene();
        };
        actions.AddChild(reset);

        Button save = MakeSmallButton("保存配置");
        save.CustomMinimumSize = new Vector2(96f, 30f);
        save.Pressed += () =>
        {
            EnemyTuningStore.Save(_config.Enemies);
            _enemyNotice.Text = "已保存，重新进入战斗生效。";
        };
        actions.AddChild(save);
        return page;
    }

    private EnemyConfig? SelectedEnemy =>
        _enemyIndex >= 0 && _enemyIndex < _config.Enemies.Count ? _config.Enemies[_enemyIndex] : null;

    private HBoxContainer MakeEnemyStatRow(string labelText, string statKey, float step,
        float min, float max, System.Func<EnemyConfig, float> get,
        System.Action<EnemyConfig, float> set)
    {
        var row = new HBoxContainer { CustomMinimumSize = new Vector2(0f, 28f) };
        row.AddThemeConstantOverride("separation", 6);

        Label label = MakeLabel(labelText, 11, new Color(Palette.Ink, 0.62f));
        label.HorizontalAlignment = HorizontalAlignment.Left;
        label.CustomMinimumSize = new Vector2(70f, 26f);
        label.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        row.AddChild(label);

        Button minus = MakeSmallButton("−");
        minus.CustomMinimumSize = new Vector2(28f, 26f);
        row.AddChild(minus);

        Label value = MakeLabel("", 12, new Color(Palette.Ink, 0.82f));
        value.CustomMinimumSize = new Vector2(72f, 26f);
        value.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        row.AddChild(value);
        _enemyValues[statKey] = value;

        Button plus = MakeSmallButton("+");
        plus.CustomMinimumSize = new Vector2(28f, 26f);
        row.AddChild(plus);

        row.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });

        minus.Pressed += () => AdjustEnemyStat(statKey, -step, min, max, get, set);
        plus.Pressed += () => AdjustEnemyStat(statKey, step, min, max, get, set);
        return row;
    }

    private void AdjustEnemyStat(string statKey, float delta, float min, float max,
        System.Func<EnemyConfig, float> get, System.Action<EnemyConfig, float> set)
    {
        EnemyConfig? kind = SelectedEnemy;
        if (kind == null) return;
        set(kind, Mathf.Clamp(get(kind) + delta, min, max));
        _enemyNotice.Text = "未保存";
        RefreshEnemyDetail();
    }

    /// <summary>切换妖兽形象：墨团 / 四足 / 游魂 / 幽影。</summary>
    private HBoxContainer MakeEnemyShapeRow()
    {
        var row = new HBoxContainer { CustomMinimumSize = new Vector2(0f, 28f) };
        row.AddThemeConstantOverride("separation", 6);

        Label label = MakeLabel("妖兽形象", 11, new Color(Palette.Ink, 0.62f));
        label.HorizontalAlignment = HorizontalAlignment.Left;
        label.CustomMinimumSize = new Vector2(70f, 26f);
        label.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        row.AddChild(label);

        Button prev = MakeSmallButton("‹");
        prev.CustomMinimumSize = new Vector2(28f, 26f);
        row.AddChild(prev);

        _enemyShapeValue = MakeLabel("", 12, new Color(Palette.Ink, 0.82f));
        _enemyShapeValue.CustomMinimumSize = new Vector2(112f, 26f);
        _enemyShapeValue.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        row.AddChild(_enemyShapeValue);

        Button next = MakeSmallButton("›");
        next.CustomMinimumSize = new Vector2(28f, 26f);
        row.AddChild(next);

        row.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });

        prev.Pressed += () => CycleEnemyShape(-1);
        next.Pressed += () => CycleEnemyShape(1);
        return row;
    }

    private void CycleEnemyShape(int delta)
    {
        EnemyConfig? kind = SelectedEnemy;
        if (kind == null) return;
        int index = System.Array.IndexOf(EnemyTuningStore.ShapeIds, kind.Shape);
        if (index < 0) index = 0;
        kind.Shape = EnemyTuningStore.ShapeIds[Wrap(index + delta, EnemyTuningStore.ShapeIds.Length)];
        _enemyNotice.Text = "未保存";
        RefreshEnemyDetail();
    }

    private void RefreshEnemyDetail()
    {
        EnemyConfig? kind = SelectedEnemy;
        if (kind == null || _enemyName == null) return;

        _enemyName.Text = $"{kind.Name}　[{EnemyTuningStore.RealmName(kind.RealmId)}]";
        _enemyDescription.Text = kind.Description;
        _enemyShapeValue.Text = EnemyTuningStore.ShapeName(kind.Shape);
        SetEnemyValue("hp", $"×{kind.HealthMul:0.00}");
        SetEnemyValue("damage", $"×{kind.DamageMul:0.00}");
        SetEnemyValue("speed", $"×{kind.SpeedMul:0.00}");
        SetEnemyValue("scale", $"×{kind.Scale:0.00}");
        _enemyPreview?.QueueRedraw();
    }

    private void SetEnemyValue(string key, string text)
    {
        if (_enemyValues.TryGetValue(key, out Label? label)) label.Text = text;
    }

    private void DrawEnemyPreview(Control preview)
    {
        Vector2 size = preview.Size;
        if (size.X < 8f || size.Y < 8f) return;
        EnemyConfig? kind = SelectedEnemy;
        if (kind == null) return;

        var center = new Vector2(size.X * 0.5f, size.Y * 0.52f);
        preview.DrawCircle(center, 50f, new Color(kind.AccentColor, 0.07f));
        preview.DrawCircle(center, 32f, new Color(kind.AccentColor, 0.10f));

        MonsterArt.DrawBody(preview, kind, _previewTime, center, 2.3f);
        preview.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);

        CanvasText(preview,
            $"气血 ×{kind.HealthMul:0.00}　伤害 ×{kind.DamageMul:0.00}　移速 ×{kind.SpeedMul:0.00}",
            new Vector2(0f, size.Y - 4f), 10, new Color(Palette.Ink, 0.5f),
            HorizontalAlignment.Center, size.X);
    }

    private Control BuildTuningPage()
    {
        VBoxContainer page = MakePage("数据配置", "调整基础数值并保存到 user://tuning.json，下次进入游戏生效。");

        var scroll = new ScrollContainer
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill,
        };
        page.AddChild(scroll);

        var grid = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        grid.AddThemeConstantOverride("separation", 4);
        scroll.AddChild(grid);

        foreach (TuningEntry entry in TuningStore.Entries)
        {
            grid.AddChild(MakeTuningRow(entry));
        }

        var actions = new HBoxContainer();
        actions.AddThemeConstantOverride("separation", 8);
        page.AddChild(actions);

        _tuningNotice = MakeLabel("", 11, new Color(Palette.Ink, 0.42f));
        _tuningNotice.HorizontalAlignment = HorizontalAlignment.Left;
        actions.AddChild(_tuningNotice);

        Button reset = MakeSmallButton("恢复默认");
        reset.CustomMinimumSize = new Vector2(96f, 32f);
        reset.Pressed += () =>
        {
            TuningStore.ResetToFileDefaults();
            GetTree().ReloadCurrentScene();
        };
        actions.AddChild(reset);

        Button save = MakeSmallButton("保存配置");
        save.CustomMinimumSize = new Vector2(96f, 32f);
        save.Pressed += () =>
        {
            TuningStore.Save(_config);
            _tuningNotice.Text = "已保存，下次进入游戏生效。";
        };
        actions.AddChild(save);
        return page;
    }

    private HBoxContainer MakeTuningRow(TuningEntry entry)
    {
        var row = new HBoxContainer { CustomMinimumSize = new Vector2(0f, 30f) };
        row.AddThemeConstantOverride("separation", 6);

        Label label = MakeLabel(entry.Label, 11, new Color(Palette.Ink, 0.62f));
        label.HorizontalAlignment = HorizontalAlignment.Left;
        label.CustomMinimumSize = new Vector2(150f, 26f);
        row.AddChild(label);

        Button minus = MakeSmallButton("−");
        minus.CustomMinimumSize = new Vector2(28f, 26f);
        row.AddChild(minus);

        Label value = MakeLabel(entry.Format(entry.Get(_config)), 12, new Color(Palette.Ink, 0.82f));
        value.CustomMinimumSize = new Vector2(86f, 26f);
        value.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        row.AddChild(value);
        _tuningValues[entry] = value;

        Button plus = MakeSmallButton("+");
        plus.CustomMinimumSize = new Vector2(28f, 26f);
        row.AddChild(plus);

        row.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });

        minus.Pressed += () => AdjustTuning(entry, -entry.Step);
        plus.Pressed += () => AdjustTuning(entry, entry.Step);
        return row;
    }

    private void AdjustTuning(TuningEntry entry, float delta)
    {
        float next = entry.Clamp(entry.Get(_config) + delta);
        entry.Set(_config, next);
        if (_tuningValues.TryGetValue(entry, out Label? label)) label.Text = entry.Format(next);
        _tuningNotice.Text = "未保存";
        UpdateStatsPanel();
    }

    private Control BuildCultivationPage()
    {
        VBoxContainer page = MakePage("修为启程", "选择新开一世的初始境界；继续修行仍会读取原有存档。");

        var body = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        body.AddThemeConstantOverride("separation", 18);
        page.AddChild(body);

        var selectors = new VBoxContainer
        {
            Alignment = BoxContainer.AlignmentMode.Center,
            CustomMinimumSize = new Vector2(320f, 0f),
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        selectors.AddThemeConstantOverride("separation", 12);
        body.AddChild(selectors);

        Label section = MakeLabel("初 始 修 为", 13, new Color(Palette.Ink, 0.56f));
        section.HorizontalAlignment = HorizontalAlignment.Left;
        selectors.AddChild(section);

        _realmOptions = MakeOptionButton();
        _stageOptions = MakeOptionButton();
        selectors.AddChild(MakeOptionRow("大境界", _realmOptions));
        selectors.AddChild(MakeOptionRow("小境界", _stageOptions));
        PopulateRealmOptions();
        RebuildStageOptions();

        _realmOptions.ItemSelected += index =>
        {
            string realmId = _realmIds[(int)index];
            for (int i = 0; i < _config.Cultivation.Stages.Count; i++)
            {
                if (_config.Cultivation.Stages[i].RealmId != realmId) continue;
                _stageIndex = i;
                break;
            }
            RebuildStageOptions();
            UpdateCultivationDetails();
            UpdateSummary();
        };
        _stageOptions.ItemSelected += index =>
        {
            _stageIndex = _stageOptionIndices[(int)index];
            UpdateCultivationDetails();
            UpdateSummary();
        };

        Label note = MakeLabel("从所选境界起步，初始修为为 0。\n天赋仍在踏入仙途时随机生成。", 10,
            new Color(Palette.Ink, 0.4f));
        note.HorizontalAlignment = HorizontalAlignment.Left;
        selectors.AddChild(note);

        var detailPanel = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        detailPanel.AddThemeStyleboxOverride("panel", MakeInsetStyle());
        body.AddChild(detailPanel);

        var margin = new MarginContainer();
        margin.AddThemeConstantOverride("margin_left", 18);
        margin.AddThemeConstantOverride("margin_top", 16);
        margin.AddThemeConstantOverride("margin_right", 18);
        margin.AddThemeConstantOverride("margin_bottom", 16);
        detailPanel.AddChild(margin);

        _cultivationDetails = MakeLabel("", 12, new Color(Palette.Ink, 0.72f));
        _cultivationDetails.HorizontalAlignment = HorizontalAlignment.Left;
        _cultivationDetails.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        margin.AddChild(_cultivationDetails);
        return page;
    }

    private Label _cultivationDetails = null!;

    private void PopulateRealmOptions()
    {
        _realmOptions.Clear();
        _realmIds.Clear();
        string selectedRealm = _config.Cultivation.StageAt(_stageIndex)?.RealmId ?? "qi";
        int selectedOption = 0;

        foreach (StageConfig stage in _config.Cultivation.Stages)
        {
            if (_realmIds.Contains(stage.RealmId)) continue;
            if (stage.RealmId == selectedRealm) selectedOption = _realmIds.Count;
            _realmIds.Add(stage.RealmId);
            _realmOptions.AddItem(stage.Realm);
        }
        if (_realmOptions.ItemCount > 0) _realmOptions.Selected = selectedOption;
    }

    private void RebuildStageOptions()
    {
        _stageOptions.Clear();
        _stageOptionIndices.Clear();
        string realmId = _config.Cultivation.StageAt(_stageIndex)?.RealmId ?? "qi";
        int selectedOption = 0;

        for (int i = 0; i < _config.Cultivation.Stages.Count; i++)
        {
            StageConfig stage = _config.Cultivation.Stages[i];
            if (stage.RealmId != realmId) continue;
            if (i == _stageIndex) selectedOption = _stageOptionIndices.Count;
            _stageOptionIndices.Add(i);
            _stageOptions.AddItem(stage.Stage);
        }
        if (_stageOptions.ItemCount > 0) _stageOptions.Selected = selectedOption;
    }

    private void SelectPage(int index)
    {
        _currentPage = Mathf.Clamp(index, 0, _pages.Count - 1);
        for (int i = 0; i < _pages.Count; i++) _pages[i].Visible = i == _currentPage;
        for (int i = 0; i < _navButtons.Count; i++) _navButtons[i].ButtonPressed = i == _currentPage;
        if (_pageHint != null)
            _pageHint.Text = $"0{_currentPage + 1} / 0{_pages.Count}   {_pageTitles[_currentPage]}";
    }

    /// <summary>重建资产列表：按当前类别展示全部资源，并标记已装备项。</summary>
    private void RebuildAssetList()
    {
        if (_assetList == null) return;
        foreach (Node child in _assetList.GetChildren()) child.QueueFree();

        if (_assetTab >= 5)
        {
            foreach (WeaponConfig weapon in _config.Weapons)
            {
                _assetList.AddChild(MakeWeaponRow(weapon));
            }
            _assetDetail.Text = "兵器按类别与等级陈列；点击即可作为新开一世的初始兵器。";
            UpdateSummary();
            return;
        }

        EquipmentSlot slot = (EquipmentSlot)_assetTab;
        foreach (EquipmentConfig item in _config.Equipment)
        {
            if (item.Slot != slot) continue;
            _assetList.AddChild(MakeEquipmentRow(item));
        }
        _assetDetail.Text = $"{EquipmentText.SlotName(slot)}共 {CountEquipment(slot)} 件资产。";
        UpdateSummary();
    }

    private int CountEquipment(EquipmentSlot slot)
    {
        int count = 0;
        foreach (EquipmentConfig item in _config.Equipment)
        {
            if (item.Slot == slot) count++;
        }
        return count;
    }

    private HBoxContainer MakeEquipmentRow(EquipmentConfig item)
    {
        var row = new HBoxContainer { CustomMinimumSize = new Vector2(0f, 30f) };
        row.AddThemeConstantOverride("separation", 6);

        EquippedItem? equipped = RunState.SelectedLoadout.Get(item.Slot);
        bool isActive = equipped != null && equipped.Config.Id == item.Id;

        Label name = MakeLabel($"{item.Name}", 12,
            isActive ? Palette.Cinnabar : new Color(Palette.Ink, 0.82f));
        name.HorizontalAlignment = HorizontalAlignment.Left;
        name.CustomMinimumSize = new Vector2(112f, 26f);
        row.AddChild(name);

        Label tier = MakeLabel($"{item.Realm} · {item.Effect}", 10,
            item.Color.Lerp(Palette.Ink, 0.42f));
        tier.HorizontalAlignment = HorizontalAlignment.Left;
        tier.CustomMinimumSize = new Vector2(92f, 26f);
        row.AddChild(tier);

        Label bonus = MakeLabel(item.BonusText(), 10, new Color(Palette.Ink, 0.5f));
        bonus.HorizontalAlignment = HorizontalAlignment.Left;
        row.AddChild(bonus);

        Button action = MakeSmallButton(isActive ? "已装备" : "装备");
        action.CustomMinimumSize = new Vector2(62f, 26f);
        action.Pressed += () => EquipAsset(item);
        row.AddChild(action);
        return row;
    }

    private HBoxContainer MakeWeaponRow(WeaponConfig weapon)
    {
        var row = new HBoxContainer { CustomMinimumSize = new Vector2(0f, 30f) };
        row.AddThemeConstantOverride("separation", 6);

        bool isActive = RunState.SelectedWeaponId == weapon.Id;
        Label name = MakeLabel(weapon.Name, 12,
            isActive ? Palette.Cinnabar : new Color(Palette.Ink, 0.82f));
        name.HorizontalAlignment = HorizontalAlignment.Left;
        name.CustomMinimumSize = new Vector2(112f, 26f);
        row.AddChild(name);

        Label tier = MakeLabel($"{CategoryName(weapon.Category)} · {weapon.Realm}", 10,
            new Color(weapon.Tint, 0.9f));
        tier.HorizontalAlignment = HorizontalAlignment.Left;
        tier.CustomMinimumSize = new Vector2(92f, 26f);
        row.AddChild(tier);

        Label stats = MakeLabel($"伤害 {weapon.BaseDamage:0} · 射程 {weapon.Range:0}",
            10, new Color(Palette.Ink, 0.5f));
        stats.HorizontalAlignment = HorizontalAlignment.Left;
        row.AddChild(stats);

        Button action = MakeSmallButton(isActive ? "已选用" : "选用");
        action.CustomMinimumSize = new Vector2(62f, 26f);
        action.Pressed += () =>
        {
            RunState.SelectedWeaponId = weapon.Id;
            _assetDetail.Text = $"{weapon.Name} · {weapon.Description}｜伤害 {weapon.BaseDamage:0}";
            RebuildAssetList();
        };
        row.AddChild(action);
        return row;
    }

    private static string CategoryName(string category) => category switch
    {
        "sword" => "剑",
        "dao" => "刀",
        "hammer" => "锤",
        "staff" => "棍",
        "bow" => "弓",
        _ => "兵器",
    };

    private void EquipAsset(EquipmentConfig item)
    {
        RunState.SelectedLoadout.Set(new EquippedItem
        {
            Config = item,
            Quality = EquipmentQuality.Fine,
            Multiplier = 1f,
        });
        _assetDetail.Text = $"{item.Name} · {item.Effect}｜{item.BonusText()}";
        RebuildAssetList();
    }

    private string CurrentGender() => _config.Appearance.Genders.Count > 0
        ? _config.Appearance.Genders[_genderIndex]
        : "男";

    private string CurrentHair() => _config.Appearance.Hairs.Count > 0
        ? _config.Appearance.Hairs[_hairIndex]
        : "长散发";

    private static int Wrap(int value, int count) => count <= 0 ? 0 : (value % count + count) % count;

    private HBoxContainer MakePicker(string title, System.Func<string> value, System.Action<int> cycle)
    {
        var row = new HBoxContainer { CustomMinimumSize = new Vector2(0f, 38f) };
        row.AddThemeConstantOverride("separation", 8);

        Label label = MakeLabel(title, 13, new Color(Palette.Ink, 0.62f));
        label.CustomMinimumSize = new Vector2(82f, 36f);
        label.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        label.HorizontalAlignment = HorizontalAlignment.Left;
        row.AddChild(label);

        Button prev = MakeSmallButton("‹");
        row.AddChild(prev);

        Button current = MakeSmallButton(value());
        current.CustomMinimumSize = new Vector2(180f, 36f);
        current.SizeFlagsHorizontal = SizeFlags.ExpandFill;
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

    private HBoxContainer MakeOptionRow(string title, OptionButton options)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 10);
        Label label = MakeLabel(title, 12, new Color(Palette.Ink, 0.62f));
        label.CustomMinimumSize = new Vector2(70f, 38f);
        label.HorizontalAlignment = HorizontalAlignment.Left;
        row.AddChild(label);
        row.AddChild(options);
        return row;
    }

    private OptionButton MakeOptionButton()
    {
        var options = new OptionButton
        {
            CustomMinimumSize = new Vector2(0f, 38f),
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        options.AddThemeFontOverride("font", _font);
        options.AddThemeFontSizeOverride("font_size", 13);
        options.AddThemeColorOverride("font_color", new Color(Palette.Ink, 0.86f));
        options.AddThemeColorOverride("font_hover_color", Palette.Cinnabar);
        options.AddThemeColorOverride("font_pressed_color", Palette.PaperLight);
        options.AddThemeStyleboxOverride("normal", MakeButtonStyle(false));
        options.AddThemeStyleboxOverride("hover", MakeButtonStyle(true));
        options.AddThemeStyleboxOverride("focus", MakeButtonStyle(true));
        options.AddThemeStyleboxOverride("pressed", MakePressedStyle());
        options.AddThemeStyleboxOverride("hover_pressed", MakePressedStyle());

        PopupMenu popup = options.GetPopup();
        popup.AddThemeFontOverride("font", _font);
        popup.AddThemeFontSizeOverride("font_size", 13);
        popup.AddThemeColorOverride("font_color", new Color(Palette.Ink, 0.86f));
        popup.AddThemeColorOverride("font_hover_color", Palette.PaperLight);
        popup.AddThemeStyleboxOverride("panel", MakePanelStyle(0.98f));
        popup.AddThemeStyleboxOverride("hover", MakePressedStyle());
        return options;
    }

    private Button MakeSmallButton(string text)
    {
        var button = new Button
        {
            Text = text,
            CustomMinimumSize = new Vector2(34f, 32f),
        };
        button.AddThemeFontOverride("font", _font);
        button.AddThemeFontSizeOverride("font_size", 12);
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

    private Button MakeNavButton(string text, int index)
    {
        Button button = MakeMenuButton(text, 168f);
        button.CustomMinimumSize = new Vector2(168f, 42f);
        button.Alignment = HorizontalAlignment.Left;
        button.ToggleMode = true;
        button.ButtonGroup = _pageGroup;
        button.AddThemeFontSizeOverride("font_size", 14);
        button.Pressed += () => SelectPage(index);
        return button;
    }

    private Button MakeRootCard(SpiritRootConfig root)
    {
        var button = new Button
        {
            CustomMinimumSize = new Vector2(0f, 92f),
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            ToggleMode = true,
            ButtonGroup = _rootGroup,
            TooltipText = root.Description,
        };
        button.AddThemeStyleboxOverride("normal", MakeButtonStyle(false));
        button.AddThemeStyleboxOverride("hover", MakeButtonStyle(true));
        button.AddThemeStyleboxOverride("focus", MakeButtonStyle(true));
        button.AddThemeStyleboxOverride("pressed", MakeRootSelectedStyle(root.Color));
        button.AddThemeStyleboxOverride("hover_pressed", MakeRootSelectedStyle(root.Color));

        var content = new VBoxContainer
        {
            MouseFilter = MouseFilterEnum.Ignore,
            Alignment = BoxContainer.AlignmentMode.Center,
        };
        content.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        content.OffsetLeft = 6f;
        content.OffsetTop = 6f;
        content.OffsetRight = -6f;
        content.OffsetBottom = -6f;
        content.AddThemeConstantOverride("separation", 3);
        button.AddChild(content);

        content.AddChild(MakeLabel(root.Name, 17, root.Color));
        Label summary = MakeLabel(root.Summary, 10, new Color(Palette.Ink, 0.56f));
        summary.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        content.AddChild(summary);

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
        if (_description != null)
            _description.Text = _selected == null ? "" : $"{_selected.Name} · {_selected.Description}";
        UpdateSummary();
    }

    private void UpdateCultivationDetails()
    {
        if (_cultivationDetails == null) return;
        StageConfig? stage = _config.Cultivation.StageAt(_stageIndex);
        if (stage == null)
        {
            _cultivationDetails.Text = "暂无境界配置";
            return;
        }

        string rootRule = stage.RealmId == "qi"
            ? "灵根处于封印状态，筑基后觉醒。"
            : "灵根已经觉醒，加成与专属机制生效。";
        _cultivationDetails.Text = $"{stage.DisplayName}\n\n" +
                                   $"境界等级　{stage.Level}\n" +
                                   $"伤害倍率　×{stage.Scale:0.00}\n" +
                                   $"灵力上限　{stage.SpiritCap:0}\n" +
                                   $"移速倍率　×{stage.MoveScale:0.00}\n\n{rootRule}";
    }

    private void UpdateSummary()
    {
        if (_summaryRoot != null) _summaryRoot.Text = $"灵根　{_selected?.Name ?? "未选择"}";
        if (_summaryStage != null)
            _summaryStage.Text = $"修为　{_config.Cultivation.StageAt(_stageIndex)?.DisplayName ?? "未知"}";
        if (_summaryLook != null)
            _summaryLook.Text = $"形象　{CurrentGender()} · {CurrentHair()}";
        UpdateStatsPanel();
        if (_summaryGear == null) return;

        var lines = new List<string>();
        foreach (EquipmentSlot slot in new[]
                 {
                     EquipmentSlot.Armor, EquipmentSlot.Legs, EquipmentSlot.Boots,
                     EquipmentSlot.Gloves, EquipmentSlot.Pouch,
                 })
        {
            EquippedItem? item = RunState.SelectedLoadout.Get(slot);
            lines.Add($"{EquipmentText.SlotName(slot)}　{item?.Config.Name ?? "—"}");
        }
        WeaponConfig? weapon = _config.WeaponById(RunState.SelectedWeaponId);
        lines.Add($"兵器　{weapon?.Name ?? "空手"}");
        _summaryGear.Text = string.Join("\n", lines);
    }

    /// <summary>人物属性常显：按当前灵根、境界与装备估算，天赋取「寻常」。</summary>
    private void UpdateStatsPanel()
    {
        if (_summaryStats == null) return;

        var probe = new CultivationState
        {
            StageIndex = _stageIndex,
            Talent = 1f,
            SpiritRootId = _selected?.Id ?? "",
            WeaponId = RunState.SelectedWeaponId,
            Appearance = RunState.SelectedAppearance ?? new AppearanceState(),
        };
        foreach (EquippedItem item in RunState.SelectedLoadout.Items) probe.Loadout.Set(item);

        PlayerStats stats = PlayerStats.Build(_config, _selected, probe);
        _summaryStats.Text =
            $"气血 {stats.MaxHealth}　　灵力 {stats.MaxSpirit:0}\n" +
            $"移速 {stats.MoveSpeedPoints:0}　　暴击 {stats.CritRate * 100f:0}%\n" +
            $"减伤 {stats.DamageReduction * 100f:0}%　　伤害 ×{stats.DamageMultiplier:0.00}";
    }

    private void StartGame()
    {
        if (_selected != null) RunState.SelectedSpiritRootId = _selected.Id;
        RunState.SelectedStageIndex = _stageIndex;
        SyncAppearance();
        RunState.ContinueRequested = false;
        GetTree().ChangeSceneToFile(GameScenePath);
    }

    private void ContinueGame()
    {
        RunState.ContinueRequested = true;
        GetTree().ChangeSceneToFile(GameScenePath);
    }

    private Label MakeSummaryLabel()
    {
        Label label = MakeLabel("", 11, new Color(Palette.Ink, 0.64f));
        label.HorizontalAlignment = HorizontalAlignment.Left;
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        return label;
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

    private Button MakeMenuButton(string text, float width = 200f)
    {
        var button = new Button
        {
            Text = text,
            CustomMinimumSize = new Vector2(width, 42f),
        };
        button.AddThemeFontOverride("font", _font);
        button.AddThemeFontSizeOverride("font_size", 17);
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

    private static StyleBoxFlat MakePanelStyle(float alpha)
    {
        var style = new StyleBoxFlat
        {
            BgColor = new Color(0.95f, 0.92f, 0.84f, alpha),
            BorderColor = new Color(Palette.Ink, 0.26f),
            ShadowColor = new Color(Palette.Ink, 0.08f),
            ShadowSize = 9,
        };
        style.SetCornerRadiusAll(13);
        style.SetBorderWidthAll(1);
        return style;
    }

    private static StyleBoxFlat MakeInsetStyle()
    {
        var style = new StyleBoxFlat
        {
            BgColor = new Color(Palette.Ink, 0.045f),
            BorderColor = new Color(Palette.Ink, 0.14f),
        };
        style.SetCornerRadiusAll(9);
        style.SetBorderWidthAll(1);
        return style;
    }

    private static StyleBoxFlat MakeButtonStyle(bool hover)
    {
        var style = new StyleBoxFlat
        {
            BgColor = hover
                ? new Color(0.96f, 0.93f, 0.85f, 0.98f)
                : new Color(0.96f, 0.93f, 0.85f, 0.72f),
            BorderColor = hover
                ? new Color(Palette.Cinnabar, 0.95f)
                : new Color(Palette.Ink, 0.32f),
            ShadowColor = new Color(Palette.Cinnabar, 0.15f),
            ShadowSize = hover ? 8 : 0,
        };
        style.SetCornerRadiusAll(8);
        style.SetBorderWidthAll(hover ? 2 : 1);
        style.SetContentMarginAll(8);
        return style;
    }

    private static StyleBoxFlat MakeRootSelectedStyle(Color accent)
    {
        var style = new StyleBoxFlat
        {
            BgColor = new Color(0.97f, 0.94f, 0.86f, 0.98f),
            BorderColor = new Color(accent, 0.95f),
            ShadowColor = new Color(accent, 0.20f),
            ShadowSize = 8,
        };
        style.SetCornerRadiusAll(8);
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
        style.SetCornerRadiusAll(8);
        style.SetBorderWidthAll(2);
        style.SetContentMarginAll(8);
        return style;
    }

    public override void _Draw()
    {
        Vector2 size = Size;
        var moon = new Vector2(size.X * 0.5f, 60f);
        DrawCircle(moon, 96f, new Color(Palette.Ink, 0.025f));
        DrawArc(moon, 96f, 0f, Mathf.Tau, 96, new Color(Palette.Ink, 0.07f), 1.5f, true);

        Text("墨 影 仙 途", new Vector2(0f, 64f), 44, new Color(Palette.Ink, 0.92f),
            HorizontalAlignment.Center, size.X);
        Text("一纸水墨 · 半卷仙途", new Vector2(0f, 94f), 15,
            new Color(Palette.Ink, 0.52f), HorizontalAlignment.Center, size.X);

        DrawLine(new Vector2(size.X * 0.5f - 210f, 106f), new Vector2(size.X * 0.5f - 140f, 106f),
            new Color(Palette.Ink, 0.24f), 1.5f, true);
        DrawLine(new Vector2(size.X * 0.5f + 140f, 106f), new Vector2(size.X * 0.5f + 210f, 106f),
            new Color(Palette.Ink, 0.24f), 1.5f, true);

        Text("ESC · 游戏中暂停并确认退出", new Vector2(0f, size.Y - 22f), 11,
            new Color(Palette.Ink, 0.34f), HorizontalAlignment.Center, size.X);
    }

    private void EnsurePreviewStyles()
    {
        if (_previewPanel != null) return;
        _previewPanel = new StyleBoxFlat
        {
            BgColor = new Color(0.95f, 0.92f, 0.84f, 0.55f),
            BorderColor = new Color(Palette.Ink, 0.22f),
        };
        _previewPanel.SetCornerRadiusAll(10);
        _previewPanel.SetBorderWidthAll(1);
        _previewInner = new StyleBoxFlat { BgColor = new Color(Palette.Ink, 0.04f) };
        _previewInner.SetCornerRadiusAll(8);
    }

    /// <summary>常驻人物形象：随装备、灵根与外观实时变化。</summary>
    private void DrawCharacterPreview(Control preview)
    {
        EnsurePreviewStyles();
        Vector2 size = preview.Size;
        if (size.X < 8f || size.Y < 8f) return;

        AppearanceState look = RunState.SelectedAppearance ?? new AppearanceState();
        Color aura = _selected?.Color ?? Palette.Jade;

        preview.DrawStyleBox(_previewPanel!, new Rect2(Vector2.Zero, size));
        preview.DrawStyleBox(_previewInner!, new Rect2(10f, 34f, size.X - 20f, size.Y - 62f));
        CanvasText(preview, "当 前 形 象", new Vector2(0f, 24f), 12, new Color(Palette.Ink, 0.7f),
            HorizontalAlignment.Center, size.X);

        // 人物放在形象框中线偏左，并整体上移，右侧留出兵器展示位。
        var feet = new Vector2(size.X * 0.42f, size.Y - 92f);
        var chest = feet + new Vector2(0f, -52f);
        preview.DrawCircle(chest, 62f, new Color(aura, 0.06f));
        preview.DrawCircle(chest, 40f, new Color(aura, 0.10f));

        const float scale = 3.0f;
        float bob = Mathf.Sin(_previewTime * 2f) * 1.5f;
        preview.DrawSetTransform(feet + new Vector2(0f, bob), 0f, new Vector2(scale, scale));
        CharacterArt.DrawBody(preview, look, _config, RunState.SelectedLoadout, _previewTime, 0f, true);
        preview.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);

        preview.DrawEllipse(feet + new Vector2(0f, 3f), 20f, 5f,
            new Color(0.1f, 0.1f, 0.1f, 0.14f), true, -1f, true);

        // 兵器独立陈列在人物右侧，不再贴附于形象。
        WeaponConfig? weapon = _config.WeaponById(RunState.SelectedWeaponId);
        if (weapon != null)
        {
            var weaponOrigin = new Vector2(size.X * 0.76f, size.Y - 108f);
            // 弓本身竖置成形；剑、刀、锤、棍统一旋转为竖置展示。
            float angle = weapon.Category == "bow" ? 0f : -Mathf.Pi * 0.5f;
            WeaponVisuals.DrawWeapon(preview, weaponOrigin, angle, 1.0f,
                weapon.Category, weapon.Tint, 0f);
            CanvasText(preview, "兵 器", new Vector2(size.X * 0.60f, size.Y - 156f), 10,
                new Color(Palette.Ink, 0.42f), HorizontalAlignment.Center, size.X * 0.34f);
        }
    }

    private void Text(string content, Vector2 position, int fontSize, Color color,
        HorizontalAlignment alignment = HorizontalAlignment.Left, float width = -1f)
    {
        DrawString(_font, position, content, alignment, width, fontSize, color);
    }

    private void CanvasText(CanvasItem canvas, string content, Vector2 position, int fontSize, Color color,
        HorizontalAlignment alignment = HorizontalAlignment.Left, float width = -1f)
    {
        canvas.DrawString(_font, position, content, alignment, width, fontSize, color);
    }
}
