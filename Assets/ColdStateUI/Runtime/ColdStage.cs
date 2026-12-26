using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace SleepySailor.ColdStateUI
{
    /// <summary>One of the small 3D scenes behind the menus. It lives far below the world on its own layer and is
    /// drawn into a picture at no more than 30 frames a second. Built by Tools > Cold State.</summary>
    [DisallowMultipleComponent]
    public sealed class ColdStage : MonoBehaviour
    {
        public const int Layer = 30, Mask = 1 << Layer;
        public const string Campfire = "ColdCampfire", Yard = "ColdYard", Lane = "ColdLane";
        [Header("Camera")]
        public Vector3 eye = new Vector3(0, 1.35f, 6.9f), target = new Vector3(0, 1, 0);
        public float fieldOfView = 22;
        [Tooltip("Where the subject sits across the 1688-wide design.")] public float centre = 880;
        [Tooltip("What must stay in view, in metres left and right of the subject. The lit title counts by itself.")] public Vector2 reach;
        [Tooltip("Space the page's controls take from the left and right edges, in design units. 0 turns fitting off.")] public Vector2 room;
        [Tooltip("The largest the subject is ever drawn.")] public float most = 1;
        [Tooltip("The lowest place on the page the subject may stand, or 0.")] public float floor;
        public float drift, driftSeconds = 48;
        [Range(.2f, 1), Tooltip("Below 1 the picture is drawn small and stretched, which softens it cheaply.")] public float sharpness = 1;
        [Header("Air")]
        public Color sky = Color.black, fog = Color.black, ambient = new Color(.1f, .12f, .16f);
        public float fogStart = 8, fogEnd = 30;
        [Header("Parts")]
        public Light fire;
        public GameObject crate, titleRoot;
        public TMP_Text title, detail;
        public Transform titleBar;

        public Transform Subject { get; private set; }
        public Camera View { get; private set; }
        public bool Hold { get; set; }
        public bool Drawn => frames > 1;
        readonly Dictionary<Light, int> muted = new Dictionary<Light, int>();
        RawImage output; RenderTexture picture;
        float fireStrength, next, started; int frames;
        bool fogBefore; Color fogColorBefore, ambientBefore; FogMode fogModeBefore; float fogStartBefore, fogEndBefore; AmbientMode ambientModeBefore;

        // Every open scene has a place of its own. Only the newest is awake: it covers the ones before it.
        static readonly List<ColdStage> open = new List<ColdStage>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Forget() => open.Clear();
        static Vector3 FreePlace()
        {
            for (int slot = 0; ; slot++)
            {
                var place = new Vector3(slot * 400, -1000, 0); bool taken = false;
                foreach (var stage in open) taken |= stage != null && (stage.transform.position - place).sqrMagnitude < 1;
                if (!taken) return place;
            }
        }

        public static ColdStage Create(string resource, RawImage target)
        {
            var prefab = Resources.Load<GameObject>(resource); return prefab == null ? null : Create(prefab, target);
        }
        public static ColdStage Create(GameObject prefab, RawImage target)
        {
            var stage = Instantiate(prefab, FreePlace(), Quaternion.identity).GetComponent<ColdStage>();
            stage.gameObject.name = prefab.name; stage.Begin(target); return stage;
        }

        public void Begin(RawImage target)
        {
            output = target; started = Time.unscaledTime;
            foreach (var other in open) if (other != null) other.gameObject.SetActive(false); open.Add(this);
            foreach (var light in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (!light.transform.IsChildOf(transform) && (light.cullingMask & Mask) != 0) { muted[light] = light.cullingMask; light.cullingMask &= ~Mask; }
            Subject = new GameObject("Subject").transform; Subject.SetParent(transform, false);
            Adopt(gameObject);
            if (fire != null) fireStrength = fire.intensity;
            // The same clip on several people starts at a different moment for each, so nobody moves in step.
            int person = 0; foreach (var animator in GetComponentsInChildren<Animator>()) animator.Play(0, 0, Mathf.Repeat(person++ * .37f, 1));
            View = new GameObject("Stage Camera").AddComponent<Camera>(); View.transform.SetParent(transform, false);
            View.cullingMask = Mask; View.clearFlags = CameraClearFlags.SolidColor; View.backgroundColor = sky;
            View.nearClipPlane = .1f; View.farClipPlane = Mathf.Max(60, fogEnd * 1.6f); View.useOcclusionCulling = false; View.allowHDR = false; View.depth = -20;
            var data = View.GetUniversalAdditionalCameraData(); data.renderPostProcessing = false; data.renderShadows = true;
            data.requiresColorOption = CameraOverrideOption.Off; data.requiresDepthOption = CameraOverrideOption.Off;
            RenderPipelineManager.beginCameraRendering += Before; RenderPipelineManager.endCameraRendering += After;
            Compose();
        }

        /// <summary>Gives a new model the stage's layer and its own gentle ambient light.</summary>
        public void Adopt(GameObject root)
        {
            foreach (Transform item in root.GetComponentsInChildren<Transform>(true)) item.gameObject.layer = Layer;
            var light = new SphericalHarmonicsL2(); light.AddAmbientLight(ambient.linear);
            var values = new[] { light }; var block = new MaterialPropertyBlock();
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.GetComponent<TMP_Text>() != null || renderer is ParticleSystemRenderer) continue;
                renderer.GetPropertyBlock(block); block.CopySHCoefficientArraysFrom(values);
                renderer.lightProbeUsage = LightProbeUsage.CustomProvided; renderer.SetPropertyBlock(block); block.Clear();
            }
        }

        public void SetShot(Vector3 from, Vector3 to, float view, float across) { eye = from; target = to; fieldOfView = view; centre = across; Compose(); }

        /// <summary>The name lit up on the container wall. An empty name hides it.</summary>
        public void SetTitle(string heading, string line)
        {
            if (titleRoot == null) return;
            titleRoot.SetActive(!string.IsNullOrEmpty(heading)); if (!titleRoot.activeSelf) return;
            title.text = heading.ToUpperInvariant(); detail.text = line ?? "";
            title.ForceMeshUpdate();
            // The bar and the line sit under however many rows the name needs.
            float bottom = title.transform.localPosition.y + title.textBounds.min.y;
            titleBar.localPosition = new Vector3(titleBar.localPosition.x, bottom - .1f, titleBar.localPosition.z);
            detail.transform.localPosition = new Vector3(detail.transform.localPosition.x, bottom - .2f, detail.transform.localPosition.z);
        }

        public void Compose()
        {
            if (View == null || output == null) return;
            var area = output.rectTransform.rect; if (area.width <= 0 || area.height <= 0) return;
            float aspect = area.width / area.height;
            int width = Mathf.Clamp(Mathf.RoundToInt(Mathf.Min(Screen.width > 0 ? Screen.width : 1688, 1688) * sharpness), 320, 1688), height = Mathf.Max(1, Mathf.RoundToInt(width / aspect));
            if (picture == null || picture.width != width || picture.height != height)
            {
                View.targetTexture = null; if (picture != null) { picture.Release(); Kill(picture); }
                picture = new RenderTexture(width, height, 24) { name = name + " picture", antiAliasing = sharpness < 1 ? 1 : 2, filterMode = FilterMode.Bilinear }; picture.Create();
                View.targetTexture = picture; output.texture = picture; frames = 0;
            }
            Aim(View, aspect, Hold || drift <= 0 ? 0 : Mathf.Sin((Time.unscaledTime - started) * Mathf.PI * 2 / Mathf.Max(1, driftSeconds)) * drift);
        }

        /// <summary>Points a camera the way this stage is meant to be seen, whatever the screen shape.</summary>
        public void Aim(Camera view, float aspect, float sway)
        {
            // Same page size rule as ColdFrame, so the subject stays level with the controls on every screen shape.
            if (titleRoot != null)
            {
                // A wide shot would shrink the name on the wall, so the name grows with it.
                float grow = Mathf.Clamp(Mathf.Tan(fieldOfView * .5f * Mathf.Deg2Rad) * Vector3.Distance(eye, target) / 1.341f, 1, 1.35f); var at = titleRoot.transform.localPosition;
                titleRoot.transform.localScale = Vector3.one * grow; titleRoot.transform.localPosition = new Vector3(at.x, 1.6f * (1 - grow), at.z);
            }
            float page = Mathf.Max(ColdTheme.Reference.y, 1360 / aspect), wide = page * aspect, half = ColdTheme.Reference.y * .5f, open = Mathf.Tan(fieldOfView * .5f * Mathf.Deg2Rad);
            view.transform.localPosition = eye; view.transform.LookAt(transform.TransformPoint(target));
            float zoom = 1, across = wide * .5f + centre - ColdTheme.Reference.x * .5f, up = 0;
            if (room != Vector2.zero)
            {
                // Everything that matters goes into the space the controls leave free. When that is narrow, the shot widens.
                Vector2 On(Vector3 point) { var at = view.transform.InverseTransformPoint(transform.TransformPoint(point)); return new Vector2(at.x, at.y) * (half / (open * Mathf.Max(.1f, at.z))); }
                float metre = half / (open * Vector3.Distance(eye, target)), before = reach.x * metre, after = reach.y * metre;
                if (titleRoot != null && titleRoot.activeSelf) before = Mathf.Max(before, 8 - On(new Vector3(titleRoot.transform.localPosition.x, 1.6f, titleRoot.transform.localPosition.z)).x);
                float left = room.x, right = wide - room.y;
                if (Application.isPlaying && Screen.width > 0) { var safe = Screen.safeArea; left += wide * safe.xMin / Screen.width; right -= wide * (Screen.width - safe.xMax) / Screen.width; }
                zoom = Mathf.Clamp((right - left) / Mathf.Max(1, before + after), .3f, most);
                across = Mathf.Lerp(left + before * zoom, right - after * zoom, .25f);
                if (floor > 0) up = Mathf.Max(0, half - On(Vector3.forward * .2f).y * zoom - floor);
            }
            if (sway != 0) { view.transform.localPosition = eye + Vector3.right * sway; view.transform.LookAt(transform.TransformPoint(target)); }
            view.aspect = aspect; view.fieldOfView = Mathf.Atan(open * page / (ColdTheme.Reference.y * zoom)) * 2 * Mathf.Rad2Deg;
            var lens = Matrix4x4.Perspective(view.fieldOfView, aspect, view.nearClipPlane, view.farClipPlane);
            lens[0, 2] = -2 * (across - wide * .5f) / wide; lens[1, 2] = -2 * up / page; view.projectionMatrix = lens;
        }

        void LateUpdate()
        {
            if (View == null) return;
            if (output == null) { Destroy(gameObject); return; }
            bool draw = output.isActiveAndEnabled && Time.unscaledTime >= next;
            if (draw) { next = Mathf.Max(next + 1f / 30, Time.unscaledTime); if (fire != null && !Hold) fire.intensity = fireStrength * Mathf.Lerp(.75f, 1.07f, Mathf.PerlinNoise(Time.unscaledTime * 5, .3f)); Compose(); }
            View.enabled = draw;
        }

        void Before(ScriptableRenderContext context, Camera camera)
        {
            if (camera != View) return;
            frames++;
            fogBefore = RenderSettings.fog; fogColorBefore = RenderSettings.fogColor; fogModeBefore = RenderSettings.fogMode; fogStartBefore = RenderSettings.fogStartDistance; fogEndBefore = RenderSettings.fogEndDistance;
            ambientModeBefore = RenderSettings.ambientMode; ambientBefore = RenderSettings.ambientLight;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = fog; RenderSettings.fogStartDistance = fogStart; RenderSettings.fogEndDistance = fogEnd;
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = ambient;
        }
        void After(ScriptableRenderContext context, Camera camera)
        {
            if (camera != View) return;
            RenderSettings.fog = fogBefore; RenderSettings.fogColor = fogColorBefore; RenderSettings.fogMode = fogModeBefore; RenderSettings.fogStartDistance = fogStartBefore; RenderSettings.fogEndDistance = fogEndBefore;
            RenderSettings.ambientMode = ambientModeBefore; RenderSettings.ambientLight = ambientBefore;
        }

        public static void End(ref ColdStage stage)
        {
            if (stage != null) { stage.gameObject.SetActive(false); stage.Release(); Kill(stage.gameObject); }
            stage = null;
        }
        void Release()
        {
            RenderPipelineManager.beginCameraRendering -= Before; RenderPipelineManager.endCameraRendering -= After;
            foreach (var pair in muted) if (pair.Key != null && pair.Key.cullingMask == (pair.Value & ~Mask)) pair.Key.cullingMask = pair.Value;
            muted.Clear();
            if (open.Remove(this) && open.Count > 0 && open[open.Count - 1] != null) open[open.Count - 1].gameObject.SetActive(true);
            if (output != null && output.texture == picture) output.texture = null;
            if (View != null) View.targetTexture = null;
            if (picture != null) { picture.Release(); Kill(picture); } picture = null;
        }
        void OnDestroy() => Release();
        static void Kill(UnityEngine.Object item) { if (Application.isPlaying) Destroy(item); else DestroyImmediate(item); }
    }
}
