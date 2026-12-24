using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Ball Skills/Jump")]
public sealed class JumpSkillDefiner : BallSkillDefiner
{
    [Min(0)] public float cooldown = 3f;
    [Min(0)] public float jumpSpeed = 8f;
    public override BallSkill CreateSkill() => new JumpSkill(cooldown, jumpSpeed);
}

internal sealed class JumpSkill : CooldownBallSkill
{
    private readonly float jumpSpeed;
    public JumpSkill(float seconds, float speed) : base(seconds) => jumpSpeed = speed;

    protected override bool Activate(Rigidbody body, IReadOnlyList<EnemyBall> enemies)
    {
        body.AddForce(Vector3.up * jumpSpeed, ForceMode.VelocityChange);
        return true;
    }
}
