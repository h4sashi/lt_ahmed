using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Rebinds the existing root Animator, preserving combat and camp interaction references.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Animator))]
[DefaultExecutionOrder(-300)]
public sealed class EnemyModelReplacement : MonoBehaviour
{
    [SerializeField] EnemyModelCatalog catalog;
    public string AppliedModelId { get; private set; }
    public Transform VisualRoot { get; private set; }

    sealed class Deck
    {
        public readonly List<int> remaining = new List<int>();
    }

    sealed class Attachment
    {
        public Transform item;
        public HumanBodyBones bone;
        public Vector3 offset, scale;
        public Quaternion rotation;
    }

    static readonly Dictionary<(int scene, int catalog), Deck> decks = new Dictionary<(int, int), Deck>();
    static EnemyModelCatalog shared;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSession()
    {
        decks.Clear();
        shared = null;
        SceneManager.sceneLoaded -= SceneLoaded;
        SceneManager.sceneUnloaded -= SceneUnloaded;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void RegisterScenes()
    {
        SceneManager.sceneLoaded += SceneLoaded;
        SceneManager.sceneUnloaded += SceneUnloaded;
    }

    static void SceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Includes the unpacked enemy in GHOSTS & GEARS and inactive mission waves.
        foreach (var npc in FindObjectsByType<NPCController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (npc.gameObject.scene == scene && npc.GetComponent<EnemyModelReplacement>() == null)
                npc.gameObject.AddComponent<EnemyModelReplacement>();
    }

    static void SceneUnloaded(Scene scene)
    {
        foreach (var key in decks.Keys.Where(key => key.scene == scene.handle).ToArray()) decks.Remove(key);
    }

    void Awake()
    {
        if (catalog == null)
        {
            if (shared == null) shared = Resources.Load<EnemyModelCatalog>(EnemyModelCatalog.ResourcePath);
            catalog = shared;
        }
        if (catalog == null || catalog.models.Length == 0) return;
        ApplyModel(DrawModel(catalog, gameObject.scene));
    }

    public static EnemyModelCatalog.Entry DrawModel(EnemyModelCatalog roster, Scene scene)
    {
        var key = (scene.handle, roster.GetInstanceID());
        if (!decks.TryGetValue(key, out Deck deck)) decks.Add(key, deck = new Deck());
        if (deck.remaining.Count == 0)
        {
            for (int i = 0; i < roster.models.Length; i++)
                if (roster.models[i] != null && roster.models[i].model != null) deck.remaining.Add(i);
            for (int i = deck.remaining.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (deck.remaining[i], deck.remaining[j]) = (deck.remaining[j], deck.remaining[i]);
            }
        }
        if (deck.remaining.Count == 0) return null;
        int last = deck.remaining.Count - 1;
        int index = deck.remaining[last];
        deck.remaining.RemoveAt(last);
        return roster.models[index];
    }

    public bool ApplyModel(EnemyModelCatalog.Entry entry)
    {
        if (AppliedModelId != null) return true;
        var animator = GetComponent<Animator>();
        var source = entry?.model != null ? entry.model.GetComponent<Animator>() : null;
        if (animator == null || source == null || source.avatar == null || !source.avatar.isValid || !source.avatar.isHuman)
        {
            Debug.LogError("Enemy replacement requires a valid humanoid model and root Animator.", this);
            return false;
        }

        var oldSkins = GetComponentsInChildren<SkinnedMeshRenderer>(true);
        var visibleSkin = oldSkins.FirstOrDefault(skin => skin.enabled && skin.gameObject.activeInHierarchy)
            ?? oldSkins.FirstOrDefault();
        int bodyLayer = visibleSkin != null ? visibleSkin.gameObject.layer : gameObject.layer;
        // The original clickable body can be on a different layer from its
        // weapon. Both visible and occluded enemy passes filter the Enemy layer.
        // Camp companions keep their authored layer and do not get combat silhouettes.
        bool combatActor = GetComponent<NPCController>() != null;
        if (combatActor) bodyLayer = LayerMask.NameToLayer("Enemy");
        uint renderingLayers = visibleSkin != null ? visibleSkin.renderingLayerMask : 257;
        var skeleton = new HashSet<Transform>();
        foreach (var skin in oldSkins)
        {
            foreach (var bone in skin.bones) AddAncestors(bone, skeleton);
            AddAncestors(skin.rootBone, skeleton);
        }
        var humanBones = new Dictionary<Transform, HumanBodyBones>();
        if (animator.avatar != null && animator.avatar.isValid && animator.avatar.isHuman)
        {
            animator.Rebind();
            SetNeutralPose(animator);
            for (int i = 0; i < (int)HumanBodyBones.LastBone; i++)
            {
                var bone = animator.GetBoneTransform((HumanBodyBones)i);
                if (bone == null) continue;
                humanBones[bone] = (HumanBodyBones)i;
                AddAncestors(bone, skeleton);
            }
        }

        var attachments = new List<Attachment>();
        foreach (var bone in skeleton)
        {
            foreach (Transform child in bone)
            {
                if (skeleton.Contains(child) || child.GetComponentInChildren<SkinnedMeshRenderer>(true) != null) continue;
                // Camp actors keep their interaction canvases. Legacy soldier
                // helmets, hair, masks and packs belong to the retired model.
                if (!combatActor && child.GetComponentInChildren<Canvas>(true) == null) continue;
                if (child.GetComponentInChildren<Renderer>(true) == null &&
                    child.GetComponentInChildren<Canvas>(true) == null &&
                    child.GetComponentInChildren<MonoBehaviour>(true) == null) continue;
                Transform anchor = bone;
                while (anchor != null && !humanBones.ContainsKey(anchor)) anchor = anchor.parent;
                if (anchor == null) continue;
                attachments.Add(new Attachment {
                    item = child, bone = humanBones[anchor],
                    offset = transform.InverseTransformVector(child.position - anchor.position),
                    rotation = Quaternion.Inverse(transform.rotation) * child.rotation,
                    scale = Divide(child.lossyScale, transform.lossyScale)
                });
            }
        }
        foreach (var attachment in attachments) attachment.item.SetParent(transform, true);

        var weapon = GetComponent<Weapon>();
        Transform rifle = weapon != null && weapon.origin != null ? weapon.origin.parent : null;
        var protectedRenderers = new HashSet<Renderer>(attachments.SelectMany(a => a.item.GetComponentsInChildren<Renderer>(true)));
        foreach (var renderer in GetComponentsInChildren<Renderer>(true))
            if (!protectedRenderers.Contains(renderer) && renderer is SkinnedMeshRenderer)
                renderer.enabled = false;
        var lod = GetComponent<LODGroup>();
        if (lod != null) lod.enabled = false;
        // Remove the previous skeleton from Animator name lookup before rebinding.
        foreach (var bone in skeleton) bone.name = "Retired " + bone.name;
        foreach (var bone in skeleton)
            if (bone.parent == transform) bone.gameObject.SetActive(false);

        var visual = Instantiate(entry.model, transform, false);
        var importedAnimator = visual.GetComponent<Animator>();
        importedAnimator.enabled = false;
        var newSkins = visual.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        foreach (var child in visual.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = bodyLayer;
        foreach (var renderer in visual.GetComponentsInChildren<Renderer>(true)) renderer.renderingLayerMask = renderingLayers;
        // Keep a visual parent outside the animated bones. Humanoid playback
        // rewrites bone scales; scaling this parent preserves the rig and agent.
        visual.name = entry.id + " Model";
        VisualRoot = visual.transform;
        importedAnimator.avatar = null;
        if (Application.isPlaying) Destroy(importedAnimator); else DestroyImmediate(importedAnimator);
        animator.avatar = source.avatar;
        animator.Rebind();
        animator.Update(0f);
        var agent = GetComponent<UnityEngine.AI.NavMeshAgent>();
        float floor = transform.position.y - (agent != null ? agent.baseOffset * Mathf.Abs(transform.lossyScale.y) : 0f);
        CharacterVisualScale.FitStanding(VisualRoot, animator, newSkins,
            CharacterVisualScale.GameplayHeight, floor);
        SetNeutralPose(animator);
        foreach (var attachment in attachments)
        {
            var hand = animator.GetBoneTransform(attachment.bone);
            if (hand == null) continue;
            attachment.item.SetParent(hand, true);
            attachment.item.SetPositionAndRotation(hand.position + transform.TransformVector(attachment.offset),
                transform.rotation * attachment.rotation);
            attachment.item.localScale = Divide(Vector3.Scale(attachment.scale, transform.lossyScale), hand.lossyScale);
        }
        if (rifle != null && rifle != transform)
        {
            rifle.SetParent(animator.GetBoneTransform(HumanBodyBones.RightHand), false);
            rifle.localPosition = entry.riflePosition;
            rifle.localRotation = entry.rifleRotation;
            rifle.localScale = entry.rifleScale;
        }
        if (lod != null)
        {
            // New exports have one mesh tier. Keep the original distant cull,
            // including the rifle, without letting the old tiers hide the body.
            var renderers = new List<Renderer>(newSkins);
            if (rifle != null) renderers.AddRange(rifle.GetComponentsInChildren<MeshRenderer>(true));
            lod.SetLODs(new[] {new LOD(.003f, renderers.ToArray())});
            lod.fadeMode = LODFadeMode.None;
            lod.RecalculateBounds();
            lod.enabled = true;
        }
        animator.Update(0f);
        AppliedModelId = entry.id;
        // Moving a skin out of an instantiated Animator hierarchy must also
        // invalidate its cached skinning buffers before the first camera draw.
        foreach (var skin in newSkins)
        {
            var mesh = skin.sharedMesh;
            var bones = skin.bones;
            var root = skin.rootBone;
            skin.enabled = false;
            skin.sharedMesh = null;
            skin.bones = System.Array.Empty<Transform>();
            skin.rootBone = null;
            skin.sharedMesh = mesh;
            skin.bones = bones;
            skin.rootBone = root;
            skin.enabled = true;
        }
        return true;
    }

    void AddAncestors(Transform bone, HashSet<Transform> skeleton)
    {
        while (bone != null && bone != transform && bone.IsChildOf(transform))
        {
            skeleton.Add(bone);
            bone = bone.parent;
        }
    }

    public static void SetNeutralPose(Animator animator)
    {
        using (var handler = new HumanPoseHandler(animator.avatar, animator.transform))
        {
            var pose = new HumanPose();
            handler.GetHumanPose(ref pose);
            pose.muscles = new float[HumanTrait.MuscleCount];
            pose.bodyRotation = Quaternion.identity;
            handler.SetHumanPose(ref pose);
        }
    }

    static Vector3 Divide(Vector3 a, Vector3 b) => new Vector3(a.x / b.x, a.y / b.y, a.z / b.z);
}
