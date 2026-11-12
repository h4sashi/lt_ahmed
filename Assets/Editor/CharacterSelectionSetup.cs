using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Rebuilds the authored native hierarchy from the supplied character atlas.</summary>
public static class CharacterSelectionSetup
{
    const string Art = "Assets/Sprites/Ahmed/Characters/";
    const string Fonts = "Assets/Sprites/All New/Desktop Fonts/TMP/";

    [MenuItem("Tools/Lt Ahmed/Setup Character Selection")]
    public static void Setup()
    {
        var manager = UnityEngine.Object.FindFirstObjectByType<NewMenuManager>(FindObjectsInactive.Include);
        if (manager == null) throw new InvalidOperationException("Open Game_Menu before setting up character selection.");
        var serialized = new SerializedObject(manager);
        var selector = (CharacterSelector)serialized.FindProperty("characters").objectReferenceValue;
        var old = (CharacterSelectionScreen)serialized.FindProperty("characterScreen").objectReferenceValue;
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
        var screen = Create(manager.transform, selector.characters);
        Undo.RegisterCreatedObjectUndo(screen.gameObject, "Setup Character Selection");
        serialized.Update(); serialized.FindProperty("characterScreen").objectReferenceValue = screen; serialized.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
        Selection.activeGameObject = screen.gameObject;
    }

    public static CharacterSelectionScreen Create(Transform parent, Character[] characters)
    {
        var rect = CharacterSelectionScreen.Rect("Character Selection", parent, 0,0,1672,941);
        NewMenuManager.Stretch(rect);
        var screen = rect.gameObject.AddComponent<CharacterSelectionScreen>();
        screen.atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "Lt. Ahmed Character Select UI Atlas.png");
        screen.backdrop = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "Midnight Outpost Watchtower.png");
        screen.regularFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Fonts + "BarlowCondensed-Regular SDF.asset");
        screen.boldFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Fonts + "BarlowCondensed-Bold SDF.asset");
        if (screen.atlas == null || screen.backdrop == null || screen.regularFont == null || screen.boldFont == null)
            throw new InvalidOperationException("Character selection artwork or Barlow fonts are missing.");
        screen.Build(characters);
        rect.gameObject.SetActive(false);
        return screen;
    }

    // Builds the same serialized hierarchy in the isolated native validation fixture.
    public static void ExportFixture()
    {
        WriteFixture();
        EditorApplication.Exit(0);
    }

    public static void WriteFixture()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var fixture = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Fixtures/TacticalMenu.prefab");
        var selector = fixture.GetComponentInChildren<CharacterSelector>(true);
        var parent = new GameObject("Authoring Canvas", typeof(RectTransform));
        var screen = Create(parent.transform, selector.characters);
        PrefabUtility.SaveAsPrefabAsset(screen.gameObject, "Assets/Fixtures/CharacterSelection.prefab");
        AssetDatabase.SaveAssets();
    }
}
