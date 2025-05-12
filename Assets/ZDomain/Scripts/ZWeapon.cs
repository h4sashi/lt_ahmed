using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class ZWeapon : MonoBehaviour
{
    [System.Serializable]
    public class Weapon
    {
        public string weaponName;
        public GameObject projectilePrefab;
        public float fireRate = 0.5f;
        public int damage = 10;
        public int maxAmmo = 10;
        public float reloadTime = 2f;
        public TextMeshProUGUI reloadText;
        public Image icon;
        public float range = 10f;

        [HideInInspector] public Button weaponButton;
        [HideInInspector] public int currentAmmo;
        [HideInInspector] public bool isReloading;
    }

    [Header("Weapons")]
    public Weapon pistol;
    public Weapon[] rifles;

    [Header("Detector Reference")]
    private ZDetector rangeDetector;

    private Weapon currentWeapon;
    private Weapon lastSelectedRifle;
    public int RifleIndex = 0;

    void Start()
    {
        rangeDetector = GetComponent<ZDetector>();

        // Initialize pistol
        if (pistol != null)
        {
            // pistol.weaponButton should already be assigned in inspector
            pistol.currentAmmo = pistol.maxAmmo;
            pistol.isReloading = false;
        }

        // Initialize rifles
        if (rifles != null && rifles.Length > 0)
        {
            foreach (var r in rifles)
            {
                // r.weaponButton should already be assigned in inspector
                r.currentAmmo = r.maxAmmo;
                r.isReloading = false;
            }

            // Default lastSelectedRifle so icons show up
            lastSelectedRifle = rifles[RifleIndex];
            UpdateRifleIcons();
        }

        // First, equip pistol as a fallback
        EquipWeapon(pistol);

        // Then attempt to load & equip the last purchased/equipped rifle
        LoadAndEquipSavedWeapon();
    }

    /// <summary>
    /// Loads "SelectedWeaponName" from PlayerPrefs (set by ShopManager)
    /// and if it matches one of the rifles, equips it.
    /// Otherwise leaves the pistol equipped.
    /// </summary>
    private void LoadAndEquipSavedWeapon()
    {
        string savedName = PlayerPrefs.GetString("SelectedWeaponName", "");
        if (string.IsNullOrEmpty(savedName))
            return;

        // Check rifles
        for (int i = 0; i < rifles.Length; i++)
        {
            if (rifles[i].weaponName == savedName)
            {
                RifleIndex = i; // Ensure index is updated
                EquipRifle(i);
                return;
            }
        }

        // Check pistol if needed
        if (pistol.weaponName == savedName)
            EquipPistol();
    }

    public void EquipWeapon(Weapon newWeapon)
    {
        // Stop reload on old weapon
        if (currentWeapon != null && currentWeapon.isReloading)
            StopCoroutine("ReloadCoroutine");

        currentWeapon = newWeapon;

        // If it's one of our rifles, remember it
        if (System.Array.Exists(rifles, rifle => rifle == newWeapon))
            lastSelectedRifle = newWeapon;

        // Update the projectile prefab in your pool
        if (ProjectilePoolManager.Instance != null)
            ProjectilePoolManager.Instance.ChangeProjectilePrefab(currentWeapon.projectilePrefab);

        // Clear reload UI
        if (currentWeapon.reloadText != null)
            currentWeapon.reloadText.text = "";

        // Update detector range
        if (rangeDetector != null)
            rangeDetector.detectionRadius = currentWeapon.range;

        // Refresh UI button icons & interactability
        UpdateRifleIcons();
        UpdateWeaponButtons();

        // Debug.Log($"Equipped weapon: {currentWeapon.weaponName} (Ammo: {currentWeapon.currentAmmo}/{currentWeapon.maxAmmo})");
    }

    public void EquipPistol()
    {
        // Debug.Log("Equipping pistol");
        EquipWeapon(pistol);
    }

    public void EquipRifle(int index)
    {
        // Debug.Log($"Equipping rifle at index: {index}");
        if (rifles != null && index >= 0 && index < rifles.Length)
        {
            RifleIndex = index; // Update the current rifle index
            EquipWeapon(rifles[index]);
        }
        else
            Debug.LogWarning("Invalid rifle index selected.");
    }

    public void _EquipRifile() => EquipRifle(RifleIndex);

    private void UpdateRifleIcons()
    {
        if (rifles == null) return;
        foreach (var rifle in rifles)
        {
            if (rifle.icon != null)
            {
                bool isActive = (rifle == lastSelectedRifle);
                rifle.icon.enabled = isActive;
            }
        }
    }

    public float GetFireRate() => currentWeapon != null ? currentWeapon.fireRate : 0.5f;
    public int GetDamage() => currentWeapon != null ? currentWeapon.damage : 10;
    public bool CanShoot() => currentWeapon != null && !currentWeapon.isReloading && currentWeapon.currentAmmo > 0;

    public void ConsumeAmmo()
    {
        if (CanShoot())
        {
            currentWeapon.currentAmmo--;
            if (currentWeapon.currentAmmo <= 0)
            {
                // Debug.Log($"Ammo depleted. Starting reload for {currentWeapon.weaponName}");
                StartCoroutine(ReloadCoroutine(currentWeapon));
            }
        }
    }

    private IEnumerator ReloadCoroutine(Weapon wpn)
    {
        wpn.isReloading = true;
        float duration = wpn.reloadTime;
        float timer = 0f;

        // Update buttons when reload starts
        UpdateWeaponButtons();

        while (timer < duration)
        {
            timer += Time.deltaTime;
            if (wpn.reloadText != null)
                wpn.reloadText.text = $"{Mathf.Ceil(duration - timer)}";
            yield return null;
        }

        wpn.currentAmmo = wpn.maxAmmo;
        wpn.isReloading = false;

        if (wpn.reloadText != null)
            wpn.reloadText.text = "";

        UpdateWeaponButtons();
        // Debug.Log($"Reload complete for {wpn.weaponName}");
    }

    private void UpdateWeaponButtons()
    {
        // Pistol
        if (pistol != null && pistol.weaponButton != null)
            pistol.weaponButton.interactable = !pistol.isReloading && pistol.currentAmmo > 0;

        // Rifles
        if (rifles != null)
        {
            foreach (var r in rifles)
            {
                if (r.weaponButton != null)
                    r.weaponButton.interactable = !r.isReloading && r.currentAmmo > 0;
            }
        }

        // Disable current weapon button if reloading
        if (currentWeapon != null && currentWeapon.weaponButton != null)
            currentWeapon.weaponButton.interactable = !currentWeapon.isReloading;
    }
}
