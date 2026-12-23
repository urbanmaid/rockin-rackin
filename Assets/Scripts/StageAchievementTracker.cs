using System;
using System.Collections.Generic;

// One instance per run. All timestamps are gameplay seconds, excluding pauses.
public sealed class StageAchievementTracker
{
    private readonly Achievement[] goals;
    private readonly bool[] earned;
    private readonly Queue<float>[] windows;
    private readonly int clearWave;
    private int lastWave, qualifyingWaves, landingKills, frameKills, lastFrame = -1;
    private float minimumHealth, lastHit;
    private bool fell, hit, usedBall, usedCatalyst;
    public bool Cleared { get; private set; }
    public event Action<Achievement> Unlocked;

    public StageAchievementTracker(Achievement[] goals, int clearWave, float initialHealth)
    {
        this.goals = goals ?? Array.Empty<Achievement>();
        this.clearWave = Math.Max(1, clearWave);
        minimumHealth = initialHealth;
        earned = new bool[this.goals.Length];
        windows = new Queue<float>[earned.Length];
    }

    public bool IsEarned(int slot) => earned[slot];

    private void Award(int slot)
    {
        earned[slot] = true;
        Unlocked?.Invoke(goals[slot]);
    }

    public void RecordFall() => fell = true;
    public void RecordBallSkill() => usedBall = true;
    public void RecordCatalyst() => usedCatalyst = true;
    public void RecordHealth(float health) => minimumHealth = Math.Min(minimumHealth, health);

    public void RecordHit(float time)
    {
        hit = true;
        lastHit = time;
    }

    public void RecordKill(float time, int frame, bool landing)
    {
        if (landing) landingKills++;
        frameKills = frame == lastFrame ? frameKills + 1 : 1;
        lastFrame = frame;
        for (int i = 0; i < goals.Length; i++)
        {
            var goal = goals[i];
            if (earned[i] || goal == null) continue;
            switch (goal.kind)
            {
                case AchievementKind.LandingKills:
                    if (landingKills >= goal.target) Award(i);
                    break;
                case AchievementKind.SimultaneousKills:
                    if (frameKills >= goal.target) Award(i);
                    break;
                case AchievementKind.TimedKills:
                    var times = windows[i] ??= new Queue<float>();
                    while (times.Count > 0 && time - times.Peek() > goal.seconds) times.Dequeue();
                    times.Enqueue(time);
                    if (times.Count >= goal.target) Award(i);
                    break;
            }
        }
    }

    public void Evaluate(float time, int score, int wave, int level)
    {
        while (lastWave < wave)
            if (++lastWave >= level) qualifyingWaves++;

        // Entering wave N+1 completes wave N. Clear-only conditions run once.
        bool clearing = !Cleared && wave > clearWave;
        Cleared |= clearing;
        for (int i = 0; i < goals.Length; i++)
        {
            var goal = goals[i];
            if (earned[i] || goal == null) continue;
            bool passed = goal.kind switch
            {
                AchievementKind.Score => score >= goal.target,
                AchievementKind.TimedScore => time <= goal.seconds && score >= goal.target,
                AchievementKind.WaveAtLeastLevel => qualifyingWaves >= goal.target,
                AchievementKind.HitlessSeconds => time - lastHit >= goal.seconds,
                AchievementKind.NoFalls => clearing && !fell,
                AchievementKind.NoHits => clearing && !hit,
                AchievementKind.MinimumHealth => clearing && minimumHealth >= goal.target,
                AchievementKind.NoBallSkill => clearing && !usedBall,
                AchievementKind.NoCatalyst => clearing && !usedCatalyst,
                _ => false
            };
            if (passed) Award(i);
        }
    }
}
