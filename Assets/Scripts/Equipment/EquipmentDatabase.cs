using UnityEngine;

[CreateAssetMenu(menuName = "Scriptable Objects/Equipment Database")]
public sealed class EquipmentDatabase : ScriptableObject
{
    public BallDefiner[] balls;
    public PlateDefiner[] plates;
}
