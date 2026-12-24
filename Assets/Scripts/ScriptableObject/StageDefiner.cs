using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[CreateAssetMenu(fileName = "StageDefiner", menuName = "Scriptable Objects/StageDefiner")]
public class StageDefiner : ScriptableObject
{
    [SerializeField]
    private string stageId;
    public string StageId => string.IsNullOrWhiteSpace(stageId) || stageId == RankManager.Legacy
        ? "stage_" + name : stageId;

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (string.IsNullOrWhiteSpace(stageId) || stageId == RankManager.Legacy)
            stageId = Guid.NewGuid().ToString("N");
        if (achievements == null) return;
        var ids = new HashSet<string>();
        foreach (var goal in achievements)
        {
            if (goal == null) continue;
            if (string.IsNullOrWhiteSpace(goal.achievementId) || !ids.Add(goal.achievementId))
            {
                goal.achievementId = Guid.NewGuid().ToString("N");
                ids.Add(goal.achievementId);
            }
        }
    }
#endif


    public LocalizationAsset titleLocale;
    public string title;

    public LocalizationAsset descriptionLocale;
    public string description;

    public LocalizationAsset themeLocale;
    public string theme;
    public GameObject themeBG;
    [Header("Achievements")]
    [Tooltip("이 웨이브를 마치면 클리어 성과를 판정합니다. 이후에도 생존 플레이는 계속됩니다.")]
    [Min(1)] public int clearWave = 3;
    public Achievement[] achievements = new Achievement[3];

    internal string LegacyKey(Achievement goal)
    {
        string prefix = $"stage.achievement.{name}.{goal.kind}.";
        return prefix + (goal.kind switch
        {
            AchievementKind.TimedScore or AchievementKind.TimedKills =>
                FormattableString.Invariant($"{goal.target}.{goal.seconds:R}"),
            AchievementKind.HitlessSeconds => goal.seconds.ToString("R", System.Globalization.CultureInfo.InvariantCulture),
            AchievementKind.MinimumHealth => $"{clearWave}.{goal.target}",
            AchievementKind.NoFalls or AchievementKind.NoHits or AchievementKind.NoBallSkill or
                AchievementKind.NoCatalyst => clearWave.ToString(),
            _ => goal.target.ToString()
        });
    }

    public bool HasAchievement(Achievement goal) => SaveManager.Stage(this).achievedIds.Contains(goal.Id);

    public void SaveAchievement(Achievement goal)
    {
        var ids = SaveManager.Stage(this).achievedIds;
        if (ids.Contains(goal.Id)) return;
        ids.Add(goal.Id);
        SaveManager.Save();
        Debug.Log($"[{name}] 성과 달성: {goal.Label}", this);
    }

    public Image bgImage;

    [Header("Enemies")]
    public List<EnemyEntry> enemyTypes = new();
    public Difficulty difficultyData = new();
}

[Serializable]
public class Difficulty
{
    [Header("Enemy Start")]
    [Tooltip("게임 시작 시 배치할 적 수입니다. 동시 생성 한도를 넘으면 한도까지만 배치합니다.")]
    public int startingEnemies = 10;
    [Tooltip("게임 시작 시 필드에 동시에 존재할 수 있는 적 수의 기준값입니다. 시간에 따라 이 한도가 늘어납니다.")]
    public int maxEnemies = 24;
    [Tooltip("적을 한 무리씩 생성하는 기본 간격(초)입니다. 난이도 주기가 끝날 때마다 짧아집니다.")]
    public float enemySpawnInterval = 4.5f;
    [Tooltip("적 한 개체의 초기 체력입니다. 체력이 0 이하가 되면 파괴됩니다.")]
    public float enemyHealth = 35f;
    [Tooltip("적이 플레이어를 향해 수평으로 이동할 때 적용하는 기본 가속도(유닛/초²)입니다.")]
    public float enemyHomingForce = 3.2f;
    [Tooltip("적이 착지할 때 낙하 피해를 받기 시작하는 하강 속도(유닛/초)입니다. 기준을 초과한 속도만큼 기본 피해를 받습니다.")]
    public float landingDamageVelocity = 6.5f;

    [Header("Enemy Difficulty Delta")]
    [Tooltip("적 생성 난이도가 한 단계 오르는 간격(초)입니다. 0 이하면 무리 크기와 생성 간격이 초기값으로 유지됩니다.")]
    public float enemyDifficultyStepSeconds = 20f;
    [Tooltip("웨이브 시간이 끝나면 추가 소환을 멈추고, 해당 웨이브의 적과 분열 조각이 모두 제거된 뒤 다음 웨이브를 시작합니다.")]
    public bool enemyDifficultyStepPreservation;
    [Tooltip("두 번째 웨이브부터 전환 시 적 생성을 멈추는 시간(초)입니다. 기존 생성 타이머는 유지되며 0이면 멈추지 않습니다.")]
    [Min(0f)] public float waveSpawnPauseSeconds = 2.5f;
    [Tooltip("각 난이도 주기의 첫 단계에서 한 번에 생성할 적 수입니다. 최소 1마리이며 남은 동시 생성 한도까지만 생성합니다.")]
    public int enemySpawnBatchSize = 4;
    [Tooltip("난이도가 한 단계 오를 때마다 무리에 추가할 적 수입니다. 1보다 작은 값은 1로 적용합니다.")]
    public int enemySpawnBatchIncrease = 2;
    [Tooltip("한 번에 생성할 적 수의 상한입니다. 다음 증가로 상한을 넘으면 기본 무리 크기로 돌아가며 새 주기가 시작됩니다.")]
    public int maxEnemySpawnBatchSize = 8;
    [Tooltip("무리 크기가 기본값으로 돌아올 때마다 적 생성 간격에서 차감할 시간(초)입니다.")]
    public float enemySpawnIntervalDecreasePerCycle = 1.2f;
    [Tooltip("난이도가 올라가도 적 생성 간격이 이 값(초)보다 짧아지지 않습니다.")]
    public float minEnemySpawnInterval = 1.5f;
    [Tooltip("생존 1분당 추적 가속도에 누적 적용할 배율입니다. 1은 유지, 1.1은 매분 10% 증가하며 분 사이에도 연속적으로 변합니다.")]
    public float enemyHomingForceMultiplierPerMinute = 1.1f;
    [Tooltip("필드의 동시 생성 한도를 늘리는 간격(초)입니다. 0 이하면 한도가 증가하지 않습니다.")]
    public float maxEnemiesIncreaseIntervalSeconds = 30f;
    [Tooltip("동시 생성 한도를 한 번에 늘릴 적 수입니다. 0 이하면 한도가 증가하지 않습니다.")]
    public int maxEnemiesIncreasePerStep = 2;
    [Tooltip("시간에 따라 늘어나는 동시 생성 한도의 최댓값입니다. 0 이하면 상한을 두지 않으며 초기 한도보다 낮게 적용되지 않습니다.")]
    public int maxEnemiesAbsoluteLimit = 40;
    [Tooltip("적 생성 중지 업그레이드의 기본 지속 시간(초)입니다. 실제 시간은 업그레이드 등급에 따라 달라집니다.")]
    public float enemySpawnPauseUpgradeSeconds = 8f;

    [Header("Pickups")]
    [Tooltip("게임 시작 시 배치할 회복 포인트 수입니다. 최대 개수까지만 배치합니다.")]
    public int startingPickups = 8;
    [Tooltip("필드에 동시에 존재할 수 있는 회복 포인트 수입니다. 적이 떨어뜨린 회복 포인트도 포함합니다.")]
    public int maxPickups = 18;
    [Tooltip("회복 포인트를 하나씩 자동 생성하는 기본 간격(초)입니다. 최대 개수에 도달하면 생성을 건너뜁니다.")]
    public float healthSpawnInterval = 2.8f;
    [Tooltip("플레이어가 회복 포인트 하나를 획득할 때 회복하는 체력입니다. 최대 체력을 초과하지 않습니다.")]
    public float healthRestore = 16f;
}

[Serializable]
public sealed class Achievement
{
    [HideInInspector] public string achievementId;
    public string Id => string.IsNullOrWhiteSpace(achievementId)
        ? FormattableString.Invariant($"{kind}.{target}.{seconds:R}") : achievementId;
    public AchievementKind kind;
    [Tooltip("목표 점수, 횟수, 처치 수 또는 최소 체력")]
    [Min(1)] public int target = 1;
    [Tooltip("시간 제한 또는 무피격 유지 시간(초)")]
    [Min(0.01f)] public float seconds = 10f;

    public string Label => kind switch
    {
        AchievementKind.Score => $"{target}점 달성",
        AchievementKind.TimedScore => $"시작 후 {seconds}초 내 {target}점 달성",
        AchievementKind.WaveAtLeastLevel => $"웨이브가 레벨 이상인 상태로 {target}회 진입",
        AchievementKind.NoFalls => "추락 없이 클리어",
        AchievementKind.NoHits => "피격 없이 클리어",
        AchievementKind.HitlessSeconds => $"{seconds}초 연속 무피격",
        AchievementKind.MinimumHealth => $"체력 {target} 이상 유지하며 클리어",
        AchievementKind.LandingKills => $"낙하 피해로 적 {target}개 처치",
        AchievementKind.SimultaneousKills => $"동시에 적 {target}개 처치",
        AchievementKind.TimedKills => $"{seconds}초 내 적 {target}개 처치",
        AchievementKind.NoBallSkill => "공 스킬 없이 클리어",
        AchievementKind.NoCatalyst => "촉매제 없이 클리어",
        _ => string.Empty
    };
}

public enum AchievementKind
{
    None = 0, Score = 1, TimedScore = 2, WaveAtLeastLevel = 3,
    NoFalls = 4, NoHits = 5, HitlessSeconds = 6, MinimumHealth = 7,
    LandingKills = 8, SimultaneousKills = 9, TimedKills = 10,
    NoBallSkill = 11, NoCatalyst = 12
}
