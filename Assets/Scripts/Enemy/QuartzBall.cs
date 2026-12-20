using UnityEngine;

public sealed class QuartzBall : EnemyBall
{
    protected override Color Tint => new Color(0.92f, 0.55f, 0.87f);

    private int pendingGrowth;
    private float nextGrowth;

    internal void Absorb(HealthPickup pickup)
    {
        if (PendingDestroy || !Controller.ConsumePickup(pickup)) return;
        pendingGrowth++;
        TryGrow();
    }

    protected override void ApplyForces() => TryGrow();

    private void TryGrow()
    {
        if (pendingGrowth == 0 || Time.time < nextGrowth) return;
        pendingGrowth--;
        var settings = (QuartzDefinition)Definition;
        float growth = settings.growthPerPickup;
        float size = transform.localScale.x + growth;
        transform.localScale = Vector3.one * size;
        Body.position += Controller.Stage.up * (growth * 0.5f);
        nextGrowth = Time.time + settings.growthInterval *
            (size >= settings.growthThreshold ? settings.intervalMultiplier : 1f);
    }
}
