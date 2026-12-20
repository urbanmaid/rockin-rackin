using UnityEngine;

public sealed class MagnetiteBall : EnemyBall
{
    private MagnetiteDefinition Settings => (MagnetiteDefinition)Definition;
    protected override Color Tint => new Color(0.08f, 0.4f, 0.7f);
    protected override float DamageMultiplier => Settings.damageMultiplier;

    protected override void ApplyForces()
    {
        float range = Settings.range;
        var enemies = Controller.Enemies;
        for (int i = 0; i < enemies.Count; i++)
        {
            EnemyBall other = enemies[i];
            if (other == null || other == this) continue;
            Vector3 delta = Body.position - other.Body.position;
            if (delta.sqrMagnitude < range * range)
            {
                other.Body.AddForce(delta.normalized * Settings.acceleration, ForceMode.Acceleration);
            }
        }

        // Pickups are kinematic children of the plate. Keep them on its surface.
        foreach (var pickup in Controller.Pickups)
        {
            if (pickup == null) continue;
            Vector3 delta = Body.position - pickup.transform.position;
            if (delta.sqrMagnitude >= range * range) continue;
            Vector3 planar = Vector3.ProjectOnPlane(delta, Controller.Stage.up);
            pickup.transform.position += Vector3.ClampMagnitude(planar, Settings.pickupSpeed * Time.fixedDeltaTime);
        }
    }
}
