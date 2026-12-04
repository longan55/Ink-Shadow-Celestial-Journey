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
    public CultivationState Progress = null!;
    public Node2D ProjectileLayer = null!;
    public Node2D FxLayer = null!;
    public readonly List<Enemy> Enemies = new();
    public readonly List<WeaponPickup> Pickups = new();
    public readonly List<SpiritOrb> Orbs = new();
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
    private float _reinforceTimer = 3f;
    private float _savedSpirit = -1f;

    public bool IsPlayerAlive => Player != null && Player.Health > 0;

    /// <summary>场上目标妖兽数量：随境界推进缓慢增加。</summary>
    private int TargetEnemyCount => 7 + Mathf.Min(5, Progress.StageIndex / 3);

    public override void _Ready()
    {
        _rng.Randomize();
        Config = GameConfig.Load();
        Progress = ResolveProgress();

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
            Progress = Progress,
            Stats = PlayerStats.Build(Config, root, Progress),
            ZIndex = 10,
        };
        Player.GlobalPosition = MapSize / 2f;
        _entityLayer.AddChild(Player);

        if (_savedSpirit >= 0f)
        {
            Player.Spirit = Mathf.Clamp(_savedSpirit, 0f, Player.Stats.MaxSpirit);
        }
        if (!string.IsNullOrEmpty(Progress.WeaponId))
        {
            WeaponConfig? savedWeapon = Config.WeaponById(Progress.WeaponId);
            if (savedWeapon != null) Player.EquipWeapon(savedWeapon);
        }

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

        var devLayer = new CanvasLayer { Name = "DevLayer", Layer = 30 };
        AddChild(devLayer);
        devLayer.AddChild(new DevConsole { Name = "DevConsole", Player = Player });

        SpawnStartingPickups();

        for (int i = 0; i < TargetEnemyCount; i++) SpawnEnemy();
        _orbTimer = _rng.RandfRange(Config.Cultivation.OrbSpawnMin, Config.Cultivation.OrbSpawnMax);
        SpawnSpiritOrb();
        SpawnSpiritOrb();

        Input.MouseMode = Input.MouseModeEnum.Hidden;
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;

        for (int i = _respawnTimers.Count - 1; i >= 0; i--)
        {
            _respawnTimers[i] -= dt;
            if (_respawnTimers[i] <= 0f)
            {
                _respawnTimers.RemoveAt(i);
                SpawnEnemy();
            }
        }

        // 数量随境界缓慢提升：未达标时定期补充，不会瞬间刷满。
        _reinforceTimer -= dt;
        if (_reinforceTimer <= 0f)
        {
            _reinforceTimer = 4.5f;
            if (Enemies.Count < TargetEnemyCount) SpawnEnemy();
        }

        if (Player != null && Player.Alive && Config.Cultivation.OrbMax > 0)
        {
            _orbTimer -= dt;
            if (_orbTimer <= 0f)
            {
                _orbTimer = _rng.RandfRange(Config.Cultivation.OrbSpawnMin, Config.Cultivation.OrbSpawnMax);
                if (Orbs.Count < Config.Cultivation.OrbMax) SpawnSpiritOrb();
            }
        }

        if (_deathTimer > 0f)
        {
            _deathTimer -= dt;
            if (_deathTimer <= 0f)
            {
                Player.ApplyDeathReset();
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
        StageConfig stage = ChooseEnemyStage();
        var enemy = new Enemy
        {
            Name = "Enemy",
            Game = this,
            ZIndex = 5,
        };
        enemy.Setup(this, stage, ChooseEnemyKind(stage));
        enemy.Position = position;
        _entityLayer.AddChild(enemy);
        Enemies.Add(enemy);

        InkBurst.Spawn(FxLayer, position, Palette.Ink, 8, 0.9f);
    }

    /// <summary>怪物境界略微滞后于玩家：多为低一小境界，晋级后能稳压一头。</summary>
    private StageConfig ChooseEnemyStage()
    {
        StageConfig current = Progress.Stage(Config);
        int end = Config.Cultivation.RealmEnd(current.RealmId);
        int floor = Mathf.Max(0, Progress.StageIndex - 2);

        float roll = _rng.Randf();
        int offset = roll < 0.5f ? -1 : roll < 0.82f ? 0 : 1;
        int index = Mathf.Clamp(Progress.StageIndex + offset, floor, end);
        return Config.Cultivation.StageAt(index) ?? current;
    }

    /// <summary>在该境界的妖兽里按权重随机挑选一种。</summary>
    private EnemyConfig ChooseEnemyKind(StageConfig stage)
    {
        EnemyConfig? picked = null;
        float total = 0f;
        foreach (EnemyConfig kind in Config.Enemies)
        {
            if (kind.RealmId != stage.RealmId) continue;
            total += Mathf.Max(0.01f, kind.Weight);
        }

        if (total <= 0f)
            return Config.Enemies.Count > 0 ? Config.Enemies[0] : EnemyConfig.Default;

        float roll = _rng.RandfRange(0f, total);
        foreach (EnemyConfig kind in Config.Enemies)
        {
            if (kind.RealmId != stage.RealmId) continue;
            picked = kind;
            roll -= Mathf.Max(0.01f, kind.Weight);
            if (roll <= 0f) break;
        }
        return picked ?? EnemyConfig.Default;
    }

    private void SpawnSpiritOrb()
    {
        if (Player == null || Config.Cultivation.OrbMax <= 0) return;

        Vector2 position = RandomPointAwayFromPlayer(180f);
        float cap = Mathf.Max(1f, Player.Stats.MaxSpirit);
        float baseValue = cap * Config.Cultivation.OrbSpiritPct;
        float value = baseValue * _rng.RandfRange(0.8f, 1.2f);
        float ratio = value / Mathf.Max(0.01f, baseValue);
        float lifetime = Config.Cultivation.OrbLifetime * Mathf.Clamp(ratio, 0.6f, 1.6f);

        var orb = new SpiritOrb { Name = "SpiritOrb" };
        orb.Setup(this, value, lifetime, Player.ElementTint);
        orb.Position = position;
        _entityLayer.AddChild(orb);
        Orbs.Add(orb);
    }

    public void OnOrbRemoved(SpiritOrb orb)
    {
        Orbs.Remove(orb);
    }

    private void SpawnStartingPickups()
    {
        Vector2 center = MapSize / 2f;
        SpawnPickupById("sword_qi", center + new Vector2(-210f, -100f));
        SpawnPickupById("dao_qi", center + new Vector2(210f, -100f));
        SpawnPickupById("hammer_qi", center + new Vector2(-250f, 130f));
        SpawnPickupById("staff_qi", center + new Vector2(250f, 130f));
        SpawnPickupById("bow_qi", center + new Vector2(0f, 230f));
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

    private CultivationState ResolveProgress()
    {
        if (RunState.ContinueRequested && SaveService.TryLoad(Config, out CultivationState loaded, out float spirit))
        {
            RunState.ContinueRequested = false;
            _savedSpirit = spirit;
            return loaded;
        }

        RunState.ContinueRequested = false;
        float talent = (float)GD.RandRange(Config.Cultivation.TalentMin, Config.Cultivation.TalentMax);
        var fresh = new CultivationState
        {
            StageIndex = Mathf.Clamp(RunState.SelectedStageIndex, 0,
                Mathf.Max(0, Config.Cultivation.Stages.Count - 1)),
            Exp = 0f,
            Talent = talent,
            SpiritRootId = RunState.SelectedSpiritRootId,
            WeaponId = RunState.SelectedWeaponId,
            Appearance = RunState.SelectedAppearance.Clone(),
        };
        foreach (EquippedItem item in RunState.SelectedLoadout.Items) fresh.Loadout.Set(item);
        return fresh;
    }

    private SpiritRootConfig ResolveSpiritRoot()
    {
        string rootId = string.IsNullOrEmpty(Progress.SpiritRootId)
            ? RunState.SelectedSpiritRootId
            : Progress.SpiritRootId;
        SpiritRootConfig? chosen = Config.SpiritRootById(rootId);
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

        if (Player != null && Player.Alive)
        {
            float reward = Player.Stats.MaxSpirit * Config.Cultivation.KillSpiritPct
                           * _rng.RandfRange(0.8f, 1.2f);
            Player.GainSpirit(reward);
            Player.OnEnemyKilled();
            Player.TryDropEquipment();
        }
    }

    public override void _ExitTree()
    {
        if (Player != null && IsInstanceValid(Player)) Player.SaveProgress();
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
