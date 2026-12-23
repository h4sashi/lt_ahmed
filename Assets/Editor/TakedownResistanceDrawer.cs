using UnityEditor;
using UnityEngine;

// One dropdown on the enemy, with a slider only when the chance is its own.
[CustomPropertyDrawer(typeof(TakedownResistance))]
public sealed class TakedownResistanceDrawer : PropertyDrawer
{
    static bool ShowsChance(SerializedProperty mode) =>
        !mode.hasMultipleDifferentValues && mode.enumValueIndex == (int)TakedownResistance.Mode.CustomChance;

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label) =>
        EditorGUIUtility.singleLineHeight * (ShowsChance(property.FindPropertyRelative("mode")) ? 2 : 1) +
        (ShowsChance(property.FindPropertyRelative("mode")) ? EditorGUIUtility.standardVerticalSpacing : 0f);

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        SerializedProperty mode = property.FindPropertyRelative("mode");
        var row = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
        EditorGUI.PropertyField(row, mode, new GUIContent("Takedown Failure", label.tooltip));
        if (!ShowsChance(mode)) return;
        row.y += row.height + EditorGUIUtility.standardVerticalSpacing;
        EditorGUI.indentLevel++;
        EditorGUI.PropertyField(row, property.FindPropertyRelative("chance"), new GUIContent("Fail Chance"));
        EditorGUI.indentLevel--;
    }
}
