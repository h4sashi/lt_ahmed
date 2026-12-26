using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Puts the character screen into Game_Menu. The screen draws itself from the shared catalog when it opens.</summary>
public static class CharacterSelectionSetup
{
    [MenuItem("Tools/Lt Ahmed/Setup Character Selection")]
    public static void Setup()
    {
        var manager = UnityEngine.Object.FindFirstObjectByType<NewMenuManager>(FindObjectsInactive.Include);
        if (manager == null) throw new InvalidOperationException("Open Game_Menu before setting up character selection.");
        var data = new SerializedObject(manager); var field = data.FindProperty("characterScreen");
        var old = (CharacterSelectionScreen)field.objectReferenceValue;
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
        var screen = Create(manager.transform); Undo.RegisterCreatedObjectUndo(screen.gameObject, "Setup Character Selection");
        data.Update(); data.FindProperty("characterScreen").objectReferenceValue = screen; data.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
    }
    public static CharacterSelectionScreen Create(Transform parent)
    {
        var rect = NewMenuManager.NewRect("Character Selection", parent); NewMenuManager.Stretch(rect);
        var screen = rect.gameObject.AddComponent<CharacterSelectionScreen>(); rect.gameObject.SetActive(false); return screen;
    }
}
