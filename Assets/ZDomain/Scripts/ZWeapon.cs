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
        public TextMeshProUGUI reloadText;  // Reload UI text specific to each weapon.
        public Image icon;                  // UI Icon for the weapon (typically used for rifles).
        public float range = 10f;           // Effective range for this weapon.

        public Button weaponButton;
    }

    [Header("Weapons")]
    public Weapon pistol;
    public Weapon[] rifles; // Multiple rifle types.

    [Header("Detector Reference")]
    [Tooltip("Reference to the ZDetector component (should be on the player) that will update its detection range.")]
    private ZDetector rangeDetector;

    private Weapon currentWeapon;
    private Weapon lastSelectedRifle;

    private int currentAmmo;
    private bool isReloading;

    public int RifleIndex = 0;



    void Start()
    {
        rangeDetector = GetComponent<ZDetector>();
        // Set a default weapon. For example, default to the first rifle (if available).
        if (rifles != null && rifles.Length > 0)
        {
            EquipWeapon(rifles[RifleIndex]);
        }

        EquipWeapon(pistol);
    }

    /// <summary>
    /// Equips the given weapon. It cancels any ongoing reload,
    /// resets ammo, updates the projectile pool, UI icons, and the detection range.
    /// </summary>
    public void EquipWeapon(Weapon newWeapon)
    {
        // Cancel any ongoing reloads and reset state.
        StopAllCoroutines();
        isReloading = false;
        HideAllReloadTexts();

        currentWeapon = newWeapon;
        currentAmmo = currentWeapon.maxAmmo;

        // If newWeapon is a rifle, remember it
        if (System.Array.Exists(rifles, rifle => rifle == newWeapon))
        {
            lastSelectedRifle = newWeapon;
        }

        // Update the projectile prefab in your pool manager.
        if (ProjectilePoolManager.Instance != null)
        {
            ProjectilePoolManager.Instance.ChangeProjectilePrefab(currentWeapon.projectilePrefab);
        }

        if (currentWeapon.reloadText != null)
            currentWeapon.reloadText.text = "";

        // Update UI icons for rifles.
        UpdateRifleIcons();

        // Update the detection range in ZDetector to reflect the weapon's range.
        if (rangeDetector != null)
        {
            rangeDetector.detectionRadius = currentWeapon.range;
        }

        Debug.Log("Equipped weapon: " + currentWeapon.weaponName + " with range: " + currentWeapon.range);
    }

    /// <summary>
    /// Equips the pistol.
    /// </summary>
    public void EquipPistol() => EquipWeapon(pistol);

    /// <summary>
    /// Equips a rifle based on its index in the rifles array.
    /// </summary>
    public void EquipRifle(int index)
    {
        if (rifles != null && index >= 0 && index < rifles.Length)
        {
            EquipWeapon(rifles[index]);
        }
        else
        {
            Debug.LogWarning("Invalid rifle index selected.");
        }
    }

    public void _EquipRifile()
    {
        EquipRifle(RifleIndex);
    }
    /// <summary>
    /// Updates the UI icons so that only the active rifle's icon is enabled.
    /// If the current weapon is not a rifle, all rifle icons are disabled.
    /// </summary>
    private void UpdateRifleIcons()
    {
        if (rifles == null) return;

        foreach (var rifle in rifles)
        {
            if (rifle.icon != null)
            {
                // Stay visible if rifle is active OR it was the last selected
                bool isActive = (currentWeapon == rifle || lastSelectedRifle == rifle);
                rifle.icon.enabled = isActive;
            }
        }
    }


    /// <summary>
    /// Returns the current weapon's fire rate.
    /// </summary>
    public float GetFireRate() => currentWeapon != null ? currentWeapon.fireRate : 0.5f;

    /// <summary>
    /// Returns the current weapon's damage.
    /// </summary>
    public int GetDamage() => currentWeapon != null ? currentWeapon.damage : 10;

    /// <summary>
    /// Checks whether the current weapon can shoot (not reloading and has ammo).
    /// </summary>
    public bool CanShoot() => !isReloading && currentAmmo > 0;

    /// <summary>
    /// Consumes one ammo when a shot is fired; triggers reload if ammo reaches zero.
    /// </summary>
    public void ConsumeAmmo()
    {
        if (CanShoot())
        {
            currentAmmo--;
            if (currentAmmo <= 0)
            {
                Debug.Log("Ammo depleted. Starting reload for " + currentWeapon.weaponName);
                StartCoroutine(Reload());
            }
        }
    }

    /// <summary>
    /// Handles the reload process, displaying a countdown on the reloadText.
    /// </summary>
    private IEnumerator Reload()
    {

        isReloading = true;
        // currentWeapon.weaponButton.interactable = false;
        float reloadDuration = currentWeapon.reloadTime;
        float timer = 0f;

        while (timer < reloadDuration)
        {
            timer += Time.deltaTime;
            if (currentWeapon.reloadText != null)
                currentWeapon.reloadText.text = $"{Mathf.Ceil(reloadDuration - timer)}";
            yield return null;
        }

        currentAmmo = currentWeapon.maxAmmo;
        isReloading = false;
        //  currentWeapon.weaponButton.interactable = true;

        if (currentWeapon.reloadText != null)
            currentWeapon.reloadText.text = "";

        Debug.Log("Reload complete for " + currentWeapon.weaponName);
    }

    /// <summary>
    /// Hides the reload texts for all weapons.
    /// </summary>
    private void HideAllReloadTexts()
    {
        if (pistol != null && pistol.reloadText != null)
            pistol.reloadText.text = "";
        if (rifles != null)
        {
            foreach (var rifle in rifles)
            {
                if (rifle.reloadText != null)
                    rifle.reloadText.text = "";
            }
        }
    }
}
