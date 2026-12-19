using UnityEngine;

public sealed class LeadBall : EnemyBall
{
    private LeadDefinition Settings => (LeadDefinition)Definition;
    protected override Color Tint => new Color(0.32f, 0.37f, 0.46f);

    public override void Configure(RockinRackinPrototype owner, float health, GameObject effect = null)
    {
        base.Configure(owner, health, effect);
        Body.mass = owner.PlayerBody.mass * Settings.massMultiplier;
    }

    protected override void HitPlayer(Collision collision)
    {
        Vector3 away = Vector3.ProjectOnPlane(Controller.PlayerBody.position - Body.position, Controller.Stage.up);
        Controller.PlayerBody.AddForce(away.normalized * Settings.pushSpeed, ForceMode.VelocityChange);
    }
}
