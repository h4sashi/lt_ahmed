using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using SixPathStudios.MainMenuUI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Pointer routing through the real modern home prefab and authored character screen.
// No GPU captures: run -nographics after prepare_character_selection_validation.py.
public static class AhmedMenuRegressionValidation
{
    const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic;
    static readonly List<Action> restore = new List<Action>();
    static IEnumerator routine;
    static int checks;
    static double deadline;
    static Camera camera;
    static T Get<T>(object value, string field) => (T)value.GetType().GetField(field, Fields).GetValue(value);
    static void Check(bool condition, string message)
    {
        checks++;
        if (!condition) throw new Exception(message);
    }
    static void SetInt(string key, int value)
    {
        bool exists = PlayerPrefs.HasKey(key); int old = PlayerPrefs.GetInt(key);
        restore.Add(() => { if (exists) PlayerPrefs.SetInt(key, old); else PlayerPrefs.DeleteKey(key); });
        PlayerPrefs.SetInt(key, value);
    }
    static void SetString(string key, string value)
    {
        bool exists = PlayerPrefs.HasKey(key); string old = PlayerPrefs.GetString(key);
        restore.Add(() => { if (exists) PlayerPrefs.SetString(key, old); else PlayerPrefs.DeleteKey(key); });
        PlayerPrefs.SetString(key, value);
    }
    public static void Run()
    {
        GraphicsSettings.defaultRenderPipeline = null; QualitySettings.renderPipeline = null;
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SetInt("SelectedCharacterIndex", 0); SetString("SelectedCharacterId", "ahmed");
        var catalog = AssetDatabase.LoadAssetAtPath<PlayableCharacterCatalog>("Assets/Resources/PlayableCharacters.asset");
        foreach (var entry in catalog.characters) SetInt("CharacterPurchased_" + entry.id, 1);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        deadline = EditorApplication.timeSinceStartup + 90;
        routine = Tests(); EditorApplication.update += Tick; EditorApplication.isPlaying = true;
    }
    static void Tick()
    {
        if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
        try
        {
            if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Menu regression timed out");
            if (!routine.MoveNext()) Finish(null);
        }
        catch (Exception error) { Finish(error); }
    }
    static void Finish(Exception error)
    {
        foreach (var action in restore) action(); PlayerPrefs.Save();
        File.WriteAllText("/private/tmp/lt-ahmed-menu-regression-result.txt", (error == null ? "PASS: " : "FAIL: ") + checks + " checks\n" + error);
        EditorApplication.Exit(error == null ? 0 : 1);
    }
    static void Click(Button button)
    {
        Canvas.ForceUpdateCanvases();
        var rect = (RectTransform)button.transform;
        var pointer = new PointerEventData(EventSystem.current) { position = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center)), button = PointerEventData.InputButton.Left };
        var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(pointer, hits);
        Check(hits.Count > 0 && hits[0].gameObject.GetComponentInParent<Button>() == button,
            "Pointer blocked for " + button.name + ": " + string.Join(",", hits.Take(3).Select(hit => hit.gameObject.name)));
        ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, pointer, ExecuteEvents.pointerClickHandler);
    }
    static IEnumerator Tests()
    {
        yield return null;
        var fixture = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Fixtures/TacticalMenu.prefab"));
        var menu = fixture.GetComponentInChildren<NewMenuManager>(true);
        var selector = Get<CharacterSelector>(menu, "characters");
        var screen = Get<CharacterSelectionScreen>(menu, "characterScreen");
        var home = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/LtAhmedMainMenuUI/Generated/LtAhmedMainMenu.prefab"), menu.transform, false).GetComponent<MainMenuView>();
        var serialized = new SerializedObject(menu); serialized.FindProperty("revampedHome").objectReferenceValue = home; serialized.ApplyModifiedPropertiesWithoutUndo();
        fixture.SetActive(true);
        camera = new GameObject("Menu pointer camera", typeof(Camera)).GetComponent<Camera>();
        camera.orthographic = true; camera.cullingMask = 1 << 5;
        camera.targetTexture = new RenderTexture(1672, 941, 24);
        var canvas = menu.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1;
        float settle = Time.realtimeSinceStartup + 1;
        while (Time.realtimeSinceStartup < settle) yield return null;
        menu.OnAction("Character");
        settle = Time.realtimeSinceStartup + 1;
        while (menu.IsTransitioning || Time.realtimeSinceStartup < settle) yield return null;
        Check(menu.CurrentPage == "Character" && screen.gameObject.activeInHierarchy, "Character page opens");
        Check(!home.IsVisible && !home.visibility.blocksRaycasts && !home.visibility.interactable, "Hidden home screen must not intercept roster input");
        var rows = Get<CharacterSelectionScreen.RosterRow[]>(screen, "rows");
        for (int i = 0; i < rows.Length; i++)
        {
            screen.Roster.verticalNormalizedPosition = 1f - i / (float)(rows.Length - 1);
            Canvas.ForceUpdateCanvases(); yield return null;
            Click(rows[i].button);
            Check(selector.CurrentIndex == i, "Pointer previews character " + i);
            Check(selector.characters[i].character.activeInHierarchy, "Preview model is active for " + i);
            Check(selector.characters.Count(c => c.character.activeSelf) == 1, "Only selected model is active");
            if (screen.SelectControl.interactable) Click(screen.SelectControl);
            Check(selector.SavedIndex == i, "Equip saves character " + i);
        }
        menu.OnAction("Back"); settle = Time.realtimeSinceStartup + 1;
        while (menu.IsTransitioning || Time.realtimeSinceStartup < settle) yield return null;
        Check(home.IsVisible && home.visibility.blocksRaycasts && home.visibility.interactable, "Returning home restores its input");
    }
}
