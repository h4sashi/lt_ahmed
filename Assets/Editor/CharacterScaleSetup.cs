using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CharacterScaleSetup
{
    [MenuItem("Tools/Lt Ahmed/Match Roster Heights To Ahmed")]
    public static void NormalizeRoster()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Normalize model prefabs outside Play mode.");
        foreach (string folder in new[] { "Assets/Prefabs/PlayableCharacters", "Assets/Prefabs/EnemyModels" })
        foreach (string path in AssetDatabase.FindAssets("t:Prefab", new[] { folder }).Select(AssetDatabase.GUIDToAssetPath))
        {
            var model = PrefabUtility.LoadPrefabContents(path);
            GameObject sample = null;
            var previewScene = EditorSceneManager.NewPreviewScene();
            try
            {
                var animator = model.GetComponentInChildren<Animator>();
                if (animator == null || !animator.isHuman) continue;
                // Evaluate a separate instance so saving the fit never bakes
                // animated bone poses into the model prefab.
                sample = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), previewScene);
                sample.hideFlags = HideFlags.HideAndDontSave;
                var sampleAnimator = sample.GetComponentInChildren<Animator>();
                // Menu instances override the outer playable root's position.
                // Store its fit inside that root so the same asset works there.
                Transform visual = model.transform, sampleVisual = sample.transform;
                if (animator.transform != model.transform)
                {
                    model.transform.localPosition = Vector3.zero;
                    model.transform.localScale = Vector3.one;
                    sample.transform.localPosition = Vector3.zero;
                    sample.transform.localScale = Vector3.one;
                    visual = animator.transform;
                    sampleVisual = sampleAnimator.transform;
                }
                sampleAnimator.Rebind();
                sampleAnimator.Update(0f);
                if (!CharacterVisualScale.FitStanding(sampleVisual, sampleAnimator, sample.GetComponentsInChildren<Renderer>(),
                    CharacterVisualScale.Height, 0)) throw new InvalidOperationException("Cannot measure " + path);
                visual.localPosition = sampleVisual.localPosition;
                visual.localScale = sampleVisual.localScale;
                PrefabUtility.SaveAsPrefabAsset(model, path);
            }
            finally
            {
                if (sample != null) UnityEngine.Object.DestroyImmediate(sample);
                PrefabUtility.UnloadPrefabContents(model);
                EditorSceneManager.ClosePreviewScene(previewScene);
            }
        }
        AssetDatabase.SaveAssets();
    }
}
