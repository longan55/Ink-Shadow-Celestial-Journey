using Godot;

namespace InkArcher;

/// <summary>地面上的兵器：靠近后按 E 拾取，装备并替换当前兵器。</summary>
public partial class WeaponPickup : Area2D
{
    public WeaponConfig Weapon = null!;
    public Main Game = null!;
    public bool Collected { get; private set; }

    private static readonly Font UiFont = new SystemFont
    {
        FontNames = new[] { "Microsoft YaHei UI", "Microsoft YaHei", "SimHei", "Noto Sans CJK SC" },
    };

    private float _time;
    private bool _playerNear;

    public override void _Ready()
    {
        CollisionLayer = 1u << 3;
        CollisionMask = 1u << 0;
        Monitoring = true;
        ZIndex = 6;

        AddChild(new CollisionShape2D
        {
            Shape = new CircleShape2D { Radius = 24f },
        });

        _time = GD.Randf() * Mathf.Tau;
    }

    public override void _PhysicsProcess(double delta)
    {
        _time += (float)delta;
        if (Game != null && Game.Player != null)
        {
            _playerNear = Game.Player.Alive
                          && GlobalPosition.DistanceTo(Game.Player.GlobalPosition) <= Main.PickupRange;
        }
        QueueRedraw();
    }

    public void Collect(Player player)
    {
        if (Collected) return;
        Collected = true;

        WeaponConfig? previous = player.CurrentWeapon;
        player.EquipWeapon(Weapon);

        FloatingText.Spawn(Game.FxLayer, GlobalPosition + new Vector2(0f, -34f),
            $"拾取 · {Weapon.Name}", Palette.Cinnabar, 18);
        InkBurst.Spawn(Game.FxLayer, GlobalPosition, Weapon.Tint, 12, 0.9f);

        if (previous != null && previous != Weapon)
        {
            Vector2 dropPosition = player.GlobalPosition - player.AimDirection * 38f;
            Game.SpawnWeaponPickup(previous, dropPosition);
            FloatingText.Spawn(Game.FxLayer, dropPosition + new Vector2(0f, -28f),
                $"换下 · {previous.Name}", new Color(Palette.Ink, 0.6f), 14);
        }

        Game.OnPickupRemoved(this);
        QueueFree();
    }

    public override void _Draw()
    {
        float bob = Mathf.Sin(_time * 2.2f) * 3.5f;
        Vector2 center = new(0f, bob - 2f);

        // 地面墨影
        DrawEllipse(new Vector2(0f, 18f), 22f, 7f, new Color(0.14f, 0.15f, 0.14f, 0.16f), true, -1f, true);

        // 灵光
        float pulse = 0.5f + 0.5f * Mathf.Sin(_time * 2.6f);
        float glow = _playerNear ? 0.45f + 0.35f * pulse : 0.14f + 0.08f * pulse;
        DrawCircle(center, 28f, new Color(Weapon.Tint, glow * 0.22f));
        DrawArc(center, 24f, 0f, Mathf.Tau, 32, new Color(Weapon.Tint, glow), 1.6f, true);

        // 悬浮兵器
        WeaponVisuals.DrawWeapon(this, center, -0.55f + Mathf.Sin(_time * 1.3f) * 0.08f, 0.72f,
            Weapon.Category, Weapon.Tint, _playerNear ? 0.5f + 0.3f * pulse : 0.12f);

        if (!_playerNear) return;

        // 拾取提示
        var strip = new Rect2(-82f, -52f, 164f, 26f);
        DrawRect(strip, new Color(0.95f, 0.92f, 0.85f, 0.92f));
        DrawRect(strip, new Color(Palette.Ink, 0.35f), false, 1.4f, true);
        DrawString(UiFont, new Vector2(-82f, -33f), $"E  拾取 · {Weapon.Name}",
            HorizontalAlignment.Center, 164f, 14, new Color(Palette.Ink, 0.9f));
    }
}
