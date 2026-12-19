using UnityEngine;
using SleepySailor.Economy;
using UnityEngine.AI;

[DefaultExecutionOrder(-200)]
public class CharacterActivator : MonoBehaviour
{
    [InspectorName("Legacy Scene Characters")]
    [Tooltip("Existing scene models to deactivate when a catalog character spawns. This array does not need an entry for every catalog character.")]
    public Character[] characters;
    [Tooltip("Gameplay roster. The saved character is instantiated from this catalog; the legacy scene array is only a fallback when no catalog is available.")]
    public PlayableCharacterCatalog catalog;
    public GameObject ActiveModel { get; private set; }
    public PlayableCharacterCatalog.Entry ActiveCharacter { get; private set; }
    bool catalogApplied;

    void Awake()
    {
        if (GetComponent<PlayerScript>() == null) return;
        if (catalog == null) catalog = Resources.Load<PlayableCharacterCatalog>(PlayableCharacterCatalog.ResourcePath);
        if (catalog != null && catalog.characters.Length > 0)
        {
            ApplyCatalogCharacter(catalog.SavedIndex);
            catalogApplied = true;
        }
    }

    public void ApplyCatalogCharacter(int index)
    {
        if (catalog == null || catalog.characters.Length == 0) return;
        index = Mathf.Clamp(index, 0, catalog.characters.Length - 1);
        if (EconomyClient.Enabled && !EconomyClient.Ensure().Owns("character:" + catalog.characters[index].id)) index = 0;
        var entry = catalog.characters[index];
        if (entry.model == null) return;
        var player = GetComponent<PlayerScript>();
        Animator previous = player != null ? player.CharacterAnimator : GetComponent<Animator>();
        var controller = previous != null ? previous.runtimeAnimatorController : null;
        GameObject visual = Instantiate(entry.model, transform, false);
        visual.name = entry.displayName + " Model";
        Animator animator = visual.GetComponentInChildren<Animator>();
        if (animator == null || !animator.isHuman)
        {
            if (Application.isPlaying) Destroy(visual);
            else DestroyImmediate(visual);
            Debug.LogError("Selected character needs a valid humanoid Animator: " + entry.displayName, this);
            return;
        }
        if (controller != null) animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        animator.enabled = true;
        animator.Rebind();
        animator.Update(0f);
        var renderers = visual.GetComponentsInChildren<Renderer>();
        var agent = GetComponent<NavMeshAgent>();
        float groundHeight = transform.position.y - (agent != null ? agent.baseOffset * Mathf.Abs(transform.lossyScale.y) : 0f);
        CharacterVisualScale.FitStanding(visual.transform, animator, renderers,
            CharacterVisualScale.GameplayHeight, groundHeight);
        Transform hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
        var equipment = new System.Collections.Generic.HashSet<Transform>();
        var gripCatalog = Resources.Load<HandWeaponGripCatalog>(HandWeaponGripCatalog.ResourcePath);
        var weapons = GetComponent<WeaponActivator>();
        if (weapons != null && weapons.weapons != null)
            foreach (var weapon in weapons.weapons) if (weapon.weapon != null) equipment.Add(weapon.weapon.transform);
        if (characters != null)
            foreach (var character in characters)
                if (character.extraItems != null)
                    foreach (var item in character.extraItems)
                        if (item != null && HandWeaponGrip.TryFind(item.transform, gripCatalog, out _, out _))
                            equipment.Add(item.transform);
        foreach (Transform part in GetComponentsInChildren<Transform>(true))
            if (!part.IsChildOf(visual.transform) && part.name.IndexOf("kunai", System.StringComparison.OrdinalIgnoreCase) >= 0) equipment.Add(part);
        // Imported weapons can repeat their name on the container and mesh.
        // Move the complete item once so selection still controls every part.
        equipment.RemoveWhere(item => {
            for (Transform parent = item.parent; parent != null; parent = parent.parent)
                if (equipment.Contains(parent)) return true;
            return false;
        });
        var equipmentVisibility = new System.Collections.Generic.Dictionary<Transform, bool>();
        if (hand != null) foreach (Transform item in equipment)
        {
            equipmentVisibility[item] = item.gameObject.activeSelf;
            if (HandWeaponGrip.Attach(item, animator, gripCatalog)) continue;
            Vector3 originalScale = item.lossyScale;
            Vector3 gripScale = item.parent != null ? item.parent.lossyScale : Vector3.one;
            Vector3 position = Vector3.Scale(item.localPosition, new Vector3(gripScale.x / hand.lossyScale.x, gripScale.y / hand.lossyScale.y, gripScale.z / hand.lossyScale.z));
            Quaternion rotation = item.localRotation;
            item.SetParent(hand, false);
            item.localPosition = position;
            item.localRotation = rotation;
            item.localScale = new Vector3(originalScale.x / hand.lossyScale.x, originalScale.y / hand.lossyScale.y, originalScale.z / hand.lossyScale.z);
        }
        if (characters != null) DisableAllCharacters();
        foreach (var item in equipmentVisibility)
            if (item.Key != null) item.Key.gameObject.SetActive(item.Value);
        Transform legacyRoot = transform.Find("Root"), legacyMesh = transform.Find("Mesh");
        foreach (Renderer renderer in GetComponentsInChildren<Renderer>(true))
        {
            if (renderer.transform.IsChildOf(visual.transform)) continue;
            if (renderer is SkinnedMeshRenderer ||
                (legacyRoot != null && renderer.transform.IsChildOf(legacyRoot)) ||
                (legacyMesh != null && renderer.transform.IsChildOf(legacyMesh))) renderer.enabled = false;
        }
        if (previous != null && previous != animator) previous.enabled = false;
        foreach (Transform part in visual.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = gameObject.layer;
        foreach (Renderer renderer in visual.GetComponentsInChildren<Renderer>(true)) renderer.renderingLayerMask = 257;
        if (player != null) player.SetCharacterAnimator(animator);
        if (ActiveModel != null)
        {
            if (Application.isPlaying) Destroy(ActiveModel);
            else DestroyImmediate(ActiveModel);
        }
        ActiveModel = visual;
        ActiveCharacter = entry;
        animator.gameObject.AddComponent<PlayerFootPlacement>().Initialize(animator, GetComponent<NavMeshAgent>(), player);
    }

    public static bool TryGetVisibleBounds(Renderer[] renderers, out Bounds bounds)
    {
        bounds = default;
        bool found = false;
        var baked = new Mesh();
        foreach (Renderer renderer in renderers)
        {
            if (!renderer.enabled || !renderer.gameObject.activeInHierarchy) continue;
            Mesh mesh = null;
            if (renderer is SkinnedMeshRenderer skin)
            {
                skin.BakeMesh(baked, true);
                mesh = baked;
            }
            else if (renderer.TryGetComponent(out MeshFilter filter) && filter.sharedMesh != null && filter.sharedMesh.isReadable)
                mesh = filter.sharedMesh;
            if (mesh == null) continue;
            foreach (Vector3 vertex in mesh.vertices)
            {
                Vector3 world = renderer.transform.TransformPoint(vertex);
                if (!found) { bounds = new Bounds(world, Vector3.zero); found = true; }
                else bounds.Encapsulate(world);
            }
        }
        if (Application.isPlaying) Destroy(baked);
        else DestroyImmediate(baked);
        return found;
    }

    void Start()
    {
        if (!catalogApplied) LoadAndActivateCharacter();
    }

    void LoadAndActivateCharacter()
    {
        if (characters == null || characters.Length == 0) return;
        int savedIndex = EconomyClient.Enabled ? 0 : PlayerPrefs.GetInt("SelectedCharacterIndex", 0);
        
        if (savedIndex >= 0 && savedIndex < characters.Length)
        {
            // Disable all characters first
            DisableAllCharacters();

            // Enable the saved character and its extra items
            EnableCharacter(savedIndex);

            // Debug.Log($"Loaded and activated character at index: {savedIndex}");
        }
        else
        {
            Debug.LogWarning("No valid saved character index found.");
        }
    }

    void DisableAllCharacters()
    {
        foreach (Character character in characters)
        {
            if (character.character != null)
            {
                character.character.SetActive(false);
            }

            if (character.extraItems != null)
            {
                foreach (GameObject item in character.extraItems)
                {
                    if (item != null)
                    {
                        item.SetActive(false);
                    }
                }
            }
        }
    }

    void EnableCharacter(int index)
    {
        if (characters[index].character != null)
        {
            characters[index].character.SetActive(true);
        }

        if (characters[index].extraItems != null)
        {
            foreach (GameObject item in characters[index].extraItems)
            {
                if (item != null)
                {
                    item.SetActive(true);
                }
            }
        }
    }
}
