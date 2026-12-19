using UnityEngine;

public enum EnemyKind { Copper, GumArabic, Lead, Obsidian, Magnetite, Quartz }

[RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
public sealed class EnemyFactory : MonoBehaviour
{
    [SerializeField] private GameObject EffectParticle;

    public EnemyBall Create(EnemyDefinition definition, RockinRackinPrototype owner, float health, int generatedWave)
    {
        EnemyBall ball = definition.Kind switch
        {
            EnemyKind.GumArabic => gameObject.AddComponent<GumArabicBall>(),
            EnemyKind.Lead => gameObject.AddComponent<LeadBall>(),
            EnemyKind.Obsidian => gameObject.AddComponent<ObsidianBall>(),
            EnemyKind.Magnetite => gameObject.AddComponent<MagnetiteBall>(),
            EnemyKind.Quartz => gameObject.AddComponent<QuartzBall>(),
            _ => gameObject.AddComponent<CopperBall>()
        };
        gameObject.name = definition.Kind.ToString();
        ball.Definition = definition;
        ball.generatedWave = generatedWave;
        ball.Configure(owner, health, EffectParticle);
        return ball;
    }
}
