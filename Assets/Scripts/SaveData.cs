using System;
using System.Collections.Generic;

[Serializable]
public sealed class SaveData
{
    public int version;
    public int slotId;
    public long createdAt;
    public long lastPlayedAt;
    public double totalPlayTime;
    public bool legacyImported;
    public List<StageSaveData> stages = new();
    public LoadoutSaveData loadout = new();
    public CollectionSaveData collection = new();

    public StageSaveData GetStage(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Missing stage ID");
        var stage = stages.Find(s => s.stageId == id);
        if (stage != null) return stage;
        stage = new StageSaveData { stageId = id };
        stages.Add(stage);
        return stage;
    }
}

[Serializable]
public sealed class StageSaveData
{
    public string stageId;
    public bool isUnlocked;
    public bool isCleared;
    public int playCount;
    public int clearCount;
    public int highestWave;
    public List<RankElement> records = new();
    public List<string> achievedIds = new();
}

[Serializable]
public sealed class RankElement
{
    public string runId;
    public int score;
    public float estimatedTime;
    public long dateRecorded;
    public int reachedWave;
    public int reachedLevel;
    public bool cleared;
}

[Serializable]
public sealed class LoadoutSaveData
{
    public string selectedPlateId;
    public string selectedBallId;
    public string selectedCatalystId;
    public List<string> selectedArcanaIds = new();
}

[Serializable]
public sealed class CollectionSaveData
{
    public List<string> unlockedPlates = new();
    public List<string> unlockedBalls = new();
    public List<string> unlockedCatalysts = new();
    public List<string> unlockedArcana = new();
    public List<string> unlockedGallery = new();
}
