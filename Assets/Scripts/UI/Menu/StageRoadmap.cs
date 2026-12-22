using UnityEngine;

[DisallowMultipleComponent]
public sealed class StageRoadmap : MonoBehaviour
{
    public StageCoor[] GetNodes() => GetComponentsInChildren<StageCoor>(true);

    public bool HasRoute(StageCoor from, StageCoor to) =>
        from && to && from.transform.IsChildOf(transform) &&
        to.transform.IsChildOf(transform) && from.next.Contains(to);
}
