using UnityEngine;

public abstract class BallSkillDefiner : ScriptableObject
{
    public abstract BallSkill CreateSkill();
}
