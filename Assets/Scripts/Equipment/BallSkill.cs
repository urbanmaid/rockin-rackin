using System.Collections.Generic;
using UnityEngine;
using static RockinRackinPrototype;

// Created per run. A skill owns its charge, upgrade values and activation rules.
public abstract class BallSkill
{
    public abstract float ResourceRatio { get; }
    public abstract bool Tick(float dt, bool pressed, bool held, Rigidbody body, IReadOnlyList<EnemyBall> enemies);
    public virtual void AddUpgrades(List<UpgradeKind> pool) { }
    internal virtual UpgradeOption CreateUpgrade(UpgradeKind kind, float multiplier, string grade)
        => throw new System.ArgumentOutOfRangeException(nameof(kind));
}

public abstract class CooldownBallSkill : BallSkill
{
    protected float cooldown;
    private float remaining;

    protected CooldownBallSkill(float seconds) => cooldown = seconds;
    public override float ResourceRatio => cooldown <= 0 ? 1f : Mathf.Clamp01(1f - remaining / cooldown);

    public override bool Tick(float dt, bool pressed, bool held, Rigidbody body, IReadOnlyList<EnemyBall> enemies)
    {
        remaining = Mathf.Max(0f, remaining - dt);
        if (!pressed || remaining > 0f || !Activate(body, enemies)) return false;
        remaining = cooldown;
        return true;
    }

    protected abstract bool Activate(Rigidbody body, IReadOnlyList<EnemyBall> enemies);
}
