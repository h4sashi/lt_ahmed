using UnityEngine;
using SleepySailor.Economy;
using TMPro;
using UnityEngine.EventSystems;

[System.Serializable]
public class Character
{
    public string id;
    public Texture2D portrait;
    public string name;
    public GameObject character;
    public int price;
    public GameObject[] extraItems;
    public string alias; // Single alias field
    // Only migrated characters inherit purchases from the old numeric roster.
    public int legacyPurchaseIndex = -1;
}

public class CharacterSelector : MonoBehaviour
{
    public GameObject characterParent;
    public PlayableCharacterCatalog catalog;

    public Character[] characters;
    public TextMeshProUGUI nameText;
    public TextMeshProUGUI priceText;
    public TextMeshProUGUI aliasText; // Added TextMeshProUGUI for alias
    private int currentIndex = 0;
    private Vector2 startTouchPosition;
    private Vector2 endTouchPosition;
    private float minSwipeDistance = 50f;

    //Shop Variables
    public TextMeshProUGUI currencyText;
    public GameObject purchaseButton;
    public GameObject selectButton;

    [Header("Shop Debugging")]
    [SerializeField, Tooltip("Allow every character to be selected without spending credits or saving purchases. Editor and Development Builds only.")]
    private bool freeCharactersForTesting;

    private bool[] purchasedCharacters;
    private bool swipeStarted;
    private bool initialized;
    private bool lastFreeCharactersForTesting;
    bool previewHeightsMatched;
    public int CurrentIndex => currentIndex;
    public bool PresentationOwnsInput { get; set; }
    public event System.Action Changed;

    public bool FreeCharactersForTesting
    {
        get
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            return freeCharactersForTesting;
#else
            return false;
#endif
        }
    }

    public bool IsPurchased(int index)
    {
        if (characters != null && index >= 0 && index < characters.Length &&
            GameShop.IsEditorTestItem("character:" + characters[index].id)) return true;
        if (EconomyClient.Enabled)
            return characters != null && index >= 0 && index < characters.Length && EconomyClient.Ensure().Owns("character:" + characters[index].id);
        return characters != null && index >= 0 && index < characters.Length &&
            (FreeCharactersForTesting || HasSavedPurchase(index));
    }

    bool HasSavedPurchase(int index)
    {
        return characters != null && index >= 0 && index < characters.Length &&
            (GameShop.Included("character:" + characters[index].id) || (catalog == null && index == 11) ||
             PlayerPrefs.GetInt(PurchaseKey(index), LegacyPurchase(index)) == 1);
    }

    int LegacyPurchase(int index)
    {
        int legacy = catalog == null ? index : characters[index].legacyPurchaseIndex;
        return legacy >= 0 ? PlayerPrefs.GetInt($"CharacterPurchased_{legacy}", 0) : 0;
    }

    string PurchaseKey(int index) => string.IsNullOrEmpty(characters[index].id)
        ? $"CharacterPurchased_{index}" : $"CharacterPurchased_{characters[index].id}";

    public int SavedIndex => catalog != null ? catalog.SavedIndex :
        Mathf.Clamp(PlayerPrefs.GetInt("SelectedCharacterIndex", 0), 0, Mathf.Max(0, characters.Length - 1));

    public void PreviewCharacter(int index)
    {
        if (characters == null || characters.Length == 0) return;
        EnsureInitialized();
        currentIndex = Mathf.Clamp(index, 0, characters.Length - 1);
        UpdateCharacter();
    }


    // Rotation speeds for each axis
    private float rotationSpeedX = 0f;
    //private float rotationSpeedY = 49.5f;
    private float rotationSpeedY = 75f;
    private float rotationSpeedZ = 0f;

    void RotateCharacter(GameObject _characterParent)
    {
        // Calculate rotation for each frame
        float rotationX = rotationSpeedX * Time.deltaTime;
        float rotationY = rotationSpeedY * Time.deltaTime;
        float rotationZ = rotationSpeedZ * Time.deltaTime;

        // Apply rotation to the object
        _characterParent.transform.Rotate(rotationX, rotationY, rotationZ);
    }

    void Start() => EnsureInitialized();

    void EnsureInitialized()
    {
        if (initialized || characters == null || characters.Length == 0) return;
        initialized = true;
        lastFreeCharactersForTesting = FreeCharactersForTesting;
        MatchPreviewHeights();
        LoadPurchasedCharacters();
        purchasedCharacters[0] = true;
        if (catalog == null && purchasedCharacters.Length > 11) purchasedCharacters[11] = true;
        if (!EconomyClient.Enabled) SavePurchasedCharacters();
        currentIndex = SavedIndex;
        if (!IsPurchased(currentIndex)) currentIndex = 0;
        if (CurrencyManager.Instance != null)
        {
            UpdateCurrencyDisplay(CurrencyManager.Instance.CurrentCurrency);
            CurrencyManager.Instance.OnCurrencyChanged += UpdateCurrencyDisplay;
        }
        if (EconomyClient.Enabled) EconomyClient.Ensure().Changed += EconomyChanged;
        UpdateCharacter();
    }

    void EconomyChanged()
    {
        if (!initialized) return;
        UpdatePurchaseUI();
        Changed?.Invoke();
    }

    void MatchPreviewHeights()
    {
        if (previewHeightsMatched || catalog == null || characters == null || characters.Length == 0 || characters[0].character == null) return;
        var reference = characters[0].character;
        if (reference.transform.parent != null && !reference.transform.parent.gameObject.activeInHierarchy) return;
        bool referenceActive = reference.activeSelf;
        reference.SetActive(true);
        var animator = reference.GetComponentInChildren<Animator>();
        if (animator != null) { animator.Rebind(); animator.Update(0); }
        var renderers = reference.GetComponentsInChildren<Renderer>();
        bool measured = animator != null && animator.isHuman && CharacterActivator.TryGetVisibleBounds(renderers, out _);
        float floor = 0, height = 0;
        if (measured)
        {
            CharacterActivator.TryGetVisibleBounds(renderers, out Bounds idle);
            floor = idle.min.y;
            EnemyModelReplacement.SetNeutralPose(animator);
            measured = CharacterActivator.TryGetVisibleBounds(renderers, out Bounds standing);
            height = standing.size.y;
            animator.Rebind(); animator.Update(0);
        }
        reference.SetActive(referenceActive);
        if (!measured) return;
        foreach (var character in characters)
        {
            var model = character.character;
            if (model == null) continue;
            bool wasActive = model.activeSelf;
            model.SetActive(true);
            animator = model.GetComponentInChildren<Animator>();
            if (animator != null && animator.isHuman)
                CharacterVisualScale.FitStanding(model.transform, animator, model.GetComponentsInChildren<Renderer>(), height, floor);
            model.SetActive(wasActive);
        }
        previewHeightsMatched = true;
    }

    void OnDestroy()
    {
        if (CurrencyManager.Instance != null) CurrencyManager.Instance.OnCurrencyChanged -= UpdateCurrencyDisplay;
        if (EconomyClient.Instance != null) EconomyClient.Instance.Changed -= EconomyChanged;
    }

    void Update()
    {
        if (initialized && !previewHeightsMatched) MatchPreviewHeights();
        // Inspector changes also refresh the dossier while it owns input.
        if (initialized && lastFreeCharactersForTesting != FreeCharactersForTesting)
        {
            lastFreeCharactersForTesting = FreeCharactersForTesting;
            UpdateUI(currentIndex);
            UpdatePurchaseUI();
            Changed?.Invoke();
        }
        if (PresentationOwnsInput) return;
        HandleSwipe();
        if (characterParent != null) RotateCharacter(characterParent);

    }

    public void OnRightButton()
    {
        if (characters == null || characters.Length == 0) return;
        EnsureInitialized();
        currentIndex = (currentIndex + 1) % characters.Length;
        UpdateCharacter();
    }

    public void OnLeftButton()
    {
        if (characters == null || characters.Length == 0) return;
        EnsureInitialized();
        currentIndex = (currentIndex - 1 + characters.Length) % characters.Length;
        UpdateCharacter();
    }



    void UpdateCharacter()
    {
        // Disable all characters and their extra items
        for (int i = 0; i < characters.Length; i++)
        {
            if (characters[i].character != null)
            {
                characters[i].character.SetActive(false);
            }

            if (characters[i].extraItems != null)
            {
                foreach (GameObject item in characters[i].extraItems)
                {
                    if (item != null)
                    {
                        item.SetActive(false);
                    }
                }
            }
        }

        // Enable the current character and their extra items, and update UI texts
        EnableCharacter(currentIndex);
        UpdateUI(currentIndex);
        UpdatePurchaseUI();
        Changed?.Invoke();
    }

    void UpdatePurchaseUI()
    {
        bool isPurchased = IsPurchased(currentIndex);
        if (purchaseButton != null) purchaseButton.SetActive(!isPurchased);
        if (selectButton != null) selectButton.SetActive(isPurchased);
    }

    void UpdateCurrencyDisplay(int newAmount)
    {
        if (currencyText != null)
        {
            currencyText.text = $"{newAmount}";
        }
    }

    private void LoadPurchasedCharacters()
    {
        purchasedCharacters = new bool[characters.Length];

        for (int i = 0; i < characters.Length; i++)
        {
            // Load the purchase status from PlayerPrefs
            // Debug access must never be written back as a purchase.
            purchasedCharacters[i] = HasSavedPurchase(i);
        }
    }

    private void SavePurchasedCharacters()
    {
        for (int i = 0; i < characters.Length; i++)
        {
            purchasedCharacters[i] |= HasSavedPurchase(i);
            PlayerPrefs.SetInt(PurchaseKey(i), purchasedCharacters[i] ? 1 : 0);
        }
        PlayerPrefs.Save();
    }

    bool purchasePending;
    public void OnPurchaseButton() => PurchaseCurrent((success, message) => {
        if (!success) Debug.LogWarning(message);
    });

    public void PurchaseCurrent(System.Action<bool, string> completed)
    {
        EnsureInitialized();
        if (purchasePending || characters == null || characters.Length == 0)
        { completed?.Invoke(false, "Your wallet is unavailable or a purchase is pending."); return; }
        int index = currentIndex;
        if (IsPurchased(index)) { completed?.Invoke(true, ""); return; }
        if (CurrencyManager.Instance == null)
        { completed?.Invoke(false, "Your wallet is unavailable."); return; }
        purchasePending = true;
        GameShop.Purchase("character:" + characters[index].id, (success, message) => {
            purchasePending = false;
            if (this == null) return;
            if (success)
            {
                purchasedCharacters[index] = true;
                if (!EconomyClient.Enabled) SavePurchasedCharacters();
                UpdatePurchaseUI();
                Changed?.Invoke();
            }
            completed?.Invoke(success, message);
        });
    }

    // A synchronous caller cannot confirm a server or native-store purchase.
    public bool TryPurchaseCurrent()
    {
        EnsureInitialized();
        return characters != null && characters.Length > 0 && IsPurchased(currentIndex);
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



    public void SaveSelectedCharacter()
    {
        EnsureInitialized();
        if (!IsPurchased(currentIndex)) return;
        if (!EquipmentLoadout.SelectCharacter(characters[currentIndex].id, currentIndex)) return;
        Changed?.Invoke();
    }

    // Add this method to be called when you want to save the character
    public void OnSaveButton()
    {
        SaveSelectedCharacter();
    }

    void UpdateUI(int index)
    {
        Character currentCharacter = characters[index];
        if (nameText != null)
        {
            nameText.text = currentCharacter.name;
        }
        else
        {
            Debug.LogError("Name TextMeshProUGUI is not assigned.");
        }

        if (priceText != null)
        {
            priceText.text = FreeCharactersForTesting ? "FREE" : GameShop.Price("character:" + currentCharacter.id);
        }
        else
        {
            Debug.LogError("Price TextMeshProUGUI is not assigned.");
        }

        if (aliasText != null)
        {
            aliasText.text = currentCharacter.alias;
        }
        else
        {
            Debug.LogError("Alias TextMeshProUGUI is not assigned.");
        }
    }

    void HandleSwipe()
    {
        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);
            if (touch.phase == TouchPhase.Began)
            {
                swipeStarted = EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject(touch.fingerId);
                startTouchPosition = touch.position;
            }
            else if (touch.phase == TouchPhase.Ended)
            {
                if (!swipeStarted) return;
                swipeStarted = false;
                endTouchPosition = touch.position;
                DetectSwipe();
            }
        }
        else if (Input.GetMouseButtonDown(0))
        {
            swipeStarted = EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject();
            startTouchPosition = Input.mousePosition;
        }
        else if (Input.GetMouseButtonUp(0))
        {
            if (!swipeStarted) return;
            swipeStarted = false;
            endTouchPosition = (Vector2)Input.mousePosition;
            DetectSwipe();
        }
    }

    void DetectSwipe()
    {
        if (Vector2.Distance(startTouchPosition, endTouchPosition) >= minSwipeDistance)
        {
            Vector2 swipeDirection = endTouchPosition - startTouchPosition;
            if (Mathf.Abs(swipeDirection.x) > Mathf.Abs(swipeDirection.y))
            {
                if (swipeDirection.x > 0)
                {
                    OnLeftButton();
                }
                else
                {
                    OnRightButton();
                }
            }
        }
    }

    void OnDisable() => swipeStarted = false;
}
