using UnityEngine;

public abstract class EnemyBall : RollingBallAgent
{
    internal EnemyDefinition Definition { get; set; }
    public int generatedWave { get; internal set; }
    private Vector3 previousVelocity;
    private bool landedThisStep;
    protected abstract Color Tint { get; }
    internal virtual float LandingDamageMultiplier => 1f;
    protected virtual float HomingMultiplier => 1f;
    protected virtual float DamageMultiplier => 1f;

    public override void Configure(RockinRackinPrototype owner, float health, GameObject effect = null)
    {
        base.Configure(owner, health, effect);
        var properties = new MaterialPropertyBlock();
        properties.SetColor("_BaseColor", Tint);
        properties.SetColor("_Color", Tint);
        properties.SetColor("_EmissionColor", Tint * 0.25f);
        GetComponent<Renderer>().SetPropertyBlock(properties);
    }

    protected void FixedUpdate()
    {
        if (PendingDestroy || Controller == null || Controller.PlayerBody == null) return;
        landedThisStep = false;
        previousVelocity = Body.linearVelocity;
        Vector3 toPlayer = Controller.PlayerBody.position - Body.position;
        toPlayer.y = 0f;
        if (toPlayer.sqrMagnitude > 0.2f)
        {
            Body.AddForce(toPlayer.normalized * Controller.EnemyHomingForce * HomingMultiplier, ForceMode.Acceleration);
        }
        ApplyForces();
    }

    protected virtual void ApplyForces() { }
    protected virtual void HitPlayer(Collision collision) { }
    protected virtual void TouchStage(Collision collision) { }

    protected void OnCollisionEnter(Collision collision) => HandleContact(collision, true);
    protected void OnCollisionStay(Collision collision) => HandleContact(collision, false);

    private void HandleContact(Collision collision, bool entering)
    {
        if (PendingDestroy || Controller == null) return;
        if (Controller.IsStageCollider(collision.collider))
        {
            if (collision.contactCount == 0 ||
                Vector3.Dot(collision.GetContact(0).normal, Controller.Stage.up) < 0.5f) return;
            if (entering && !landedThisStep)
            {
                landedThisStep = true;
                Controller.HandleEnemyLanding(this, previousVelocity);
            }
            if (!PendingDestroy) TouchStage(collision);
        }
        else if (collision.rigidbody != null && collision.rigidbody == Controller.PlayerBody)
        {
            Controller.DamagePlayer(Controller.ContactDamage * DamageMultiplier);
            if (entering) HitPlayer(collision);
        }
    }
}
