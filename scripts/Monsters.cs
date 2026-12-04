using System.Collections.Generic;
using Godot;

namespace InkArcher;

/// <summary>妖兽运行时配置：由 res://assets/enemies 下的资源转换而来，并叠加界面里的调整。</summary>
public sealed class EnemyConfig
{
    public string Id = "enemy";
    public string Name = "墨魇";
    public string Description = "";
    public string RealmId = "qi";
    public int Tier = 1;
    public string Shape = "blob";
    public Color BodyColor = new("#1A1C1A");
    public Color AccentColor = new("#C8402F");
    public float Scale = 1f;
    public float HealthMul = 1f;
    public float DamageMul = 1f;
    public float SpeedMul = 1f;
    public float Weight = 1f;

    public static EnemyConfig Default => new();
}

/// <summary>妖兽数值与体型的界面调整，保存到 user://monsters.json。</summary>
public static class EnemyTuningStore
{
    public const string SavePath = "user://monsters.json";

    public static readonly string[] RealmIds = { "qi", "foundation", "core", "nascent" };

    public static readonly string[] ShapeIds = { "blob", "beast", "ghost", "wraith" };

    public static string ShapeName(string shape) => shape switch
    {
        "beast" => "四足妖兽",
        "ghost" => "游魂鬼影",
        "wraith" => "幽影煞体",
        _ => "墨团妖形",
    };

    public static string RealmName(string realmId) => realmId switch
    {
        "qi" => "练气",
        "foundation" => "筑基",
        "core" => "结丹",
        "nascent" => "元婴",
        _ => "未定",
    };

    public static void Apply(List<EnemyConfig> enemies)
    {
        if (!FileAccess.FileExists(SavePath)) return;
        using FileAccess? file = FileAccess.Open(SavePath, FileAccess.ModeFlags.Read);
        if (file == null) return;

        using var json = new Json();
        if (json.Parse(file.GetAsText()) != Error.Ok) return;
        if (json.Data.VariantType != Variant.Type.Dictionary) return;

        var root = json.Data.AsGodotDictionary();
        foreach (EnemyConfig enemy in enemies)
        {
            if (!root.ContainsKey(enemy.Id)) continue;
            if (root[enemy.Id].VariantType != Variant.Type.Dictionary) continue;
            var dict = root[enemy.Id].AsGodotDictionary();
            enemy.HealthMul = Mathf.Clamp(ReadFloat(dict, "hp", enemy.HealthMul), 0.2f, 4f);
            enemy.DamageMul = Mathf.Clamp(ReadFloat(dict, "damage", enemy.DamageMul), 0.2f, 4f);
            enemy.SpeedMul = Mathf.Clamp(ReadFloat(dict, "speed", enemy.SpeedMul), 0.2f, 3f);
            enemy.Scale = Mathf.Clamp(ReadFloat(dict, "scale", enemy.Scale), 0.6f, 2.2f);
            if (dict.ContainsKey("shape"))
            {
                int shape = Mathf.Clamp(dict["shape"].AsInt32(), 0, ShapeIds.Length - 1);
                enemy.Shape = ShapeIds[shape];
            }
        }
    }

    public static void Save(IEnumerable<EnemyConfig> enemies)
    {
        var root = new Godot.Collections.Dictionary();
        foreach (EnemyConfig enemy in enemies)
        {
            int shape = System.Array.IndexOf(ShapeIds, enemy.Shape);
            root[enemy.Id] = new Godot.Collections.Dictionary
            {
                ["hp"] = (double)enemy.HealthMul,
                ["damage"] = (double)enemy.DamageMul,
                ["speed"] = (double)enemy.SpeedMul,
                ["scale"] = (double)enemy.Scale,
                ["shape"] = Mathf.Max(0, shape),
            };
        }

        using FileAccess? file = FileAccess.Open(SavePath, FileAccess.ModeFlags.Write);
        if (file == null)
        {
            GD.PushError($"无法写入妖兽配置：{SavePath}");
            return;
        }
        file.StoreString(Json.Stringify(root, "\t"));
    }

    public static void ResetToFileDefaults()
    {
        if (FileAccess.FileExists(SavePath)) DirAccess.RemoveAbsolute(SavePath);
    }

    private static float ReadFloat(Godot.Collections.Dictionary dict, string key, float fallback) =>
        dict.ContainsKey(key) ? dict[key].AsSingle() : fallback;
}

/// <summary>妖兽剪影绘制：场上与大厅图鉴共用同一套形状。</summary>
public static class MonsterArt
{
    /// <summary>在指定原点绘制妖兽，zoom 用于图鉴放大展示。</summary>
    public static void DrawBody(CanvasItem canvas, EnemyConfig kind, float time,
        Vector2 origin = default, float zoom = 1f)
    {
        Color body = kind.BodyColor;
        float bob = Mathf.Sin(time * 2.1f) * 2.2f;
        float scale = Mathf.Max(0.1f, kind.Scale * zoom);
        canvas.DrawSetTransform(origin + new Vector2(0f, bob), 0f, new Vector2(scale, scale));

        switch (kind.Shape)
        {
            case "beast":
                DrawBeast(canvas, kind, body);
                break;
            case "ghost":
                DrawGhost(canvas, kind, body);
                break;
            case "wraith":
                DrawWraith(canvas, kind, body);
                break;
            default:
                DrawBlob(canvas, body);
                break;
        }
    }

    /// <summary>墨团：最初的墨魇形态。</summary>
    private static void DrawBlob(CanvasItem c, Color ink)
    {
        c.DrawCircle(new Vector2(0f, 0f), 15f, ink);
        c.DrawCircle(new Vector2(-9f, 2f), 10f, ink);
        c.DrawCircle(new Vector2(9f, 2f), 10f, ink);
        c.DrawCircle(new Vector2(0f, -8f), 10f, ink);
        c.DrawCircle(new Vector2(-4f, 8f), 7f, ink);
        c.DrawCircle(new Vector2(5f, 7f), 7f, ink);
        c.DrawArc(new Vector2(0f, 0f), 15f, 0f, Mathf.Tau, 28,
            new Color(0.27f, 0.29f, 0.28f, 0.28f), 2f, true);
    }

    /// <summary>四足妖兽：粗壮身躯、前扑的头颅与尾影。</summary>
    private static void DrawBeast(CanvasItem c, EnemyConfig kind, Color ink)
    {
        var accent = new Color(kind.AccentColor, 0.55f);
        c.DrawEllipse(new Vector2(2f, 1f), 21f, 12f, ink, true, -1f, true);
        c.DrawEllipse(new Vector2(-16f, -5f), 10f, 9f, ink, true, -1f, true);
        // 耳
        c.DrawColoredPolygon(new[]
        {
            new Vector2(-21f, -12f), new Vector2(-17f, -18f), new Vector2(-13f, -11f),
        }, ink);
        // 四肢
        foreach (float x in new[] { -12f, 12f })
        {
            c.DrawLine(new Vector2(x, 8f), new Vector2(x, 17f), ink, 4f, true);
            c.DrawLine(new Vector2(x + 5f, 9f), new Vector2(x + 5f, 17f), ink, 3.4f, true);
        }
        // 尾
        c.DrawLine(new Vector2(21f, 0f), new Vector2(30f, -8f), new Color(ink, 0.8f), 3f, true);
        // 脊背灵纹
        c.DrawArc(new Vector2(2f, 1f), 18f, -2.5f, -1.1f, 12, accent, 2f, true);
    }

    /// <summary>游魂：上宽下散、飘带状的鬼影。</summary>
    private static void DrawGhost(CanvasItem c, EnemyConfig kind, Color ink)
    {
        var accent = new Color(kind.AccentColor, 0.5f);
        c.DrawColoredPolygon(new[]
        {
            new Vector2(-12f, -12f), new Vector2(12f, -12f), new Vector2(14f, 4f),
            new Vector2(8f, 14f), new Vector2(2f, 9f), new Vector2(-4f, 16f),
            new Vector2(-9f, 8f), new Vector2(-14f, 4f),
        }, ink);
        c.DrawCircle(new Vector2(0f, -9f), 12f, ink);
        // 飘散下摆
        for (int i = 0; i < 3; i++)
        {
            float sway = Mathf.Sin(kind.Scale * 0f + i * 1.7f) * 3f;
            c.DrawLine(new Vector2(-8f + i * 8f, 6f), new Vector2(-10f + i * 9f + sway, 20f),
                new Color(ink, 0.35f), 2.6f, true);
        }
        c.DrawArc(new Vector2(0f, -9f), 12f, 0.4f, 2.7f, 16, accent, 1.8f, true);
    }

    /// <summary>幽影：细长身形、两只利爪。</summary>
    private static void DrawWraith(CanvasItem c, EnemyConfig kind, Color ink)
    {
        var accent = new Color(kind.AccentColor, 0.5f);
        c.DrawEllipse(new Vector2(0f, -2f), 10f, 17f, ink, true, -1f, true);
        c.DrawCircle(new Vector2(0f, -16f), 9f, ink);
        // 爪
        c.DrawLine(new Vector2(-9f, -2f), new Vector2(-19f, 6f), new Color(ink, 0.9f), 3f, true);
        c.DrawLine(new Vector2(9f, -2f), new Vector2(19f, 6f), new Color(ink, 0.9f), 3f, true);
        c.DrawLine(new Vector2(-19f, 6f), new Vector2(-22f, 12f), new Color(ink, 0.7f), 2f, true);
        c.DrawLine(new Vector2(19f, 6f), new Vector2(22f, 12f), new Color(ink, 0.7f), 2f, true);
        // 破碎下摆
        c.DrawColoredPolygon(new[]
        {
            new Vector2(-8f, 12f), new Vector2(8f, 12f), new Vector2(5f, 22f),
            new Vector2(0f, 16f), new Vector2(-5f, 23f),
        }, new Color(ink, 0.85f));
        c.DrawArc(new Vector2(0f, -2f), 15f, -1.2f, 1.2f, 12, accent, 1.8f, true);
    }
}
