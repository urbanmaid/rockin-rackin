using System;
using System.Collections.Generic;

public static class RankManager
{
    public const string Legacy = "legacy";
    public const int MaxRecordCount = 10;

    public static List<RankElement> LoadRecords(string stageId)
    {
        if (string.IsNullOrEmpty(stageId)) return new List<RankElement>();
        return new List<RankElement>(SaveManager.Current.GetStage(stageId).records);
    }

    internal static void Sort(List<RankElement> records)
    {
        records.Sort((a, b) =>
        {
            int score = b.score.CompareTo(a.score);
            if (score != 0) return score;
            int time = b.estimatedTime.CompareTo(a.estimatedTime);
            return time != 0 ? time : b.dateRecorded.CompareTo(a.dateRecorded);
        });
    }

    internal static void SaveRecord(StageSaveData stage, RankElement record)
    {
        var records = stage.records;
        records.RemoveAll(r => r.runId == record.runId);
        records.Add(record);
        Sort(records);
        if (records.Count > MaxRecordCount)
            records.RemoveRange(MaxRecordCount, records.Count - MaxRecordCount);
    }

    public static void ResetRecords(string stageId)
    {
        SaveManager.Current.GetStage(stageId).records.Clear();
        SaveManager.Save();
    }
}

// A clear and a later game over are two snapshots of the same attempt.
public sealed class StageRun
{
    private readonly string runId = Guid.NewGuid().ToString("N");
    private readonly StageSaveData stage;
    private float savedTime;
    private bool cleared;

    public StageRun(StageDefiner definition)
    {
        stage = SaveManager.Stage(definition);
        stage.isUnlocked = true;
        stage.playCount++;
        SaveManager.Save();
    }

    public void Save(int score, float time, int wave, int level, bool clear)
    {
        if (clear && !cleared)
        {
            stage.isCleared = cleared = true;
            stage.clearCount++;
        }
        stage.highestWave = Math.Max(stage.highestWave, wave);
        SaveManager.Current.totalPlayTime += Math.Max(0, time - savedTime);
        savedTime = time;
        RankManager.SaveRecord(stage, new RankElement
        {
            runId = runId, score = score, estimatedTime = time, reachedWave = wave,
            reachedLevel = level, cleared = cleared, dateRecorded = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
        });
        SaveManager.Save();
    }
}
