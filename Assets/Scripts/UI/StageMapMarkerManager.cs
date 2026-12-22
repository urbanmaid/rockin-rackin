using UnityEngine;

[DisallowMultipleComponent, RequireComponent(typeof(RectTransform))]
public sealed class StageMapMarkerManager : MonoBehaviour
{
    [SerializeField] private StageRoadmap roadmap;
    [SerializeField] private Camera mapCamera;
    [SerializeField] private StageMapMarker markerPrefab;

    private void Start()
    {
        if (!roadmap || !mapCamera || !markerPrefab)
        {
            Debug.LogError("Assign the roadmap, map camera and stage marker prefab.", this);
            return;
        }

        foreach (StageCoor node in roadmap.GetNodes())
        {
            StageMapMarker marker = Instantiate(markerPrefab, transform, false);
            marker.name = "Marker_" + node.name;
            marker.Initialize(node, mapCamera);
        }
    }
}
