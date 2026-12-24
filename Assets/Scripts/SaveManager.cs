using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class SaveManager
{
    private const int Version = 1;
    public static string SavePath => Path.Combine(Application.persistentDataPath, "Saves", "slot_00.json");
    private static string BackupPath => Path.ChangeExtension(SavePath, ".bak");
    private static SaveData current;
    private static bool readOnly;
    private static bool recovered;
    private static readonly HashSet<string> checkedStages = new();

    [Serializable]
    private sealed class LegacyFile
    {
        public List<RankElement> records = new();
    }

    public static SaveData Current
    {
        get
        {
            if (current == null) Load();
            return current;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Load()
    {
        readOnly = recovered = false;
        checkedStages.Clear();
        try
        {
            if (File.Exists(SavePath) || File.Exists(BackupPath))
            {
                try { current = Read(SavePath); }
                catch (Exception error) when (!(error is NotSupportedException))
                {
                    current = Read(BackupPath);
                    recovered = true;
                    Debug.LogWarning($"Recovered save from backup: {error.Message}");
                }
            }
            else current = NewSave();
        }
        catch (Exception error)
        {
            // Never replace an unreadable slot with an empty save.
            current = NewSave();
            readOnly = true;
            Debug.LogError($"Save unavailable. Disk writes disabled: {error.Message}");
            return;
        }

        if (current.legacyImported) return;
        try
        {
            string path = Path.Combine(Application.persistentDataPath, "rank_records.json");
            if (File.Exists(path))
            {
                var old = JsonUtility.FromJson<LegacyFile>(File.ReadAllText(path));
                if (old?.records == null || old.records.Contains(null))
                    throw new InvalidDataException("Invalid legacy records");
                RankManager.Sort(old.records);
                current.GetStage(RankManager.Legacy).records = old.records;
            }
            current.legacyImported = true;
            Save();
        }
        catch (Exception error)
        {
            Debug.LogWarning($"Legacy import deferred. Original file retained: {error.Message}");
        }
    }

    private static SaveData NewSave() => new()
    {
        version = Version, slotId = 0, createdAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
    };

    private static SaveData Read(string path)
    {
        var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
        if (data == null || data.version < 1 || data.stages == null)
            throw new InvalidDataException(path);
        if (data.version != Version) throw new NotSupportedException($"Save version {data.version}");
        var ids = new HashSet<string>();
        foreach (var stage in data.stages)
        {
            if (stage == null || string.IsNullOrWhiteSpace(stage.stageId) || !ids.Add(stage.stageId) ||
                stage.records == null || stage.records.Contains(null) || stage.achievedIds == null)
                throw new InvalidDataException(path);
            RankManager.Sort(stage.records);
        }
        return data;
    }

    public static StageSaveData Stage(StageDefiner definition)
    {
        var stage = Current.GetStage(definition.StageId);
        if (!checkedStages.Add(definition.StageId)) return stage;
        bool imported = false;
        if (definition.achievements != null)
        {
            foreach (var goal in definition.achievements)
            {
                if (goal == null || goal.kind == AchievementKind.None) continue;
                string id = goal.Id;
                if (stage.achievedIds.Contains(id) || !PlayerPrefs.HasKey(definition.LegacyKey(goal))) continue;
                stage.achievedIds.Add(id);
                imported = true;
            }
        }
        if (imported) Save();
        return stage;
    }

    public static void Save()
    {
        var data = Current;
        if (readOnly) return;
        try
        {
            data.lastPlayedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            Directory.CreateDirectory(Path.GetDirectoryName(SavePath));
            string temp = SavePath + ".tmp";
            File.WriteAllText(temp, JsonUtility.ToJson(data, true));
            Read(temp);
            if (File.Exists(SavePath))
                File.Replace(temp, SavePath, recovered ? null : BackupPath);
            else File.Move(temp, SavePath);
            recovered = false;
        }
        catch (Exception error)
        {
            Debug.LogError($"Could not save {SavePath}: {error.Message}");
        }
    }
}
