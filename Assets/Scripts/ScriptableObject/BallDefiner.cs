using UnityEngine;

[CreateAssetMenu(menuName = "Scriptable Objects/BallDefiner")]
public sealed class BallDefiner : ScriptableObject
{
    public string ballId;
    public string displayName;
    public bool availableAtStart = true;
    public GameObject prefab;
    public BallSkillDefiner skill;
    [Min(0.01f)] public float size = 1.1f;
    [Min(0.01f)] public float mass = 0.5f;
    [Min(0)] public float linearDamping = 0.025f;
}
