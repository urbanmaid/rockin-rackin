using UnityEngine;

public sealed class ObsidianBall : EnemyBall
{
    protected override Color Tint => new Color(0.19f, 0.07f, 0.29f);
    private bool shard;
    internal ObsidianBall Sibling { get; set; }

    protected override void HitPlayer(Collision collision)
    {
        if (shard)
        {
            Controller.DestroyEnemy(this, true, true);
            return;
        }
        if (collision.relativeVelocity.magnitude < ((ObsidianDefinition)Definition).splitSpeed) return;
        Vector3 side = Vector3.Cross(Controller.Stage.up, Body.position - Controller.PlayerBody.position);
        Controller.SplitObsidian(this, side.sqrMagnitude > 0.001f ? side.normalized : Controller.Stage.right);
    }

    internal void MakeShard(Vector3 position, Vector3 velocity)
    {
        shard = true;
        gameObject.name = "Obsidian Shard";
        transform.localScale = Vector3.one * 0.55f;
        Body.mass *= 0.5f;
        Body.position = position;
        Body.linearVelocity = velocity;
    }
}
