using System.Collections.Generic;
using Godot;

namespace InkArcher;

/// <summary>一个大境界下的小境界，含数字等级与全部成长倍率。</summary>
public sealed class StageConfig
{
    public int Order = 1;
    public int Level = 1;
    public string Realm = "练气";
    public string RealmId = "qi";
    public string Stage = "一层";
    public float Scale = 0.16f;
    public float MoveScale = 0.78f;
    public float SpiritCap = 40f;
    public float ExpNext = 80f;

    public string DisplayName => $"{Realm} · {Stage}";
}

/// <summary>修炼全局规则，全部来自 config/weapons.json 的 cultivation 节点。</summary>
public sealed class CultivationConfig
{
    public float TalentMin = 0.8f;
    public float TalentMax = 1.2f;
    public float SpiritToExpRate = 1f;
    public float RegenPerCap = 0.0035f;
    public float KillSpiritPct = 0.06f;
    public float OrbSpiritPct = 0.12f;
    public float NoSpiritDamageMultiplier = 0.65f;
    public float EquipmentDropChance = 0.12f;
    public int OrbMax = 6;
    public float OrbSpawnMin = 5f;
    public float OrbSpawnMax = 9f;
    public float OrbLifetime = 18f;
    public float QualityNormal = 0.60f;
    public float QualityFine = 0.30f;
    public float QualityExcellent = 0.10f;

    public readonly List<StageConfig> Stages = new();

    public StageConfig? StageAt(int index)
    {
        if (Stages.Count == 0) return null;
        return Stages[Mathf.Clamp(index, 0, Stages.Count - 1)];
    }

    public int RealmStart(string realmId)
    {
        for (int i = 0; i < Stages.Count; i++)
        {
            if (Stages[i].RealmId == realmId) return i;
        }
        return 0;
    }

    public int RealmEnd(string realmId)
    {
        for (int i = Stages.Count - 1; i >= 0; i--)
        {
            if (Stages[i].RealmId == realmId) return i;
        }
        return Mathf.Max(0, Stages.Count - 1);
    }
}

/// <summary>跨场景保存的修炼状态：境界、修为、天赋、外观与装备。</summary>
public sealed class CultivationState
{
    public int StageIndex;
    public float Exp;
    public float Talent = 1f;
    public string SpiritRootId = "metal";
    public string WeaponId = "";
    public AppearanceState Appearance = new();
    public readonly EquipmentLoadout Loadout = new();

    public StageConfig Stage(GameConfig config)
        => config.Cultivation.StageAt(StageIndex) ?? new StageConfig();

    public bool IsQiRefining(GameConfig config) => Stage(config).RealmId == "qi";

    public string TalentName => Talent switch
    {
        >= 1.15f => "天纵奇才",
        >= 1.05f => "上佳",
        >= 0.95f => "寻常",
        _ => "下品",
    };

    public CultivationState Clone()
    {
        var copy = new CultivationState
        {
            StageIndex = StageIndex,
            Exp = Exp,
            Talent = Talent,
            SpiritRootId = SpiritRootId,
            WeaponId = WeaponId,
            Appearance = Appearance.Clone(),
        };
        foreach (EquippedItem item in Loadout.Items) copy.Loadout.Set(item);
        return copy;
    }
}

/// <summary>自动存档：每 5 秒、突破、死亡与退出时写入 user://ink_archer_save.json。</summary>
public static class SaveService
{
    public const string SavePath = "user://ink_archer_save.json";

    public static bool HasSave => FileAccess.FileExists(SavePath);

    public static void Save(GameConfig config, CultivationState state, float spirit)
    {
        var root = new Godot.Collections.Dictionary
        {
            ["version"] = 1,
            ["stage"] = state.StageIndex,
            ["exp"] = state.Exp,
            ["spirit"] = spirit,
            ["talent"] = state.Talent,
            ["root"] = state.SpiritRootId,
            ["weapon"] = state.WeaponId,
        };

        var appearance = new Godot.Collections.Dictionary
        {
            ["gender"] = state.Appearance.Gender,
            ["hair"] = state.Appearance.Hair,
            ["color"] = state.Appearance.ColorId,
            ["style"] = state.Appearance.StyleId,
        };
        root["appearance"] = appearance;

        var equipment = new Godot.Collections.Dictionary();
        foreach (EquippedItem item in state.Loadout.Items)
        {
            equipment[item.Config.SlotId] = new Godot.Collections.Dictionary
            {
                ["id"] = item.Config.Id,
                ["quality"] = EquipmentText.QualityKey(item.Quality),
                ["multiplier"] = item.Multiplier,
            };
        }
        root["equipment"] = equipment;

        using FileAccess? file = FileAccess.Open(SavePath, FileAccess.ModeFlags.Write);
        if (file == null)
        {
            GD.PushError($"无法写入存档：{SavePath}");
            return;
        }
        file.StoreString(Json.Stringify(root, "\t"));
    }

    public static bool TryLoad(GameConfig config, out CultivationState state, out float spirit)
    {
        state = new CultivationState();
        spirit = 0f;
        if (!FileAccess.FileExists(SavePath)) return false;

        using FileAccess? file = FileAccess.Open(SavePath, FileAccess.ModeFlags.Read);
        if (file == null) return false;

        using var json = new Json();
        if (json.Parse(file.GetAsText()) != Error.Ok) return false;
        if (json.Data.VariantType != Variant.Type.Dictionary) return false;

        var root = json.Data.AsGodotDictionary();
        int stageCount = config.Cultivation.Stages.Count;
        state.StageIndex = Mathf.Clamp(ReadInt(root, "stage", 0), 0, Mathf.Max(0, stageCount - 1));
        state.Exp = Mathf.Max(0f, ReadFloat(root, "exp", 0f));
        spirit = Mathf.Max(0f, ReadFloat(root, "spirit", 0f));
        state.Talent = Mathf.Clamp(ReadFloat(root, "talent", 1f), config.Cultivation.TalentMin, config.Cultivation.TalentMax);
        state.SpiritRootId = ReadString(root, "root", "metal");
        state.WeaponId = ReadString(root, "weapon", "");

        if (root.ContainsKey("appearance") && root["appearance"].VariantType == Variant.Type.Dictionary)
        {
            var appearance = root["appearance"].AsGodotDictionary();
            state.Appearance.Gender = Validate(config.Appearance.Genders,
                ReadString(appearance, "gender", config.Appearance.DefaultGender), config.Appearance.DefaultGender);
            state.Appearance.Hair = Validate(config.Appearance.Hairs,
                ReadString(appearance, "hair", config.Appearance.DefaultHair), config.Appearance.DefaultHair);
            state.Appearance.ColorId = config.Appearance.ColorById(ReadString(appearance, "color", "")) != null
                ? ReadString(appearance, "color", config.Appearance.DefaultColorId)
                : config.Appearance.DefaultColorId;
            state.Appearance.StyleId = config.Appearance.StyleById(ReadString(appearance, "style", "")) != null
                ? ReadString(appearance, "style", config.Appearance.DefaultStyleId)
                : config.Appearance.DefaultStyleId;
        }

        if (root.ContainsKey("equipment") && root["equipment"].VariantType == Variant.Type.Dictionary)
        {
            var equipment = root["equipment"].AsGodotDictionary();
            foreach (Variant key in equipment.Keys)
            {
                if (equipment[key].VariantType != Variant.Type.Dictionary) continue;
                var entry = equipment[key].AsGodotDictionary();
                EquipmentConfig? template = config.EquipmentById(ReadString(entry, "id", ""));
                if (template == null) continue;

                EquipmentQuality quality = EquipmentText.ParseQuality(ReadString(entry, "quality", "fine"));
                float multiplier = Mathf.Clamp(ReadFloat(entry, "multiplier", 1f), 0.5f, 1.5f);
                state.Loadout.Set(new EquippedItem
                {
                    Config = template,
                    Quality = quality,
                    Multiplier = multiplier,
                });
            }
        }

        return true;
    }

    private static string Validate(List<string> options, string value, string fallback)
        => options.Contains(value) ? value : fallback;

    private static float ReadFloat(Godot.Collections.Dictionary dict, string key, float fallback)
        => dict.ContainsKey(key) ? dict[key].AsSingle() : fallback;

    private static string ReadString(Godot.Collections.Dictionary dict, string key, string fallback)
        => dict.ContainsKey(key) ? dict[key].AsString() : fallback;

    private static int ReadInt(Godot.Collections.Dictionary dict, string key, int fallback)
        => dict.ContainsKey(key) ? Mathf.RoundToInt(dict[key].AsSingle()) : fallback;
}
