using System;
using System.Collections.Generic;
using UnityEngine.Localization;
using UnityEngine.SceneManagement;
using UnityEngine;

public sealed class RockinRackinPrototype : MonoBehaviour
{
    private const string GameplayScene = "MainGameplayScene";
    private static StageDefiner pendingStage;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSelection() => pendingStage = null;

    public static bool LoadStage(StageDefiner stage)
    {
        if (!stage || stage.difficultyData == null || pendingStage) return false;
        if (!Application.CanStreamedLevelBeLoaded(GameplayScene))
        {
            Debug.LogError($"Missing gameplay scene in Build Settings: {GameplayScene}");
            return false;
        }

        pendingStage = stage;
        Time.timeScale = 1f;
        SceneManager.LoadScene(GameplayScene);
        return true;
    }

    [Header("Stage")]
    [SerializeField] private StageDefiner stageDefiner;
    [SerializeField] private GameplayCamera gameplayCamera = new();

    [Header("Player")]
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private float passiveHealthDrain = 3.5f;
    [SerializeField] private float contactDamage = 10f;
    [SerializeField] private float fallDamage = 32f;
    [SerializeField] private float invulnerableSeconds = 0.75f;
    [Header("Visual Effects")]
    [SerializeField] private TemporaryMaterialColorChanger boostMaterialColorChanger;

    [Header("Enemies")]
    [SerializeField] private EnemyFactory enemyTemplate;
    [SerializeField] private List<EnemyEntry> enemyTypes = new()
    {
        new(new CopperDefinition()), new(new GumArabicDefinition()), new(new LeadDefinition()),
        new(new ObsidianDefinition()), new(new MagnetiteDefinition()), new(new QuartzDefinition()),
        new(new CoconutDefinition()), new(new AmberDefinition()), new(new LithiumDefinition()), new(new SandstoneDefinition())
    };
    private int startingEnemies = 10;
    private int maxEnemies = 24;
    private float enemySpawnInterval = 4.5f;
    private float enemyHealth = 35f;
    private float enemyHomingForce = 3.2f;
    private float landingDamageVelocity = 6.5f;

    [Header("Enemy Difficulty")]
    private float enemyDifficultyStepSeconds = 20f;
    private bool enemyDifficultyStepPreservation;
    private float waveSpawnPauseSeconds = 2.5f;
    private int enemySpawnBatchSize = 4;
    private int enemySpawnBatchIncrease = 2;
    private int maxEnemySpawnBatchSize = 8;
    private float enemySpawnIntervalDecreasePerCycle = 0.2f;
    private float minEnemySpawnInterval = 1.5f;
    private float enemyHomingForceMultiplierPerMinute = 1.1f;
    private float maxEnemiesIncreaseIntervalSeconds = 30f;
    private int maxEnemiesIncreasePerStep = 2;
    private int maxEnemiesAbsoluteLimit = 40;
    private float enemySpawnPauseUpgradeSeconds = 8f;

    [Header("Pickups")]
    private int startingPickups = 8;
    private int maxPickups = 18;
    private float healthSpawnInterval = 2.8f;
    private float healthRestore = 16f;

    [Header("Score")]
    [SerializeField] private float survivalScoreIntervalSeconds = 0.1f;
    [SerializeField] private int survivalScorePerInterval = 1;
    [SerializeField] private int pushRingOutScore = 100;
    [SerializeField] private int tiltRingOutScore = 25;
    [SerializeField] private float pushRingOutMinimumPlanarSpeed = 5f;

    [Header("Templates")]
    internal IReadOnlyList<EnemyBall> Enemies => enemies;
    internal Transform Stage => stageRoot;
    internal IReadOnlyList<HealthPickup> Pickups => pickups;
    [SerializeField] private GameObject healthPickupTemplate;

    [Header("Runtime Flow")]
    [SerializeField] private bool waitForStartUI = true;

    [Header("Graphic UI - Ingame")]
    [SerializeField] private GameObject[] ingameUIObject; // It should be concealed if game over
    [SerializeField] private bool useGraphicUI;
    [SerializeField] private HealthUI healthUI;
    [SerializeField] private LevelCounterUI levelCounterUI;
    [SerializeField] private WaveCounterUI waveCounterUI;
    [SerializeField] private TimeScoreUI timeScoreUI;
    [SerializeField] private AuxScore auxScore;

    [Header("Graphic UI - Outgame")]
    [SerializeField] private UpgradeUI upgradeUI;
    [SerializeField] private UpgradeItemDictionary upgradeItemSprite;
    [SerializeField] private GameOverUI gameOverUI;
    [SerializeField] private GameObject pausePrefab;
    [SerializeField] private IngameUILayer ingameUILayer;
    private PauseUI pauseUI;
    private bool paused;
    private int resumedFrame = -1;
    [SerializeField] private string mainMenuSceneName;
    [SerializeField] private string localizationTableName = "DefaultLocale";

    private readonly List<EnemyBall> enemies = new();
    private readonly List<HealthPickup> pickups = new();
    private readonly List<UpgradeOption> pendingUpgrades = new();

    private GameplayInput input;
    private PlayerBallController player;
    private PlateController plate;
    private SurfaceMarks surface;
    private Transform stageRoot => plate?.Root;
    private Transform healthItemRoot => plate.PickupRoot;
    private Rigidbody playerBody => player?.Body;
    private Vector2 targetTilt;
    private float health;
    private float invulnerableTimer;
    private float enemySpawnTimer;
    private float waveStartedAt;
    private int waveEnemyTarget;
    private int waveEnemiesSpawned;
    private int waveEnemiesDefeated;
    private bool waveCounterDirty;
    private float enemySpawnPauseTimer;
    private float survivalTime;
    private float finalSurvivalTime;
    private float pickupSpawnTimer;
    private float luck;
    private float survivalScoreTimer;
    private int totalScore;
    private int upgradePoints;
    private int level = 1;
    private int nextUpgradeScore = 6;
    private bool gameplayStarted;
    private bool upgradeOpen;
    private bool gameOver;
    private bool boostMaterialColorActive;

    public Rigidbody PlayerBody => playerBody;
    public float EnemyHomingForce => enemyHomingForce * Mathf.Pow(Mathf.Max(0.01f, enemyHomingForceMultiplierPerMinute), survivalTime / 60f);
    public float ContactDamage => contactDamage;
    public bool HasGameplayStarted => gameplayStarted;
    public StageDefiner CurrentStage => stageDefiner;
    public int CurrentWave { get; private set; }
    public StageAchievementTracker Achievements { get; private set; }
    private StageRun stageRun;

    // Call after a catalyst activation succeeds.
    public void NotifyCatalystUsed() => Achievements?.RecordCatalyst();

    /// <summary>Apply the selected stage before BeginGame, or before Awake for auto-start.</summary>
    public bool ApplyStageDefiner(StageDefiner stage)
    {
        if (gameplayStarted || stage == null || stage.difficultyData == null)
        {
            return false;
        }

        stageDefiner = stage;
        Difficulty difficulty = stage.difficultyData;
        startingEnemies = difficulty.startingEnemies;
        maxEnemies = difficulty.maxEnemies;
        enemySpawnInterval = difficulty.enemySpawnInterval;
        enemyHealth = difficulty.enemyHealth;
        enemyHomingForce = difficulty.enemyHomingForce;
        landingDamageVelocity = difficulty.landingDamageVelocity;

        enemyDifficultyStepSeconds = difficulty.enemyDifficultyStepSeconds;
        enemyDifficultyStepPreservation = difficulty.enemyDifficultyStepPreservation;
        waveSpawnPauseSeconds = difficulty.waveSpawnPauseSeconds;
        enemySpawnBatchSize = difficulty.enemySpawnBatchSize;
        enemySpawnBatchIncrease = difficulty.enemySpawnBatchIncrease;
        maxEnemySpawnBatchSize = difficulty.maxEnemySpawnBatchSize;
        enemySpawnIntervalDecreasePerCycle = difficulty.enemySpawnIntervalDecreasePerCycle;
        minEnemySpawnInterval = difficulty.minEnemySpawnInterval;
        enemyHomingForceMultiplierPerMinute = difficulty.enemyHomingForceMultiplierPerMinute;
        maxEnemiesIncreaseIntervalSeconds = difficulty.maxEnemiesIncreaseIntervalSeconds;
        maxEnemiesIncreasePerStep = difficulty.maxEnemiesIncreasePerStep;
        maxEnemiesAbsoluteLimit = difficulty.maxEnemiesAbsoluteLimit;
        enemySpawnPauseUpgradeSeconds = difficulty.enemySpawnPauseUpgradeSeconds;

        startingPickups = difficulty.startingPickups;
        maxPickups = difficulty.maxPickups;
        healthSpawnInterval = difficulty.healthSpawnInterval;
        healthRestore = difficulty.healthRestore;

        // Runtime changes must never modify the shared stage asset.
        enemyTypes = new List<EnemyEntry>();
        if (stage.enemyTypes != null)
        {
            foreach (EnemyEntry entry in stage.enemyTypes)
            {
                if (entry?.definition != null)
                {
                    enemyTypes.Add(new EnemyEntry(entry.definition.Copy()));
                }
            }
        }
        return true;
    }

    public void BeginGame()
    {
        // Set play status to true
        if (gameOver || gameplayStarted)
        {
            return;
        }
        gameplayStarted = true;

        // Spawn Init Objects
        SpawnInitialObjects();
        Time.timeScale = 1f;

        // Play BGM
        GameBgmPlayer.PlayGameplay();

        // Set UI Visible
        SetIngameUIVisible(true);
        
        // Set Input Visible
        input?.SetInputEnabled(true);
    }

    private void Awake()
    {
        Debug.Log(Application.persistentDataPath);

        Physics.gravity = new Vector3(0f, -16f, 0f);
        if (pendingStage && gameObject.scene.name == GameplayScene)
        {
            stageDefiner = pendingStage;
            pendingStage = null;
            waitForStartUI = false;
        }
        if (stageDefiner != null && !ApplyStageDefiner(stageDefiner))
        {
            Debug.LogWarning("Missing stage difficulty. Using scene settings.", this);
        }

        gameplayStarted = !waitForStartUI;
        Time.timeScale = gameplayStarted ? 1f : 0f;
        health = maxHealth;
        input = new GameplayInput();
        if (pausePrefab != null)
        {
            pauseUI = Instantiate(pausePrefab, transform).GetComponentInChildren<PauseUI>(true);
            pauseUI.Initialize(this, ResumeGame, RestartPrototype, ReturnToMainMenu);
        }

        // Build scene based on given data
        BuildScene();

        // Set UI Visible
        SetIngameUIVisible(gameplayStarted);
        if (gameplayStarted)
        {
            GameBgmPlayer.PlayGameplay();
        }
        else
        {
            GameBgmPlayer.PlayMainMenu();
        }
    }

    private void Start()
    {
        // WaveUI registers in OnEnable, which may run after this object's Awake.
        if (!waitForStartUI && CurrentWave == 0) SpawnInitialObjects();
    }

    private void OnEnable()
    {
        input?.SetInputEnabled(true);
    }

    private void OnDisable()
    {
        SetBoostMaterialColorActive(false);
        input?.SetInputEnabled(false);
    }

    private void OnDestroy() => input?.Dispose();

    private void OnValidate()
    {
        // Duplicated Inspector rows can share a managed reference.
        var seen = new HashSet<EnemyDefinition>();
        foreach (var entry in enemyTypes)
        {
            if (entry?.definition != null && !seen.Add(entry.definition))
                entry.definition = entry.definition.Copy();
        }

    }

    private void Update()
    {
        if (!gameplayStarted)
        {
            return;
        }

        if (gameOver)
        {
            if (input.Restart)
            {
                RestartPrototype();
            }

            return;
        }

        if (upgradeOpen || resumedFrame == Time.frameCount)
        {
            return;
        }

        if (pauseUI != null && input.Pause)
        {
            if (paused && pauseUI.SettingsOpen)
            {
                pauseUI.CloseSettings();
            }
            else if (paused)
            {
                ResumeGame();
            }
            else
            {
                paused = true;
                Time.timeScale = 0f;
                ingameUILayer?.Hide();
                pauseUI.Show();
            }
            return;
        }

        if (paused) return;

        targetTilt = input.Tilt;
        invulnerableTimer = Mathf.Max(0f, invulnerableTimer - Time.deltaTime);
        if (player.Tick(Time.deltaTime, input, enemies))
        {
            Achievements?.RecordBallSkill();
            gameplayCamera.StartSkillCameraFovPulse();
        }
        UpdateHealthAndSpawns();
        if (gameOver) return;
        CheckOutOfBounds();
        if (!gameOver && Achievements != null)
        {
            bool wasCleared = Achievements.Cleared;
            Achievements.Evaluate(survivalTime, totalScore, CurrentWave, level);
            if (!wasCleared && Achievements.Cleared)
                stageRun.Save(totalScore, survivalTime, CurrentWave, level, true);
        }
    }

    private void FixedUpdate()
    {
        if (!gameplayStarted || gameOver || upgradeOpen || paused || stageRoot == null)
        {
            SetBoostMaterialColorActive(false);
            return;
        }

        SetBoostMaterialColorActive(input.Boost);
        plate.UpdateTilt(targetTilt, input.Boost, playerBody, enemies);
        surface.Apply(playerBody, player.ContactRadius);
    }

    private void LateUpdate()
    {
        gameplayCamera.Follow(playerBody, stageRoot);
        UpdateGameplayUI();
    }

    private void OnGUI()
    {
        if (!useGraphicUI)
        {
            DrawFallbackStatusUI();
        }

        if (upgradeOpen && upgradeUI == null)
        {
            DrawUpgradePanel();
        }

        if (gameOver && gameOverUI == null)
        {
            GUI.Box(new Rect(Screen.width * 0.5f - 170f, Screen.height * 0.5f - 72f, 340f, 144f), "Game Over");
            GUI.Label(new Rect(Screen.width * 0.5f - 132f, Screen.height * 0.5f - 30f, 264f, 24f), $"Survived {TimeScoreUI.FormatSurvivalTime(finalSurvivalTime)}");
            GUI.Label(new Rect(Screen.width * 0.5f - 132f, Screen.height * 0.5f + 4f, 264f, 24f), "R 키를 눌러 다시 시작");
        }
    }

    private void UpdateGameplayUI()
    {
        if (!useGraphicUI)
        {
            return;
        }

        UpdateGraphicUI();
    }

    private void UpdateGraphicUI()
    {
        healthUI?.UpdateHealth(health, maxHealth, player.Skill.ResourceRatio);
        RefreshCounters(levelCounterUI, waveCounterDirty ? waveCounterUI : null);
        if (waveCounterUI != null) waveCounterDirty = false;
        timeScoreUI?.UpdateTimeScore(survivalTime, totalScore);
    }

    internal void RefreshCounters(LevelCounterUI levelCounter, WaveCounterUI waveCounter)
    {
        if (levelCounter != null) levelCounter.UpdateLevel(level, upgradePoints, nextUpgradeScore);
        if (waveCounter != null) waveCounter.UpdateWave(CurrentWave, waveEnemiesDefeated, waveEnemyTarget);
    }

    private void DrawFallbackStatusUI()
    {
        const int width = 310;
        GUI.Box(new Rect(12, 12, width, 150), string.Empty);
        GUI.Label(new Rect(26, 24, width - 28, 22), $"Health {Mathf.CeilToInt(health)} / {Mathf.CeilToInt(maxHealth)}");
        GUI.HorizontalScrollbar(new Rect(26, 48, width - 44, 18), 0f, health, 0f, maxHealth);
        GUI.Label(new Rect(26, 70, width - 28, 22), $"Score {totalScore}    Level {level}    Points {upgradePoints}/{nextUpgradeScore}");
        string skillText = $"Skill {player.Skill.ResourceRatio:0%}";
        GUI.Label(new Rect(26, 94, width - 28, 22), $"{skillText}    Luck +{luck:0%}");
        GUI.Label(new Rect(26, 118, width - 28, 22), $"Time {TimeScoreUI.FormatSurvivalTime(gameOver ? finalSurvivalTime : survivalTime)}");
    }

    private void SetIngameUIVisible(bool visible)
    {
        if (ingameUIObject == null)
        {
            return;
        }

        for (int i = 0; i < ingameUIObject.Length; i++)
        {
            if (ingameUIObject[i] != null)
            {
                ingameUIObject[i].SetActive(visible);
            }
        }
    }

    private void SetBoostMaterialColorActive(bool active)
    {
        if (boostMaterialColorActive == active)
        {
            return;
        }

        boostMaterialColorActive = active;
        boostMaterialColorChanger?.SetChanged(active);
    }

    private void BuildScene()
    {
        gameplayCamera.Initialize();
        var loadout = new LoadoutManager();

        // Set Relative Controllers
        plate = new PlateController(loadout.Plate, transform);
        player = new PlayerBallController(loadout.Ball, this, maxHealth);

        // Set Surface marks for FX based Enemies
        surface = new SurfaceMarks(plate.Root);
    }

    private void SpawnInitialObjects()
    {
        if (stageDefiner)
        {
            stageRun = new StageRun(stageDefiner);
            Achievements = new StageAchievementTracker(stageDefiner.achievements, stageDefiner.clearWave, health);
            Achievements.Unlocked += stageDefiner.SaveAchievement;
        }
        UpdateWave();
        Achievements?.Evaluate(survivalTime, totalScore, CurrentWave, level);
        for (int i = 0; i < startingEnemies; i++)
        {
            SpawnEnemy();
        }

        for (int i = 0; i < startingPickups; i++)
        {
            SpawnPickup();
        }
    }

    private GameObject InstantiateRequired(GameObject template, Vector3 position, Quaternion rotation, Transform parent)
    {
        if (template == null)
        {
            Debug.LogError("Prototype template reference is missing.", this);
            enabled = false;
            return new GameObject("Missing Prototype Template");
        }

        GameObject instance = Instantiate(template, position, rotation, parent);
        instance.SetActive(true);
        return instance;
    }

    private void SpawnEnemy()
    {
        if (enemies.Count >= GetCurrentMaxEnemies())
        {
            return;
        }

        Vector3 position = plate.RandomPointOnStage(4f);
        if (plate.IsTooCloseToPlayer(playerBody, position, 4f))
        {
            position = plate.MoveLocalPointAwayFromPlayer(playerBody, position, 4f);
        }

        EnemyDefinition definition = enemyTypes.Count == 0 ? null
            : enemyTypes[UnityEngine.Random.Range(0, enemyTypes.Count)]?.definition;
        CreateEnemy(definition ?? new CopperDefinition(), stageRoot.TransformPoint(position) + stageRoot.up * 1.1f, CurrentWave);
        waveEnemiesSpawned++;
    }

    private EnemyBall CreateEnemy(EnemyDefinition definition, Vector3 position, int generatedWave)
    {
        EnemyFactory instance = Instantiate(enemyTemplate, position, Quaternion.identity, transform);
        instance.transform.localScale = Vector3.one * 0.95f;
        EnemyBall enemy = instance.Create(definition, this, enemyHealth, generatedWave);
        enemies.Add(enemy);
        instance.gameObject.SetActive(true);
        return enemy;
    }

    internal void SplitObsidian(ObsidianBall source, Vector3 direction)
    {
        Vector3 center = source.Body.position;
        Vector3 velocity = source.Body.linearVelocity;
        source.MakeShard(center + direction * 0.3f, velocity + direction * 2f);
        var other = (ObsidianBall)CreateEnemy(source.Definition, center - direction * 0.3f, source.generatedWave);
        other.MakeShard(center - direction * 0.3f, velocity - direction * 2f);
        source.Sibling = other;
        other.Sibling = source;
    }

    private void SpawnPickup()
    {
        if (pickups.Count >= maxPickups)
        {
            return;
        }

        CreatePickup("Health Pickup", plate.RandomPointOnStage(2f) + Vector3.up * 0.45f, Vector3.one * 0.55f);
    }

    internal void LeaveMark(Vector3 point, EnemyBall source, float lifetime, float radius, float drag)
        => surface.LeaveMark(point, source, lifetime, radius, drag);

    private void UpdateHealthAndSpawns()
    {
        health -= passiveHealthDrain * Time.deltaTime;
        Achievements?.RecordHealth(health);
        if (health <= 0f)
        {
            health = 0f;
            EndGame();
            return;
        }

        float elapsed = survivalTime - waveStartedAt;
        survivalTime += Time.deltaTime;
        UpdateSurvivalScore();

        // Do not accumulate spawn time while waiting for the last enemies to die.
        float activeDelta = Time.deltaTime;
        if (waveEnemyTarget >= 0 && waveEnemiesSpawned >= waveEnemyTarget)
            activeDelta = Mathf.Clamp(enemyDifficultyStepSeconds - elapsed, 0f, activeDelta);
        float spawnDelta = Mathf.Max(0f, activeDelta - enemySpawnPauseTimer);
        enemySpawnPauseTimer = Mathf.Max(0f, enemySpawnPauseTimer - Time.deltaTime);
        if (spawnDelta > 0f)
        {
            enemySpawnTimer += spawnDelta;
            GetEnemySpawnSettings(out float currentEnemySpawnInterval, out int currentEnemySpawnBatchSize);
            if (enemySpawnTimer >= currentEnemySpawnInterval &&
                (waveEnemyTarget < 0 || waveEnemiesSpawned < waveEnemyTarget))
            {
                enemySpawnTimer -= currentEnemySpawnInterval;
                SpawnEnemyBatch(currentEnemySpawnBatchSize);
            }
        }
        UpdateWave();

        pickupSpawnTimer += Time.deltaTime;
        if (pickupSpawnTimer >= healthSpawnInterval)
        {
            pickupSpawnTimer = 0f;
            SpawnPickup();
        }
    }

    private void UpdateSurvivalScore()
    {
        if (survivalScoreIntervalSeconds <= 0f || survivalScorePerInterval == 0)
        {
            return;
        }

        survivalScoreTimer += Time.deltaTime;
        int intervalCount = Mathf.FloorToInt(survivalScoreTimer / survivalScoreIntervalSeconds);
        if (intervalCount <= 0)
        {
            return;
        }

        survivalScoreTimer -= intervalCount * survivalScoreIntervalSeconds;
        AddScore(intervalCount * survivalScorePerInterval);
    }

    private void AddScore(int amount)
    {
        if (amount == 0)
        {
            return;
        }

        totalScore = Mathf.Max(0, totalScore + amount);
    }

    private void AddEnemyScore(int amount)
    {
        AddScore(amount);
        auxScore?.ShowScore(amount);
    }

    private void PauseEnemySpawns(float seconds, bool resetSpawnTimer)
    {
        enemySpawnPauseTimer = Mathf.Max(enemySpawnPauseTimer, seconds);
        if (resetSpawnTimer) enemySpawnTimer = 0f;
    }

    private void UpdateWave()
    {
        int wave = 1;
        if (CurrentWave > 0)
        {
            if (enemyDifficultyStepSeconds <= 0f) return;
            if (enemyDifficultyStepPreservation)
            {
                if (survivalTime - waveStartedAt < enemyDifficultyStepSeconds) return;
                if (waveEnemiesSpawned < waveEnemyTarget || CountRemainingWaveEnemies() > 0) return;

                // Start a full new interval even if clearing the wave took several intervals.
                wave = CurrentWave + 1;
            }
            else
            {
                wave = Mathf.FloorToInt(survivalTime / enemyDifficultyStepSeconds) + 1;
                if (wave == CurrentWave) return;
            }
        }

        if (CurrentWave > 0 && wave > CurrentWave)
        {
            PauseEnemySpawns(waveSpawnPauseSeconds, resetSpawnTimer: false);
        }
        CurrentWave = wave;
        waveEnemiesSpawned = 0;
        waveEnemyTarget = CalculateWaveEnemyTarget();
        waveEnemiesDefeated = 0;
        waveCounterDirty = true;
        waveStartedAt = survivalTime;

        WaveUI.instance.UpdateWave(wave);
    }

    private int CalculateWaveEnemyTarget()
    {
        if (enemyDifficultyStepSeconds <= 0f) return -1; // Endless wave
        int capacity = GetCurrentMaxEnemies();
        int initial = CurrentWave == 1 ? Mathf.Clamp(startingEnemies, 0, capacity) : 0;
        float duration = enemyDifficultyStepSeconds - enemySpawnPauseTimer;
        if (duration <= 0f || capacity == 0) return initial;

        GetEnemySpawnSettings(out float interval, out int batchSize);
        // A batch due exactly at the boundary belongs to the next wave.
        float firstSpawn = Mathf.Max(0f, interval - enemySpawnTimer);
        int batches = Mathf.Max(0, Mathf.CeilToInt((duration - firstSpawn) / interval));
        return initial + batches * Mathf.Min(batchSize, capacity);
    }

    private int CountRemainingWaveEnemies()
    {
        int remaining = 0;
        foreach (EnemyBall enemy in enemies)
        {
            if (enemy != null && enemy.generatedWave == CurrentWave) remaining++;
        }
        return remaining;
    }

    private void GetEnemySpawnSettings(out float currentInterval, out int currentBatchSize)
    {
        int baseBatchSize = Mathf.Max(1, enemySpawnBatchSize);
        int batchIncrease = Mathf.Max(1, enemySpawnBatchIncrease);
        int maxBatchSize = Mathf.Max(baseBatchSize, maxEnemySpawnBatchSize);
        int batchStepCount = Mathf.Max(1, ((maxBatchSize - baseBatchSize) / batchIncrease) + 1);
        int difficultyStep = CurrentWave - 1;

        int batchStep = difficultyStep % batchStepCount;
        int intervalStep = difficultyStep / batchStepCount;
        currentBatchSize = Mathf.Min(maxBatchSize, baseBatchSize + batchStep * batchIncrease);
        currentInterval = Mathf.Max(0.01f, Mathf.Max(minEnemySpawnInterval, enemySpawnInterval - intervalStep * enemySpawnIntervalDecreasePerCycle));
    }

    private void SpawnEnemyBatch(int batchSize)
    {
        int spawnCount = Mathf.Min(Mathf.Max(1, batchSize), GetCurrentMaxEnemies() - enemies.Count);
        if (waveEnemyTarget >= 0)
            spawnCount = Mathf.Min(spawnCount, waveEnemyTarget - waveEnemiesSpawned);
        for (int i = 0; i < spawnCount; i++)
        {
            SpawnEnemy();
        }
    }

    private int GetCurrentMaxEnemies()
    {
        int baseMaxEnemies = Mathf.Max(0, maxEnemies);
        if (maxEnemiesIncreaseIntervalSeconds <= 0f || maxEnemiesIncreasePerStep <= 0)
        {
            return baseMaxEnemies;
        }

        int stepCount = Mathf.FloorToInt(survivalTime / maxEnemiesIncreaseIntervalSeconds);
        int currentMaxEnemies = baseMaxEnemies + stepCount * maxEnemiesIncreasePerStep;
        if (maxEnemiesAbsoluteLimit > 0)
        {
            currentMaxEnemies = Mathf.Min(currentMaxEnemies, Mathf.Max(baseMaxEnemies, maxEnemiesAbsoluteLimit));
        }

        return currentMaxEnemies;
    }

    private void CheckOutOfBounds()
    {
        if (plate.IsOutsideField(playerBody.position))
        {
            Achievements?.RecordFall();
            ApplyPlayerDamage(fallDamage, false);
            if (gameOver) return;
            ResetBody(playerBody, stageRoot.transform.position + Vector3.up * 1.4f);
        }

        for (int i = enemies.Count - 1; i >= 0; i--)
        {
            EnemyBall enemy = enemies[i];
            if (enemy == null)
            {
                enemies.RemoveAt(i);
                continue;
            }

            if (plate.IsOutsideField(enemy.transform.position))
            {
                AddEnemyScore(enemy.HasConfirmedPushRingOut(pushRingOutMinimumPlanarSpeed) ? pushRingOutScore : tiltRingOutScore);
                DestroyEnemy(enemy, true, true);
            }
        }
    }

    private static void ResetBody(Rigidbody body, Vector3 position)
    {
        body.position = position;
        body.rotation = Quaternion.identity;
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
    }

    public bool IsStageCollider(Collider other)
    {
        return other.transform.IsChildOf(stageRoot);
    }

    public void DamagePlayer(float amount) => ApplyPlayerDamage(amount, true);

    private void ApplyPlayerDamage(float amount, bool isHit)
    {
        if (gameOver || invulnerableTimer > 0f)
        {
            return;
        }

        if (amount <= 0f)
        {
            return;
        }

        health = Mathf.Max(0f, health - amount);
        Achievements?.RecordHealth(health);
        if (isHit) Achievements?.RecordHit(survivalTime);
        invulnerableTimer = invulnerableSeconds;
        gameplayCamera.StartDamageCameraShake();
        GameSfxPlayer.PlayPlayerDamage();
        if (health <= 0f)
        {
            EndGame();
        }
    }

    private void EndGame()
    {
        if (gameOver)
        {
            return;
        }

        finalSurvivalTime = survivalTime;
        gameOver = true;
        stageRun?.Save(totalScore, finalSurvivalTime, CurrentWave, level, Achievements.Cleared);
        SetIngameUIVisible(false);
        GameBgmPlayer.PlayGameOver();
        gameOverUI?.Show(TimeScoreUI.FormatSurvivalTime(finalSurvivalTime), totalScore, RestartPrototype, ReturnToMainMenu);
        Time.timeScale = 0f;
        UpdateGameplayUI();
    }

    public void DamageEnemy(EnemyBall enemy, float amount, bool landing = false)
    {
        if (enemy == null)
        {
            return;
        }

        enemy.Health -= amount;
        if (enemy.Health <= 0f)
        {
            DestroyEnemy(enemy, true, false, landing);
        }
    }

    internal void DestroyEnemy(EnemyBall enemy, bool allowDrop, bool playEffectParticle, bool landing = false, bool countsAsKill = true)
    {
        if (enemy == null)
        {
            return;
        }

        if (!enemies.Remove(enemy)) return;
        if (!gameOver && countsAsKill)
            Achievements?.RecordKill(survivalTime, Time.frameCount, landing);
        bool siblingAlive = enemy is ObsidianBall shard && shard.Sibling != null && enemies.Contains(shard.Sibling);
        if (enemy.generatedWave == CurrentWave && !siblingAlive)
        {
            waveEnemiesDefeated++;
            waveCounterDirty = true;
        }
        Vector3 dropPosition = enemy.transform.position;
        float destroyDelay = GameSfxPlayer.PlayEnemyDestroy(enemy);
        if (playEffectParticle)
        {
            enemy.PlayEffectParticle();
        }

        enemy.PrepareForDelayedDestroy();
        Destroy(enemy.gameObject, Mathf.Max(0.01f, destroyDelay));

        float dropChance = Mathf.Clamp01(0.62f + luck * 0.2f);
        if (allowDrop && UnityEngine.Random.value <= dropChance)
        {
            SpawnPickupNear(dropPosition);
        }
    }

    private void SpawnPickupNear(Vector3 position)
    {
        if (pickups.Count >= maxPickups)
        {
            return;
        }

        Vector3 localPosition = healthItemRoot.InverseTransformPoint(position);
        Vector3 pickupPosition = plate.ClampLocalPointToStage(localPosition, plate.DropMargin);
        pickupPosition.y = 0.45f;
        CreatePickup("Dropped Health Pickup", pickupPosition, Vector3.one * 0.62f);
    }

    private void CreatePickup(string pickupName, Vector3 localPosition, Vector3 scale)
    {
        GameObject pickup = InstantiateRequired(healthPickupTemplate, Vector3.zero, Quaternion.identity, healthItemRoot);
        pickup.name = pickupName;
        pickup.transform.localPosition = localPosition;
        pickup.transform.localRotation = Quaternion.identity;
        pickup.transform.localScale = scale;

        Collider pickupCollider = pickup.GetComponent<Collider>();
        if (pickupCollider != null)
        {
            pickupCollider.isTrigger = true;
        }

        Rigidbody body = pickup.GetComponent<Rigidbody>();
        if (body != null)
        {
            body.isKinematic = true;
            body.useGravity = false;
        }

        HealthPickup pickupComponent = pickup.GetComponent<HealthPickup>();
        if (pickupComponent == null)
        {
            Debug.LogError("Health pickup template must include HealthPickup.", pickup);
            Destroy(pickup);
            return;
        }

        pickupComponent.Configure(this);
        pickups.Add(pickupComponent);
    }

    public void CollectPickup(HealthPickup pickup)
    {
        if (pickup == null || !pickups.Remove(pickup))
        {
            return;
        }

        health = Mathf.Min(maxHealth, health + healthRestore);
        upgradePoints++;
        GameSfxPlayer.PlayHealthPickup();
        pickup.PlayEffectParticle();
        Destroy(pickup.gameObject);

        if (upgradePoints >= nextUpgradeScore)
        {
            OpenUpgradeChoices();
        }
    }

    internal bool ConsumePickup(HealthPickup pickup)
    {
        if (!pickups.Remove(pickup)) return false;
        pickup.PlayEffectParticle();
        Destroy(pickup.gameObject);
        return true;
    }

    public void NotifyPickupDestroyed(HealthPickup pickup)
    {
        pickups.Remove(pickup);
    }

    public void HandleEnemyLanding(EnemyBall enemy, Vector3 previousVelocity)
    {
        if (enemy == null || previousVelocity.y > -landingDamageVelocity)
        {
            return;
        }

        float damage = -previousVelocity.y - landingDamageVelocity;
        bool critical = UnityEngine.Random.value < luck * 0.12f;
        if (critical)
        {
            damage *= 1.8f;
        }

        DamageEnemy(enemy, damage * enemy.LandingDamageMultiplier, landing: true);
    }

    private void OpenUpgradeChoices()
    {
        upgradeOpen = true;
        Time.timeScale = 0f;
        GameSfxPlayer.PlayUpgradeAvailable();
        GameBgmPlayer.SetUpgradeUiActive(true);
        pendingUpgrades.Clear();

        List<UpgradeKind> pool = new()
        {
            UpgradeKind.ItemDensity,
            UpgradeKind.MaxHealth,
            UpgradeKind.BoostTilt,
            UpgradeKind.Luck
        };

        if (health <= 20f)
        {
            pool.Add(UpgradeKind.SpawnPause);
        }

        player.Skill.AddUpgrades(pool);

        for (int i = 0; i < 3 && pool.Count > 0; i++)
        {
            int index = UnityEngine.Random.Range(0, pool.Count);
            pendingUpgrades.Add(CreateUpgrade(pool[index]));
            pool.RemoveAt(index);
        }

        ShowUpgradeUI();
    }

    private UpgradeOption CreateUpgrade(UpgradeKind kind)
    {
        bool highGrade = UnityEngine.Random.value < 0.16f + luck * 0.08f;
        float multiplier = highGrade ? 1.55f : 1f;
        string grade = highGrade ? "++" : "+";

        return kind switch
        {
            UpgradeKind.ItemDensity => new UpgradeOption(kind, "ingame.upgrade.category.density", "ingame.upgrade.category.density.desc", () =>
            {
                healthSpawnInterval = Mathf.Max(0.75f, healthSpawnInterval - 0.42f * multiplier);
                maxPickups += highGrade ? 4 : 2;
            }, " " + grade),
            UpgradeKind.MaxHealth => new UpgradeOption(kind, "ingame.upgrade.category.maxhealth", "ingame.upgrade.category.maxhealth.desc", () =>
            {
                float increase = 18f * multiplier;
                maxHealth += increase;
                health = Mathf.Min(maxHealth, health + increase);
            }, " " + grade),
            UpgradeKind.BoostTilt => new UpgradeOption(kind, "ingame.upgrade.category.boosttilt", "ingame.upgrade.category.boosttilt.desc", () =>
            {
                plate.UpgradeBoost(multiplier);
            }, " " + grade),
            UpgradeKind.SpawnPause => new UpgradeOption(kind, "ingame.upgrade.category.spawnpause", "ingame.upgrade.category.spawnpause.desc", () =>
            {
                PauseEnemySpawns(enemySpawnPauseUpgradeSeconds * multiplier, resetSpawnTimer: true);
            }, " " + grade, new object[] { enemySpawnPauseUpgradeSeconds * multiplier }),
            UpgradeKind.Luck => new UpgradeOption(kind, "ingame.upgrade.category.luck", "ingame.upgrade.category.luck.desc", () =>
            {
                luck += 0.18f * multiplier;
            }, " " + grade),
            _ => player.Skill.CreateUpgrade(kind, multiplier, grade)
        };
    }

    private void ShowUpgradeUI()
    {
        if (upgradeUI == null)
        {
            return;
        }

        UpgradeUI.UpgradeChoice[] choices = new UpgradeUI.UpgradeChoice[pendingUpgrades.Count];
        for (int i = 0; i < pendingUpgrades.Count; i++)
        {
            Sprite icon = upgradeItemSprite != null ? upgradeItemSprite.GetSprite(pendingUpgrades[i].Kind) : null;
            choices[i] = UpgradeUI.UpgradeChoice.Localized(
                pendingUpgrades[i].TitleKey,
                pendingUpgrades[i].DescriptionKey,
                icon,
                pendingUpgrades[i].TitleSuffix,
                pendingUpgrades[i].DescriptionArguments);
        }

        upgradeUI.ShowLocalized(level + 1, "ingame.upgrade.desc", choices, SelectUpgrade);
    }

    private void SelectUpgrade(int index)
    {
        if (!upgradeOpen || index < 0 || index >= pendingUpgrades.Count)
        {
            return;
        }

        pendingUpgrades[index].Apply();
        level++;
        nextUpgradeScore += 6 + level * 3;
        pendingUpgrades.Clear();
        upgradeOpen = false;
        upgradeUI?.Hide();
        GameBgmPlayer.SetUpgradeUiActive(false);
        Time.timeScale = 1f;
    }

    private void DrawUpgradePanel()
    {
        Rect panel = new Rect(Screen.width * 0.5f - 220f, Screen.height * 0.5f - 128f, 440f, 256f);
        GUI.Box(panel, GetLocalizedText("ingame.upgrade.title", level + 1));
        GUI.Label(new Rect(panel.x + 24f, panel.y + 34f, panel.width - 48f, 24f), GetLocalizedText("ingame.upgrade.desc"));

        for (int i = 0; i < pendingUpgrades.Count; i++)
        {
            UpgradeOption option = pendingUpgrades[i];
            Rect button = new Rect(panel.x + 24f, panel.y + 70f + i * 54f, panel.width - 48f, 42f);
            string title = GetLocalizedText(option.TitleKey) + option.TitleSuffix;
            string description = GetLocalizedText(option.DescriptionKey, option.DescriptionArguments);
            if (GUI.Button(button, $"{title}\n{description}"))
            {
                GameSfxPlayer.PlayUiClick();
                SelectUpgrade(i);
            }
        }
    }

    private string GetLocalizedText(string key, params object[] arguments)
    {
        LocalizedString localizedString = new(localizationTableName, key)
        {
            Arguments = arguments
        };

        return localizedString.GetLocalizedString();
    }

    private void ResumeGame()
    {
        if (!paused) return;
        paused = false;
        resumedFrame = Time.frameCount;
        pauseUI.Hide();
        ingameUILayer?.Restore();
        Time.timeScale = 1f;
    }

    private void RestartPrototype()
    {
        if (gameObject.scene.name == GameplayScene && stageDefiner)
        {
            LoadStage(stageDefiner);
            return;
        }
        Time.timeScale = 1f;
        UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
    }

    private void ReturnToMainMenu()
    {
        Time.timeScale = 1f;

        if (!string.IsNullOrWhiteSpace(mainMenuSceneName))
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene(mainMenuSceneName);
            return;
        }

        UnityEngine.SceneManagement.SceneManager.LoadScene(0);
    }

    internal readonly struct UpgradeOption
    {
        public UpgradeOption(UpgradeKind kind, string titleKey, string descriptionKey, Action apply, string titleSuffix = null, object[] descriptionArguments = null)
        {
            Kind = kind;
            TitleKey = titleKey;
            DescriptionKey = descriptionKey;
            TitleSuffix = titleSuffix;
            DescriptionArguments = descriptionArguments;
            Apply = apply;
        }

        public UpgradeKind Kind { get; }
        public string TitleKey { get; }
        public string DescriptionKey { get; }
        public string TitleSuffix { get; }
        public object[] DescriptionArguments { get; }
        public Action Apply { get; }
    }

    public enum UpgradeKind
    {
        ItemDensity,
        MaxHealth,
        BoostTilt,
        PushCooldown,
        PushPower,
        PushRange,
        SpawnPause,
        Luck
    }
}
