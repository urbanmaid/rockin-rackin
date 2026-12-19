using System;
using UnityEngine;

[Serializable]
public sealed class EnemyEntry
{
    [SerializeReference] public EnemyDefinition definition = new CopperDefinition();

    public EnemyEntry(EnemyDefinition value) => definition = value;
}

[Serializable]
public abstract class EnemyDefinition
{
    public abstract EnemyKind Kind { get; }
    internal EnemyDefinition Copy() => (EnemyDefinition)MemberwiseClone();

    public static EnemyDefinition Create(EnemyKind kind) => kind switch
    {
        EnemyKind.GumArabic => new GumArabicDefinition(),
        EnemyKind.Lead => new LeadDefinition(),
        EnemyKind.Obsidian => new ObsidianDefinition(),
        EnemyKind.Magnetite => new MagnetiteDefinition(),
        EnemyKind.Quartz => new QuartzDefinition(),
        _ => new CopperDefinition()
    };
}

[Serializable]
public sealed class CopperDefinition : EnemyDefinition
{
    public override EnemyKind Kind => EnemyKind.Copper;
}

[Serializable]
public sealed class GumArabicDefinition : EnemyDefinition
{
    public override EnemyKind Kind => EnemyKind.GumArabic;
    [Min(0)] public float lifetime = 4f;
    [Min(0)] public float damagePerSecond = 2f;
}

[Serializable]
public sealed class LeadDefinition : EnemyDefinition
{
    public override EnemyKind Kind => EnemyKind.Lead;
    [Min(1.01f)] public float massMultiplier = 3f;
    [Min(0)] public float pushSpeed = 3f;
}

[Serializable]
public sealed class ObsidianDefinition : EnemyDefinition
{
    public override EnemyKind Kind => EnemyKind.Obsidian;
    [Min(0)] public float splitSpeed = 6f;
}

[Serializable]
public sealed class MagnetiteDefinition : EnemyDefinition
{
    public override EnemyKind Kind => EnemyKind.Magnetite;
    [Min(0)] public float range = 4f;
    [Min(0)] public float acceleration = 8f;
    [Min(0)] public float damageMultiplier = 0.3f;
}

[Serializable]
public sealed class QuartzDefinition : EnemyDefinition
{
    public override EnemyKind Kind => EnemyKind.Quartz;
    [Min(0)] public float growthPerPickup = 0.15f;
    [Min(0)] public float growthThreshold = 1.55f;
    [Min(0)] public float growthFalloff = 4f;
}
