using UnityEngine;

[CreateAssetMenu(menuName = "Scriptable Objects/PlateDefiner")]
public sealed class PlateDefiner : ScriptableObject
{
    public string plateId;
    public string displayName;
    public bool availableAtStart = true;
    public GameObject prefab;
    [Min(0)] public float baseTiltDegrees = 17.5f;
    [Min(0)] public float boostTiltDegrees = 23f;
    [Min(0)] public float tiltSmoothing = 9f;

    [Header("Boundary")]
    [Min(1)] public float fieldSize = 30f;
    public bool useCircularStage = true;
    public Vector2 circularStageCenter;
    [Min(1)] public float circularStageRadius = 16f;

    [Header("Optional lift")]
    [Tooltip("Zero disables additional impulses on sudden tilt.")]
    [Min(0)] public float suddenTiltLiftThreshold;
    [Min(0)] public float suddenTiltLiftImpulse = 7f;
    [Min(0.01f)] public float suddenTiltRadius = 5.5f;
}
