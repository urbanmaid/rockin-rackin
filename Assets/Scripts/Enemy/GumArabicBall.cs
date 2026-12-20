using UnityEngine;

public sealed class GumArabicBall : TrailBall
{
    protected override Color Tint => new Color(0.95f, 0.65f, 0.08f);
    protected override void LeaveTrail(Vector3 point)
    {
        var settings = (GumArabicDefinition)Definition;
        Controller.LeaveMark(point, this, settings.lifetime, 0.5f, settings.drag);
    }
}

public abstract class TrailBall : EnemyBall
{
    protected abstract void LeaveTrail(Vector3 point);
    private Vector3 lastPoint;
    private float lastTime = float.NegativeInfinity;

    protected override void TouchStage(Collision collision)
    {
        Vector3 point = Controller.Stage.InverseTransformPoint(collision.GetContact(0).point);
        if (Time.time - lastTime < 0.5f && (point - lastPoint).sqrMagnitude < 0.16f) return;
        LeaveTrail(point);
        lastTime = Time.time;
        lastPoint = point;
    }
}
