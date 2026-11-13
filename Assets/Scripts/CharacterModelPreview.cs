using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Renders the selected scene model without exposing the menu world behind it.</summary>
public sealed class CharacterModelPreview
{
    [System.Serializable]
    public sealed class Settings
    {
        [Header("Portrait Framing")]
        [Tooltip("1 is the current head-and-shoulders crop. Higher values zoom in.")]
        [Range(.25f, 3f)] public float zoom = 1f;
        [Tooltip("Moves the character right/up in the image, in model-scale units.")]
        public Vector2 portraitOffset = Vector2.zero;
        [Range(-90, 90)] public float cameraYaw;
        [Range(-45, 45)] public float cameraPitch;
        [Tooltip("Space above the head bone, in model-scale units. Headgear is included automatically.")]
        [Min(0)] public float headroom = .22f;
        [Tooltip("Space below the neck bone, in model-scale units.")]
        [Min(0)] public float shoulderDepth = .16f;

        [Header("Preview Key Light")]
        public bool lightEnabled = true;
        [Min(0)] public float lightIntensity = 1.6f;
        public Color lightColor = new Color(1f, .8f, .58f);
        [Tooltip("Directional light rotation relative to the preview camera.")]
        public Vector3 lightAngles = new Vector3(25, -30, 0);
        public LightShadows lightShadows = LightShadows.None;
        [Range(0, 1)] public float shadowStrength = 1f;
    }

    const int PreviewLayer = 30;
    readonly Dictionary<GameObject, int> originalLayers = new Dictionary<GameObject, int>();
    readonly Dictionary<Animator, AnimatorCullingMode> originalCulling = new Dictionary<Animator, AnimatorCullingMode>();
    readonly List<Renderer> renderers = new List<Renderer>();
    Camera camera;
    Light light;
    RenderTexture texture;
    Transform model, head, neck;
    RawImage output;
    Settings settings = new Settings();

    public void Show(Character character, RawImage output, GameObject characterParent = null, Settings configuration = null)
    {
        Clear();
        if (configuration != null) settings = configuration;
        if (character.character == null) return;
        this.output = output;
        var animator = character.character.GetComponentInChildren<Animator>();
        if (animator == null) animator = character.character.GetComponentInParent<Animator>();
        model = animator != null ? animator.transform :
            (characterParent != null ? characterParent.transform : character.character.transform);
        if (animator != null && animator.isHuman)
        {
            head = animator.GetBoneTransform(HumanBodyBones.Head);
            neck = animator.GetBoneTransform(HumanBodyBones.Neck);
        }
        var body = character.character.GetComponentInChildren<SkinnedMeshRenderer>();
        if (body != null)
            foreach (var bone in body.bones)
            {
                if (bone == null) continue;
                if (bone.name == "Head") head = bone;
                else if (bone.name == "Neck") neck = bone;
            }
        if (camera == null)
        {
            camera = new GameObject("Character Dossier Preview Camera").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.cullingMask = 1 << PreviewLayer;
            camera.orthographic = true;
            camera.depth = -20;
            camera.allowHDR = false;
            camera.allowMSAA = false;
            camera.useOcclusionCulling = false;
            float aspect = output.rectTransform.rect.width / Mathf.Max(1, output.rectTransform.rect.height);
            texture = new RenderTexture(768, Mathf.RoundToInt(768 / aspect), 24, RenderTextureFormat.ARGB32);
            texture.name = "Character Dossier Preview";
            texture.Create(); camera.targetTexture = texture;
            light = new GameObject("Character Dossier Key Light").AddComponent<Light>();
            light.type = LightType.Directional; light.cullingMask = 1 << PreviewLayer;
        }
        // Include shared equipment on the authored rig as well as the selected
        // body and extraItems. The selector has already disabled other outfits.
        Collect(characterParent != null ? characterParent : character.character);
        if (character.extraItems != null) foreach (var item in character.extraItems) if (item != null) Collect(item);
        if (renderers.Count == 0) { camera.enabled = false; light.enabled = false; return; }
        // The authored bodies share the parent rig. Keep it animating even when the
        // menu's world camera cannot see it; restore its setting when leaving.
        if (animator != null)
        {
            originalCulling.Add(animator, animator.cullingMode);
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }
        output.texture = texture;
        UpdateFraming();
        camera.enabled = true;
    }

    // Follow the animated head, keeping the portrait cropped at the shoulders.
    public void UpdateFraming(Settings configuration = null)
    {
        if (configuration != null) settings = configuration;
        if (model == null || renderers.Count == 0) return;
        Bounds bounds = renderers[0].bounds;
        foreach (var renderer in renderers) if (renderer != null) bounds.Encapsulate(renderer.bounds);
        Vector3 forward = model.forward;
        forward.y = 0;
        if (forward.sqrMagnitude < .01f) forward = Vector3.forward;
        forward.Normalize();
        float scale = Mathf.Max(.01f, bounds.size.y / 2.2f);
        Vector3 focus;
        float top, bottom;
        if (head != null && neck != null)
        {
            top = head.position.y + Mathf.Max(0, settings.headroom) * scale;
            bottom = neck.position.y - Mathf.Max(0, settings.shoulderDepth) * scale;
            // Allow room for the selected hairstyle, helmet and head-mounted gear.
            foreach (var renderer in renderers)
                if (renderer != null && renderer.transform.IsChildOf(head))
                    top = Mathf.Max(top, renderer.bounds.max.y + .025f * scale);
            focus = head.position;
        }
        else
        {
            // Non-rigged previews use the upper quarter of the model.
            top = bounds.max.y;
            bottom = top - bounds.size.y * .25f;
            focus = bounds.center;
        }
        focus.y = (top + bottom) * .5f;
        Quaternion rotation = Quaternion.LookRotation(-forward) * Quaternion.Euler(settings.cameraPitch, settings.cameraYaw, 0);
        // Shift the aim opposite the requested screen movement.
        focus -= rotation * new Vector3(settings.portraitOffset.x, settings.portraitOffset.y, 0) * scale;
        float distance = Mathf.Max(2, bounds.extents.magnitude * 2);
        camera.transform.SetPositionAndRotation(focus - rotation * Vector3.forward * distance, rotation);
        camera.aspect = (float)texture.width / texture.height;
        camera.nearClipPlane = .01f; camera.farClipPlane = distance * 2 + 1;
        camera.orthographicSize = Mathf.Max(.01f, (top - bottom) * .52f / Mathf.Max(.01f, settings.zoom));
        light.enabled = settings.lightEnabled;
        light.intensity = Mathf.Max(0, settings.lightIntensity);
        light.color = settings.lightColor;
        light.shadows = settings.lightShadows;
        light.shadowStrength = Mathf.Clamp01(settings.shadowStrength);
        light.transform.rotation = camera.transform.rotation * Quaternion.Euler(settings.lightAngles);
    }

    void Collect(GameObject root)
    {
        if (!root.activeInHierarchy) return;
        foreach (var renderer in root.GetComponentsInChildren<Renderer>())
        {
            if (!renderer.enabled) continue;
            var item = renderer.gameObject;
            if (originalLayers.ContainsKey(item)) continue;
            originalLayers.Add(item, item.layer);
            item.layer = PreviewLayer;
            renderers.Add(renderer);
        }
    }

    public void Clear()
    {
        foreach (var pair in originalLayers) if (pair.Key != null) pair.Key.layer = pair.Value;
        originalLayers.Clear();
        foreach (var pair in originalCulling) if (pair.Key != null) pair.Key.cullingMode = pair.Value;
        originalCulling.Clear();
        renderers.Clear();
        model = head = neck = null;
        if (output != null) output.texture = null;
        output = null;
        if (camera != null) camera.enabled = false;
        if (light != null) light.enabled = false;
    }

    public void Dispose()
    {
        Clear();
        if (camera != null) Object.Destroy(camera.gameObject);
        if (light != null) Object.Destroy(light.gameObject);
        if (texture != null) { texture.Release(); Object.Destroy(texture); }
    }
}
