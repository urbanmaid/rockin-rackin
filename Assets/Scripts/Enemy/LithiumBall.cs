using UnityEngine;

public sealed class LithiumBall : EnemyBall
{
    private LithiumDefinition Settings => (LithiumDefinition)Definition;
    protected override Color Tint => new Color(0.7f, 0.85f, 1f);
    protected override float DamageMultiplier => Settings.damageMultiplier;
    protected override float HomingMultiplier => Settings.homingMultiplier;

    public override void Configure(RockinRackinPrototype owner, float health, GameObject effect = null)
    {
        base.Configure(owner, health, effect);
        Body.mass = owner.PlayerBody.mass * Settings.massMultiplier;
    }
}
