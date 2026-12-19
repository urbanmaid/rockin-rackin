using UnityEngine;

public sealed class QuartzBall : EnemyBall
{
    protected override Color Tint => new Color(0.92f, 0.55f, 0.87f);

    internal void Absorb(HealthPickup pickup)
    {
        if (PendingDestroy || !Controller.ConsumePickup(pickup)) return;
        float size = transform.localScale.x;
        var settings = (QuartzDefinition)Definition;
        float excess = Mathf.Max(0f, size - settings.growthThreshold);
        float growth = settings.growthPerPickup / (1f + settings.growthFalloff * excess);
        transform.localScale = Vector3.one * (size + growth);
        Body.position += Controller.Stage.up * (growth * 0.5f);
    }
}
