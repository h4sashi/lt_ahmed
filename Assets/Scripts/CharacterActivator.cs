using UnityEngine;

[DefaultExecutionOrder(-200)]
public class CharacterActivator : MonoBehaviour
{
    public Character[] characters;
    public PlayableCharacterCatalog catalog;
    public GameObject ActiveModel { get; private set; }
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
        var entry = catalog.characters[Mathf.Clamp(index, 0, catalog.characters.Length - 1)];
        if (entry.model == null) return;
        var player = GetComponent<PlayerScript>();
        Animator previous = player != null ? player.CharacterAnimator : GetComponent<Animator>();
        var controller = previous != null ? previous.runtimeAnimatorController : null;
        GameObject visual = Instantiate(entry.model, transform, false);
        visual.name = entry.displayName + " Model";
        Animator animator = visual.GetComponentInChildren<Animator>();
        if (animator == null || !animator.isHuman)
        {
            Destroy(visual);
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
        var capsule = GetComponent<CapsuleCollider>();
        if (capsule != null && renderers.Length > 0)
        {
            Bounds bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            float height = capsule.height * Mathf.Abs(transform.lossyScale.y);
            if (bounds.size.y > .001f) visual.transform.localScale *= height / bounds.size.y;
            bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            visual.transform.position += Vector3.up * (capsule.bounds.min.y - bounds.min.y);
        }
        Transform hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
        var equipment = new System.Collections.Generic.HashSet<Transform>();
        var weapons = GetComponent<WeaponActivator>();
        if (weapons != null && weapons.weapons != null)
            foreach (var weapon in weapons.weapons) if (weapon.weapon != null) equipment.Add(weapon.weapon.transform);
        foreach (Transform part in GetComponentsInChildren<Transform>(true))
            if (!part.IsChildOf(visual.transform) && part.name.IndexOf("kunai", System.StringComparison.OrdinalIgnoreCase) >= 0) equipment.Add(part);
        if (hand != null) foreach (Transform item in equipment)
        {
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
        if (ActiveModel != null) Destroy(ActiveModel);
        ActiveModel = visual;
    }

    void Start()
    {
        if (!catalogApplied) LoadAndActivateCharacter();
    }

    void LoadAndActivateCharacter()
    {
        if (characters == null || characters.Length == 0) return;
        int savedIndex = PlayerPrefs.GetInt("SelectedCharacterIndex", 0);
        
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