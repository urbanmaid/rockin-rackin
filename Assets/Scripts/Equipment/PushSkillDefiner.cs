using System.Collections.Generic;
using UnityEngine;
using static RockinRackinPrototype;

[CreateAssetMenu(menuName = "Ball Skills/Push")]
public sealed class PushSkillDefiner : BallSkillDefiner
{
    [Min(0)] public float cooldown = 5;
    [Min(0.01f)] public float radius = 5;
    [Min(0)] public float impulse = 15;
    [Min(0)] public float attributionSeconds = 2.5f;
    public override BallSkill CreateSkill() => new PushSkill(this);
}

internal sealed class PushSkill : CooldownBallSkill
{
    private float pushRadius, pushImpulse;
    private readonly float pushRingOutAttributionSeconds;

    public PushSkill(PushSkillDefiner definition) : base(definition.cooldown)
    {
        pushRadius = definition.radius;
        pushImpulse = definition.impulse;
        pushRingOutAttributionSeconds = definition.attributionSeconds;
    }

    protected override bool Activate(Rigidbody playerBody, IReadOnlyList<EnemyBall> enemies)
    {
        Vector3 playerPosition = playerBody.position;
        for (int i = enemies.Count - 1; i >= 0; i--)
        {
            EnemyBall enemy = enemies[i];
            if (enemy == null)
            {
                continue;
            }

            Vector3 offset = enemy.transform.position - playerPosition;
            float distance = offset.magnitude;
            if (distance > pushRadius)
            {
                continue;
            }

            Vector3 direction = offset.normalized;
            direction.y = 0.35f;
            float forceFactor = 1f - distance / pushRadius;
            if (forceFactor <= 0f)
            {
                continue;
            }

            enemy.MarkAffectedByPushForceField(pushRingOutAttributionSeconds);
            enemy.Body.AddForce(direction.normalized * pushImpulse * forceFactor, ForceMode.Impulse);
        }
        return true;
    }

    public override void AddUpgrades(List<UpgradeKind> pool)
    {
        pool.Add(UpgradeKind.PushCooldown);
        pool.Add(UpgradeKind.PushPower);
        pool.Add(UpgradeKind.PushRange);
    }

    internal override UpgradeOption CreateUpgrade(UpgradeKind kind, float multiplier, string grade)
    {
        return kind switch
        {
            UpgradeKind.PushCooldown => new UpgradeOption(kind, "ingame.upgrade.category.pushcooldown", "ingame.upgrade.category.pushcooldown.desc", () =>
            {
                cooldown = Mathf.Max(1.2f, cooldown - 0.7f * multiplier);
            }, " " + grade),
            UpgradeKind.PushPower => new UpgradeOption(kind, "ingame.upgrade.category.pushpower", "ingame.upgrade.category.pushpower.desc", () =>
            {
                pushImpulse += 3.5f * multiplier;
            }, " " + grade),
            UpgradeKind.PushRange => new UpgradeOption(kind, "ingame.upgrade.category.pushrange", "ingame.upgrade.category.pushrange.desc", () =>
            {
                pushRadius += 0.85f * multiplier;
            }, " " + grade),
            _ => base.CreateUpgrade(kind, multiplier, grade)
        };
    }
}
