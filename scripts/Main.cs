using System.Collections.Generic;
using Godot;

namespace InkArcher;

/// <summary>游戏入口：搭建地图、玩家、敌人、相机与界面。</summary>
public partial class Main : Node2D
{
    public static readonly Vector2 MapSize = new(2600f, 1800f);
    public const float PickupRange = 72f;

    public GameConfig Config = null!;
    public Player Player = null!;
    public Hud Hud = null!;
    public Node2D ProjectileLayer = null!;
    public Node2D FxLayer = null!;
    public readonly List<Enemy> Enemies = new();
    public readonly List<WeaponPickup> Pickups = new();
    public readonly List<SpiritOrb> SpiritOrbs = new();
    public int Kills;

    private Camera2D _camera = null!;
    private Node2D _entityLayer = null!;
    private Reticle _reticle = null!;
    private readonly RandomNumberGenerator _rng = new();
    private readonly List<float> _respawnTimers = new();
    private float _shakeTime;
    private float _shakePower;
    private float _deathTimer = -1f;
    private float _orbTimer = 2.5f;

    public bool IsPlayerAlive => Player != null && Player.Health > 0;

    public override void _Ready()
    {
        _rng.Randomize();
        Config = GameConfig.Load();

        var paper = InkPaper.Create(MapSize);
        paper.ZIndex = -100;
        AddChild(paper);

        var map = new InkMap { Name = "InkMap", MapSize = MapSize, ZIndex = -90 };
        AddChild(map);

        _entityLayer = new Node2D { Name = "Entities", ZIndex = 0 };
        AddChild(_entityLayer);

        ProjectileLayer = new Node2D { Name = "Projectiles", ZIndex = 20 };
        AddChild(ProjectileLayer);

        FxLayer = new Node2D { Name = "Fx", ZIndex = 40 };
        AddChild(FxLayer);

        SpiritRootConfig root = ResolveSpiritRoot();
        Player = new Player
        {
            Name = "Player",
            Config = Config,
            Game = this,
            Root = root,
            Stats = PlayerStats.Build(Config, root),
            ZIndex = 10,
        };
        Player.GlobalPosition = MapSize / 2f;
        _entityLayer.AddChild(Player);

        _camera = new Camera2D
        {
            PositionSmoothingEnabled = true,
            PositionSmoothingSpeed = 7f,
            LimitLeft = 0,
            LimitTop = 0,
            LimitRight = (int)MapSize.X,
            LimitBottom = (int)MapSize.Y,
        };
        Player.AddChild(_camera);
        _camera.MakeCurrent();

        var hudLayer = new CanvasLayer { Name = "HudLayer", Layer = 10 };
        AddChild(hudLayer);
        Hud = new Hud
        {
            Name = "Hud",
            Game = this,
            Player = Player,
        };
        hudLayer.AddChild(Hud);

        _reticle = new Reticle { Name = "Reticle", Player = Player, ZIndex = 60 };
        FxLayer.AddChild(_reticle);

        var pauseLayer = new CanvasLayer { Name = "PauseLayer", Layer = 20 };
        AddChild(pauseLayer);
        pauseLayer.AddChild(new PauseMenu { Name = "PauseMenu" });

        SpawnStartingPickups();

        for (int i = 0; i < 3; i++) SpawnSpiritOrb();
        for (int i = 0; i < 8; i++) SpawnEnemy();

        Input.MouseMode = Input.MouseModeEnum.Hidden;
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;

        // 灵力球定时随机刷新，数量达到上限后暂停生成。
        _orbTimer -= dt;
        if (_orbTimer <= 0f)
        {
            _orbTimer = Config.OrbSpawnInterval * _rng.RandfRange(0.85f, 1.2f);
            if (SpiritOrbs.Count < Config.OrbMaxCount) SpawnSpiritOrb();
        }

        for (int i = _respawnTimers.Count - 1; i >= 0; i--)
        {
            _respawnTimers[i] -= dt;
            if (_respawnTimers[i] <= 0f)
            {
                _respawnTimers.RemoveAt(i);
                SpawnEnemy();
            }
        }

        if (_deathTimer > 0f)
        {
            _deathTimer -= dt;
            if (_deathTimer <= 0f)
            {
                Player.ResetForRespawn(MapSize / 2f);
                _camera.ResetSmoothing();
            }
        }

        if (_shakeTime > 0f)
        {
            _shakeTime -= dt;
            _shakePower = Mathf.Lerp(_shakePower, 0f, dt * 12f);
            _camera.Offset = new Vector2(
                (float)GD.RandRange(-1.0, 1.0),
                (float)GD.RandRange(-1.0, 1.0)) * _shakePower;
        }
        else if (_camera.Offset != Vector2.Zero)
        {
            _camera.Offset = Vector2.Zero;
        }

        _reticle.GlobalPosition = GetGlobalMousePosition();
    }

    public void SpawnEnemy()
    {
        Vector2 position = RandomPointAwayFromPlayer(430f);
        var enemy = new Enemy
        {
            Name = "Enemy",
            Game = this,
            ZIndex = 5,
        };
        enemy.Position = position;
        _entityLayer.AddChild(enemy);
        Enemies.Add(enemy);

        InkBurst.Spawn(FxLayer, position, Palette.Ink, 8, 0.9f);
    }

    private void SpawnStartingPickups()
    {
        Vector2 center = MapSize / 2f;
        SpawnPickupById("sword", center + new Vector2(-210f, -100f));
        SpawnPickupById("dao", center + new Vector2(210f, -100f));
        SpawnPickupById("hammer", center + new Vector2(-250f, 130f));
        SpawnPickupById("staff", center + new Vector2(250f, 130f));
        SpawnPickupById("bow", center + new Vector2(0f, 230f));
    }

    private void SpawnPickupById(string id, Vector2 position)
    {
        WeaponConfig? weapon = Config.WeaponById(id);
        if (weapon != null) SpawnWeaponPickup(weapon, position);
    }

    public void SpawnWeaponPickup(WeaponConfig weapon, Vector2 position)
    {
        var pickup = new WeaponPickup
        {
            Name = "WeaponPickup",
            Weapon = weapon,
            Game = this,
        };
        pickup.Position = position;
        _entityLayer.AddChild(pickup);
        Pickups.Add(pickup);
    }

    /// <summary>按 E 拾取身周最近的一件兵器。</summary>
    public void TryPickupWeapon()
    {
        if (Player == null || !Player.Alive) return;

        WeaponPickup? best = null;
        float bestDistance = PickupRange;
        foreach (WeaponPickup pickup in Pickups)
        {
            if (!IsInstanceValid(pickup) || pickup.Collected) continue;
            float distance = pickup.GlobalPosition.DistanceTo(Player.GlobalPosition);
            if (distance <= bestDistance)
            {
                bestDistance = distance;
                best = pickup;
            }
        }

        best?.Collect(Player);
    }

    public void OnPickupRemoved(WeaponPickup pickup)
    {
        Pickups.Remove(pickup);
    }

    /// <summary>在远离玩家的随机位置生成一颗灵力球。</summary>
    public void SpawnSpiritOrb()
    {
        float value = _rng.RandfRange(Config.OrbValueMin, Config.OrbValueMax);
        float lifetime = Mathf.Clamp(value * Config.OrbLifetimePerPoint,
            Config.OrbMinLifetime, Config.OrbMaxLifetime);

        var orb = new SpiritOrb
        {
            Name = "SpiritOrb",
            Game = this,
            Player = Player,
            Value = value,
            Lifetime = lifetime,
        };
        orb.Position = RandomPointAwayFromPlayer(Config.OrbSpawnMinDistance);
        _entityLayer.AddChild(orb);
        SpiritOrbs.Add(orb);

        InkBurst.Spawn(FxLayer, orb.Position, new Color(Palette.Jade, 0.8f), 6, 0.6f);
    }

    public void OnSpiritOrbRemoved(SpiritOrb orb)
    {
        SpiritOrbs.Remove(orb);
    }

    private SpiritRootConfig ResolveSpiritRoot()
    {
        SpiritRootConfig? chosen = Config.SpiritRootById(RunState.SelectedSpiritRootId);
        if (chosen is { Implemented: true }) return chosen;

        foreach (SpiritRootConfig root in Config.SpiritRoots)
        {
            if (root.Implemented) return root;
        }
        return Config.SpiritRoots[0];
    }

    private Vector2 RandomPointAwayFromPlayer(float minDistance)
    {
        Vector2 position = MapSize / 2f;
        for (int i = 0; i < 60; i++)
        {
            position = new Vector2(
                _rng.RandfRange(140f, MapSize.X - 140f),
                _rng.RandfRange(140f, MapSize.Y - 140f));
            if (position.DistanceTo(Player.GlobalPosition) >= minDistance) break;
        }
        return position;
    }

    public void OnEnemyKilled(Enemy enemy)
    {
        Enemies.Remove(enemy);
        Kills++;
        _respawnTimers.Add(3.5f);
        Player?.OnEnemyKilled();
    }

    public void OnPlayerDied()
    {
        if (_deathTimer > 0f) return;
        _deathTimer = 2.2f;
        Shake(5f);
    }

    public void Shake(float power)
    {
        _shakePower = Mathf.Max(_shakePower, power);
        _shakeTime = Mathf.Max(_shakeTime, 0.18f);
    }
}
