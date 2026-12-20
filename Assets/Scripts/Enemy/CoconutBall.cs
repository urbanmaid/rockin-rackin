using UnityEngine;

public sealed class CoconutBall : TrailBall
{
    protected override Color Tint => new Color(0.96f, 0.91f, 0.75f);

    protected override void LeaveTrail(Vector3 point)
    {
        Controller.LeaveMark(point, this, ((CoconutDefinition)Definition).lifetime, 0.5f, 0f);
    }
}
