using UnityEngine;

public sealed class GumArabicBall : EnemyBall
{
    protected override Color Tint => new Color(0.95f, 0.65f, 0.08f);
    private Vector3 lastPoint;
    private float lastTime = float.NegativeInfinity;

    protected override void TouchStage(Collision collision)
    {
        Vector3 point = Controller.Stage.InverseTransformPoint(collision.GetContact(0).point);
        if (Time.time - lastTime < 0.5f && (point - lastPoint).sqrMagnitude < 0.16f) return;
        Controller.LeaveGum(point, GetComponent<Renderer>(), (GumArabicDefinition)Definition);
        lastTime = Time.time;
        lastPoint = point;
    }
}
