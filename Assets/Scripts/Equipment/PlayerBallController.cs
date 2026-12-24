using UnityEngine;

internal sealed class PlayerBallController
{
    public Rigidbody Body { get; }
    public float ContactRadius { get; }
    public BallSkill Skill { get; }
    private readonly RollingBallAgent agent;

    public PlayerBallController(BallDefiner definition, RockinRackinPrototype owner, float health)
    {
        var player = Object.Instantiate(definition.prefab, new Vector3(0, 1.2f, 0), Quaternion.identity, owner.transform);
        player.name = "Player Sphere";
        player.transform.localScale = Vector3.one * definition.size;
        var sphere = player.GetComponent<SphereCollider>();
        ContactRadius = (sphere ? sphere.radius : 0.5f) * definition.size + 0.02f;
        agent = player.GetComponent<RollingBallAgent>();
        agent.Configure(owner, health);
        Body = agent.Body;
        Body.mass = definition.mass;
        Body.linearDamping = definition.linearDamping;
        Skill = definition.skill.CreateSkill();
        player.SetActive(true);
    }

    public bool Tick(float dt, GameplayInput input, System.Collections.Generic.IReadOnlyList<EnemyBall> enemies)
    {
        if (!Skill.Tick(dt, input.SkillPressed, input.SkillHeld, Body, enemies)) return false;
        agent.PlayEffectParticle();
        return true;
    }
}
