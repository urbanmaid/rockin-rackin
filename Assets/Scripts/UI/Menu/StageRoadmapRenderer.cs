using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[ExecuteAlways, RequireComponent(typeof(StageRoadmap)), DisallowMultipleComponent]
public sealed class StageRoadmapRenderer : MonoBehaviour
{
    [SerializeField] private Material routeMaterial;
    [SerializeField] private Color routeColor = new(0.72f, 0.56f, 1f);
    [SerializeField, Min(0.01f)] private float width = 0.085f;
    [SerializeField, Min(0)] private float markerGap = 0.75f;
    [SerializeField, Min(0.01f)] private float arrowSize = 0.45f;

    private readonly List<StageCoor> nodes = new();
    private readonly List<Vector3> vertices = new();
    private readonly List<int> triangles = new();
    private readonly List<Color> colors = new();
    private Mesh mesh;
    private MeshRenderer visual;
    private StageRoadmap roadmap;
    private int lastState;

    private void OnEnable()
    {
        roadmap = GetComponent<StageRoadmap>();
        mesh = new Mesh { name = "Stage routes", hideFlags = HideFlags.HideAndDontSave };
        var child = new GameObject("Stage routes") { hideFlags = HideFlags.HideAndDontSave, layer = gameObject.layer };
        child.transform.SetParent(transform, false);
        child.AddComponent<MeshFilter>().sharedMesh = mesh;
        visual = child.AddComponent<MeshRenderer>();
        visual.sortingOrder = -1;
        visual.shadowCastingMode = ShadowCastingMode.Off;
        visual.receiveShadows = false;
        Refresh();
    }

    private void OnDisable()
    {
        if (visual) Release(visual.gameObject);
        if (mesh) Release(mesh);
    }

    private static void Release(Object item)
    {
        if (Application.isPlaying) Destroy(item);
        else DestroyImmediate(item);
    }

    private void LateUpdate()
    {
        if (!roadmap) return;
        int current = ReadState();
        if (current == lastState) return;
        lastState = current;
        Rebuild();
    }

    // Inspect serialized links as well as transforms so Undo and Inspector edits work.
    private int ReadState()
    {
        roadmap.GetComponentsInChildren(true, nodes);
        var state = new System.HashCode();
        state.Add(routeMaterial);
        state.Add(routeColor);
        state.Add(width);
        state.Add(markerGap);
        state.Add(arrowSize);
        foreach (var node in nodes)
        {
            state.Add(node);
            state.Add(transform.InverseTransformPoint(node.transform.position));
            state.Add(node.Next.Count);
            for (int i = 0; i < node.Next.Count; i++)
            {
                var target = node.Next[i];
                state.Add(target ? target : null);
            }
        }
        return state.ToHashCode();
    }

    public void Refresh()
    {
        if (!roadmap) return;
        lastState = ReadState();
        Rebuild();
    }

    private void Rebuild()
    {
        if (!mesh || !visual) return;
        visual.sharedMaterial = routeMaterial;
        vertices.Clear();
        triangles.Clear();
        colors.Clear();
        foreach (var from in nodes)
        {
            Vector3 start = transform.InverseTransformPoint(from.transform.position);
            foreach (var to in from.Next)
            {
                if (!roadmap.HasRoute(from, to)) continue;
                Vector3 end = transform.InverseTransformPoint(to.transform.position);
                AddArrow(start, end, roadmap.HasRoute(to, from));
            }
        }
        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetColors(colors);
        mesh.SetTriangles(triangles, 0);
    }

    private void AddArrow(Vector3 start, Vector3 end, bool paired)
    {
        Vector3 delta = end - start;
        float length = delta.magnitude;
        if (length < 0.001f) return;
        Vector3 direction = delta / length;
        Vector3 side = Vector3.Cross(Vector3.forward, direction).normalized;
        float gap = Mathf.Min(markerGap, length * 0.25f);
        float head = Mathf.Min(arrowSize, (length - gap * 2) * 0.4f);
        Vector3 offset = paired ? side * (head * 0.5f) : Vector3.zero;
        Vector3 tail = start + offset + direction * gap;
        Vector3 tip = end + offset - direction * gap;
        Vector3 neck = tip - direction * head;
        Vector3 halfWidth = side * Mathf.Min(width * 0.5f, head * 0.25f);
        Vector3 wing = side * (head * 0.42f);

        int first = vertices.Count;
        vertices.Add(tail - halfWidth);
        vertices.Add(tail + halfWidth);
        vertices.Add(neck + halfWidth);
        vertices.Add(neck - halfWidth);
        vertices.Add(neck - wing);
        vertices.Add(neck + wing);
        vertices.Add(tip);
        for (int i = first; i < vertices.Count; i++) colors.Add(routeColor);
        Triangle(first, first + 1, first + 2);
        Triangle(first, first + 2, first + 3);
        Triangle(first + 4, first + 5, first + 6);
    }

    private void Triangle(int a, int b, int c)
    {
        triangles.Add(a);
        triangles.Add(b);
        triangles.Add(c);
    }
}
