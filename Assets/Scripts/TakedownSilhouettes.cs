using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Temporarily suppress the hidden-character passes while keeping the normal
// PlayerVisible / EnemyVisible passes responsible for drawing the actors.
public sealed class TakedownSilhouettes : IDisposable
{
    sealed class FeatureState
    {
        public bool wasActive;
        public int users;
    }

    static readonly Dictionary<ScriptableRendererFeature, FeatureState> sharedStates =
        new Dictionary<ScriptableRendererFeature, FeatureState>();
    readonly HashSet<ScriptableRendererFeature> features = new HashSet<ScriptableRendererFeature>();

    public TakedownSilhouettes()
    {
        Suppress(GraphicsSettings.currentRenderPipeline);
        Suppress(GraphicsSettings.defaultRenderPipeline);
        // Cover quality changes made from the pause menu during an execution.
        for (int index = 0; index < QualitySettings.names.Length; index++)
            Suppress(QualitySettings.GetRenderPipelineAssetAt(index));
    }

    void Suppress(RenderPipelineAsset asset)
    {
        if (!(asset is UniversalRenderPipelineAsset pipeline))
            return;

        foreach (ScriptableRendererData renderer in pipeline.rendererDataList)
        {
            if (renderer == null)
                continue;
            foreach (ScriptableRendererFeature feature in renderer.rendererFeatures)
            {
                if (!(feature is RenderObjects) ||
                    (feature.name != "PlayerHidden" && feature.name != "EnemyHidden") ||
                    !features.Add(feature))
                    continue;

                if (!sharedStates.TryGetValue(feature, out FeatureState state))
                {
                    state = new FeatureState { wasActive = feature.isActive };
                    sharedStates.Add(feature, state);
                }
                state.users++;
                feature.SetActive(false);
            }
        }
    }

    public void Dispose()
    {
        foreach (ScriptableRendererFeature feature in features)
        {
            if (!sharedStates.TryGetValue(feature, out FeatureState state))
                continue;
            // A second execution must not restore a pass still in use by the first.
            if (--state.users > 0)
                continue;
            if (feature != null)
                feature.SetActive(state.wasActive);
            sharedStates.Remove(feature);
        }
        features.Clear();
    }
}
