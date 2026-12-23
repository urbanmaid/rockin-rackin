using UnityEngine;

public sealed class SandstoneBall : EnemyBall
{
    protected override Color Tint => new Color(0.74f, 0.51f, 0.29f);

    protected override void HitPlayer(Collision collision)
    {
        var settings = (SandstoneDefinition)Definition;
        Vector3 point = Controller.Stage.InverseTransformPoint(Controller.PlayerBody.position);
        point.y = 0f;
        Controller.LeaveMark(point, this, settings.lifetime, settings.radius, settings.drag);
        Controller.DestroyEnemy(this, false, true, countsAsKill: false);
    }
}
