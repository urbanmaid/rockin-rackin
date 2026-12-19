#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(EnemyEntry))]
public sealed class EnemyEntryDrawer : PropertyDrawer
{
    private static float Row => EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        var definition = property.FindPropertyRelative(nameof(EnemyEntry.definition));
        float height = EditorGUIUtility.singleLineHeight;
        int depth = definition.depth;
        if (definition.NextVisible(true))
        {
            while (definition.depth > depth)
            {
                height += Row;
                if (!definition.NextVisible(false)) break;
            }
        }
        return height;
    }

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);
        var definition = property.FindPropertyRelative(nameof(EnemyEntry.definition));
        var current = definition.managedReferenceValue as EnemyDefinition;
        position.height = EditorGUIUtility.singleLineHeight;
        EnemyKind selected = (EnemyKind)EditorGUI.EnumPopup(position, label, current?.Kind ?? EnemyKind.Copper);
        if (current == null || selected != current.Kind)
        {
            definition.managedReferenceValue = EnemyDefinition.Create(selected);
        }
        else
        {
            EditorGUI.indentLevel++;
            int depth = definition.depth;
            if (definition.NextVisible(true))
            {
                while (definition.depth > depth)
                {
                    position.y += Row;
                    EditorGUI.PropertyField(position, definition, false);
                    if (!definition.NextVisible(false)) break;
                }
            }
            EditorGUI.indentLevel--;
        }
        EditorGUI.EndProperty();
    }
}
#endif
