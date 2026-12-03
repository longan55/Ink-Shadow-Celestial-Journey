using Godot;

namespace InkArcher;

/// <summary>飘字：伤害数字、击杀提示。</summary>
public partial class FloatingText : Node2D
{
    private static readonly Font UiFont = new SystemFont
    {
        FontNames = new[] { "Microsoft YaHei UI", "Microsoft YaHei", "SimHei", "Noto Sans CJK SC" },
    };

    public static void Spawn(Node parent, Vector2 position, string text, Color color, int fontSize = 20)
    {
        var label = new Label
        {
            Text = text,
            Position = new Vector2(-80f, -16f),
            Size = new Vector2(160f, 32f),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        label.AddThemeFontOverride("font", UiFont);
        label.AddThemeFontSizeOverride("font_size", fontSize);
        label.AddThemeColorOverride("font_color", color);
        label.AddThemeColorOverride("font_outline_color", new Color(Palette.PaperLight, 0.95f));
        label.AddThemeConstantOverride("outline_size", 5);

        var node = new FloatingText { Position = position, ZIndex = 55 };
        node.AddChild(label);
        parent.AddChild(node);

        var tween = node.CreateTween();
        tween.SetParallel(true);
        tween.TweenProperty(node, "position", position + new Vector2(0f, -48f), 0.85f)
            .SetTrans(Tween.TransitionType.Cubic)
            .SetEase(Tween.EaseType.Out);
        tween.TweenProperty(node, "modulate:a", 0f, 0.65f).SetDelay(0.35f);
        tween.Chain().TweenCallback(Callable.From(() => node.QueueFree()));
    }
}
