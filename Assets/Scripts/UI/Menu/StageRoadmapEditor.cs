#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

[CustomEditor(typeof(StageRoadmap))]
public sealed class StageRoadmapEditor : Editor
{
    public override void OnInspectorGUI()
    {
        if (GUILayout.Button("Edit Stage Roadmap"))
            StageRoadmapWindow.Open((StageRoadmap)target);
    }
}

internal sealed class StageRoadmapWindow : EditorWindow
{
    [SerializeField] private StageRoadmap map;
    private RoadmapView view;

    public static void Open(StageRoadmap target)
    {
        var window = GetWindow<StageRoadmapWindow>("Stage Roadmap");
        window.map = target;
        window.Refresh();
    }

    private void OnEnable() => Undo.undoRedoPerformed += Refresh;
    private void OnDisable() => Undo.undoRedoPerformed -= Refresh;
    public void CreateGUI() => Refresh();

    private void Refresh()
    {
        rootVisualElement.Clear();
        if (!map) return;
        var toolbar = new Toolbar();
        toolbar.Add(new ToolbarButton(() => view.AddStage(view.layout.size / 2)) { text = "+ Stage" });
        toolbar.Add(new ToolbarButton(() => view.FrameAll()) { text = "Frame All" });
        toolbar.Add(new ToolbarButton(Refresh) { text = "Refresh" });
        toolbar.Add(new Label("Next → In     |     Delete removes a route or StageCoor component"));
        rootVisualElement.Add(toolbar);
        view = new RoadmapView(map);
        rootVisualElement.Add(view);
        view.schedule.Execute(() => view.FrameAll());
    }
}

internal sealed class RoadmapView : GraphView
{
    private readonly StageRoadmap map;
    private readonly Dictionary<StageCoor, Node> cards = new();
    private static readonly Vector2 Scale = new(36, -36);

    public RoadmapView(StageRoadmap target)
    {
        map = target;
        style.flexGrow = 1;
        SetupZoom(0.15f, 2f);
        this.AddManipulator(new ContentDragger());
        this.AddManipulator(new SelectionDragger());
        this.AddManipulator(new RectangleSelector());
        var grid = new GridBackground();
        Insert(0, grid);
        grid.StretchToParentSize();

        foreach (var stage in map.GetNodes()) DrawCard(stage);
        foreach (var pair in cards)
        {
            var output = pair.Value.outputContainer.Q<Port>();
            foreach (var next in pair.Key.Next)
                if (next && cards.TryGetValue(next, out var destination))
                    AddElement(output.ConnectTo(destination.inputContainer.Q<Port>()));
        }
        graphViewChanged = ApplyChanges;
    }

    public override List<Port> GetCompatiblePorts(Port start, NodeAdapter adapter) =>
        ports.ToList().Where(p => p.direction != start.direction && p.node != start.node &&
            !start.connections.Any(e => e.input == p || e.output == p)).ToList();

    public override void BuildContextualMenu(ContextualMenuPopulateEvent evt)
    {
        base.BuildContextualMenu(evt);
        Vector2 point = this.WorldToLocal(evt.mousePosition);
        evt.menu.AppendAction("Add Stage", _ => AddStage(point));
    }

    public void AddStage(Vector2 point)
    {
        if (!map) return;
        Vector2 pos = this.ChangeCoordinatesTo(contentViewContainer, point);
        var go = new GameObject("Stage " + (cards.Count + 1));
        Undo.RegisterCreatedObjectUndo(go, "Add stage");
        Undo.SetTransformParent(go.transform, map.transform, "Parent stage");
        Undo.RecordObject(go.transform, "Position stage");
        go.transform.localRotation = Quaternion.identity;
        go.transform.localPosition = new Vector3(pos.x / Scale.x, pos.y / Scale.y, 0);
        DrawCard(Undo.AddComponent<StageCoor>(go));
        Selection.activeGameObject = go;
    }

    private void DrawCard(StageCoor stage)
    {
        var card = new Node { title = stage.name, userData = stage };
        cards.Add(stage, card);
        var input = card.InstantiatePort(Orientation.Horizontal, Direction.Input, Port.Capacity.Multi, typeof(StageDefiner));
        var output = card.InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Multi, typeof(StageDefiner));
        input.portName = "In";
        output.portName = "Next →";
        card.inputContainer.Add(input);
        card.outputContainer.Add(output);
        var field = new ObjectField { objectType = typeof(StageDefiner), allowSceneObjects = false, value = stage.Stage };
        field.RegisterValueChangedCallback(evt =>
        {
            Undo.RecordObject(stage, "Assign stage");
            stage.stage = (StageDefiner)evt.newValue;
            PrefabUtility.RecordPrefabInstancePropertyModifications(stage);
        });
        card.extensionContainer.Add(field);
        card.extensionContainer.Add(new Button(() => Selection.activeGameObject = stage.gameObject) { text = "Select in Hierarchy" });
        card.RefreshExpandedState();
        card.RefreshPorts();
        Vector2 position = map.transform.InverseTransformPoint(stage.transform.position);
        card.SetPosition(new Rect(Vector2.Scale(position, Scale), new Vector2(240, 120)));
        card.style.width = 240;
        AddElement(card);
    }

    private GraphViewChange ApplyChanges(GraphViewChange change)
    {
        if (!map) return change;
        if (change.movedElements != null)
        {
            foreach (Node card in change.movedElements.OfType<Node>())
            {
                Transform t = ((StageCoor)card.userData).transform;
                Vector2 p = card.GetPosition().position;
                float z = map.transform.InverseTransformPoint(t.position).z;
                Undo.RecordObject(t, "Move stage");
                t.position = map.transform.TransformPoint(p.x / Scale.x, p.y / Scale.y, z);
                PrefabUtility.RecordPrefabInstancePropertyModifications(t);
            }
        }
        if (change.elementsToRemove != null)
        {
            foreach (Edge edge in change.elementsToRemove.OfType<Edge>()) SetRoute(edge, false);
            foreach (Node card in change.elementsToRemove.OfType<Node>())
            {
                var stage = (StageCoor)card.userData;
                cards.Remove(stage);
                foreach (var source in cards.Keys)
                {
                    if (!source.next.Contains(stage)) continue;
                    Undo.RecordObject(source, "Remove incoming route");
                    source.next.Remove(stage);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(source);
                }
                Undo.DestroyObjectImmediate(stage);
            }
        }
        change.edgesToCreate?.RemoveAll(edge => !SetRoute(edge, true));
        return change;
    }

    private static bool SetRoute(Edge edge, bool add)
    {
        var from = (StageCoor)edge.output.node.userData;
        var to = (StageCoor)edge.input.node.userData;
        if (!from || !to || from == to || from.next.Contains(to) == add) return false;
        Undo.RecordObject(from, "Edit stage route");
        if (add) from.next.Add(to);
        else from.next.Remove(to);
        PrefabUtility.RecordPrefabInstancePropertyModifications(from);
        return true;
    }
}
#endif
