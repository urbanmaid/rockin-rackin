using UnityEngine;

public sealed class AmberBall : EnemyBall
{
    private AmberDefinition Settings => (AmberDefinition)Definition;
    protected override Color Tint => new Color(1f, 0.4f, 0.02f);
    protected override float DamageMultiplier => Settings.damageMultiplier;
    internal override float LandingDamageMultiplier => Settings.landingDamageMultiplier;
}
