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

        // Cache button references and initialize ammo
        if (pistol != null)
        {
            pistol.weaponButton = pistol.weaponButton; // assign via inspector
            pistol.currentAmmo = pistol.maxAmmo;
            pistol.isReloading = false;
        }

        if (rifles != null && rifles.Length > 0)
        {
            foreach (var r in rifles)
            {
                r.weaponButton = r.weaponButton; // assign via inspector
                r.currentAmmo = r.maxAmmo;
                r.isReloading = false;
            }

            // Set the lastSelectedRifle to the default rifle (first one in array)
            lastSelectedRifle = rifles[RifleIndex];
            UpdateRifleIcons(); // This ensures the icon is visible at game start
        }

        // Default to pistol on start
        EquipWeapon(pistol);

    }

    public void EquipWeapon(Weapon newWeapon)
    {
        // Stop any reload coroutine on previous weapon
        if (currentWeapon != null && currentWeapon.isReloading)
            StopCoroutine("ReloadCoroutine");

        currentWeapon = newWeapon;

        // Remember last rifle if equipping a rifle
        if (System.Array.Exists(rifles, rifle => rifle == newWeapon))
            lastSelectedRifle = newWeapon;

        // Update projectile prefab
        if (ProjectilePoolManager.Instance != null)
            ProjectilePoolManager.Instance.ChangeProjectilePrefab(currentWeapon.projectilePrefab);

        // Clear reload UI
        if (currentWeapon.reloadText != null)
            currentWeapon.reloadText.text = "";

        // Update rifle icons
        UpdateRifleIcons();

        // Update detection range
        if (rangeDetector != null)
            rangeDetector.detectionRadius = currentWeapon.range;

        // Refresh button states
        UpdateWeaponButtons();

        Debug.Log($"Equipped weapon: {currentWeapon.weaponName} (Ammo: {currentWeapon.currentAmmo}/{currentWeapon.maxAmmo})");
    }

    public void EquipPistol()
    {
        Debug.Log("Equipping pistol");
        EquipWeapon(pistol);
    }
    public void EquipRifle(int index)
    {
        Debug.Log($"Equipping rifle at index: {index}");
        if (rifles != null && index >= 0 && index < rifles.Length)
            EquipWeapon(rifles[index]);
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
                // Show icon if it's either the current weapon or the last selected rifle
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
                Debug.Log($"Ammo depleted. Starting reload for {currentWeapon.weaponName}");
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

        // Refresh buttons after reload
        UpdateWeaponButtons();

        Debug.Log($"Reload complete for {wpn.weaponName}");
    }

    private void UpdateWeaponButtons()
    {
        // Pistol button
        if (pistol != null && pistol.weaponButton != null)
            pistol.weaponButton.interactable = !pistol.isReloading && pistol.currentAmmo > 0;

        // Rifle buttons
        if (rifles != null)
        {
            foreach (var r in rifles)
            {
                if (r.weaponButton != null)
                    r.weaponButton.interactable = !r.isReloading && r.currentAmmo > 0;
            }
        }

        // Ensure current weapon's button is disabled if reloading
        if (currentWeapon != null && currentWeapon.weaponButton != null)
            currentWeapon.weaponButton.interactable = !currentWeapon.isReloading;
    }
}
