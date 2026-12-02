// ============ Editor/FlagConditionDrawer.cs ============
using UnityEditor;
using UnityEngine;

/// <summary>
/// 根据 FlagCondition.flagType 仅绘制对应的单一 ScriptableObject 引用字段，避免误选或冗余空槽位。
/// </summary>
[CustomPropertyDrawer(typeof(FlagCondition))]
public class FlagConditionDrawer : PropertyDrawer
{
    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        => EditorGUIUtility.singleLineHeight * 2f + EditorGUIUtility.standardVerticalSpacing * 2f;

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);

        float lineHeight = EditorGUIUtility.singleLineHeight;
        float spacing = EditorGUIUtility.standardVerticalSpacing;

        var typeProp = property.FindPropertyRelative("flagType");
        var mustExistProp = property.FindPropertyRelative("mustExist");

        var topRect = new Rect(position.x, position.y, position.width, lineHeight);
        float toggleWidth = 90f;
        var typeRect = new Rect(topRect.x, topRect.y, topRect.width - toggleWidth - 6f, lineHeight);
        var existRect = new Rect(typeRect.xMax + 6f, topRect.y, toggleWidth, lineHeight);

        EditorGUI.PropertyField(typeRect, typeProp, GUIContent.none);
        mustExistProp.boolValue = EditorGUI.ToggleLeft(existRect, "Must Exist", mustExistProp.boolValue);

        var targetRect = new Rect(position.x, position.y + lineHeight + spacing, position.width, lineHeight);
        var flagType = (WorldFlagType)typeProp.enumValueIndex;
        SerializedProperty targetProp = flagType switch
        {
            WorldFlagType.TaskAccepted or WorldFlagType.TaskCompleted => property.FindPropertyRelative("task"),
            WorldFlagType.ItemGained => property.FindPropertyRelative("item"),
            WorldFlagType.Interacted => property.FindPropertyRelative("interactable"),
            _ => null
        };

        if (targetProp != null)
            EditorGUI.PropertyField(targetRect, targetProp, new GUIContent("Target"));

        EditorGUI.EndProperty();
    }
}
