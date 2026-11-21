using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace SixPathStudios.PauseUI
{
    /// <summary>Captures only the gameplay camera, then blurs that frozen frame behind the UI.</summary>
    public sealed class PauseBackgroundBlur : MonoBehaviour
    {
        public RawImage background;
        public Material blurMaterial;
        [Range(1f, 4f)] public float radius = 2f;
        private RenderTexture snapshot;
        public bool IsCaptured => snapshot != null && background != null && background.enabled;

        public void Capture(Camera camera)
        {
            Clear();
            if (camera == null || background == null || blurMaterial == null) return;
            // Half-size camera render, quarter-size blur. No per-frame render cost while paused.
            int width = Mathf.Max(4, camera.pixelWidth / 2);
            int height = Mathf.Max(4, camera.pixelHeight / 2);
            var source = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            var temporary = RenderTexture.GetTemporary(Mathf.Max(2, width / 2), Mathf.Max(2, height / 2), 0, RenderTextureFormat.ARGB32);
            var previous = RenderTexture.active;
            try
            {
                if (GraphicsSettings.currentRenderPipeline != null)
                    RenderPipeline.SubmitRenderRequest(camera, new UniversalRenderPipeline.SingleCameraRequest { destination = source });
                else
                {
                    var originalTarget = camera.targetTexture;
                    try { camera.targetTexture = source; camera.Render(); }
                    finally { camera.targetTexture = originalTarget; }
                }
                snapshot = new RenderTexture(temporary.width, temporary.height, 0, RenderTextureFormat.ARGB32)
                { name = "Paused Gameplay Blur", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                snapshot.Create();
                Graphics.Blit(source, snapshot);
                for (int i = 0; i < 3; i++)
                {
                    blurMaterial.SetVector("_Direction", new Vector4(radius, 0, 0, 0));
                    Graphics.Blit(snapshot, temporary, blurMaterial);
                    blurMaterial.SetVector("_Direction", new Vector4(0, radius, 0, 0));
                    Graphics.Blit(temporary, snapshot, blurMaterial);
                }
                background.texture = snapshot;
                background.enabled = true;
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(source);
                RenderTexture.ReleaseTemporary(temporary);
            }
        }

        public void Clear()
        {
            if (background != null) { background.texture = null; background.enabled = false; }
            if (snapshot == null) return;
            snapshot.Release();
            Destroy(snapshot);
            snapshot = null;
        }
        private void OnDestroy() { Clear(); }
    }
}
