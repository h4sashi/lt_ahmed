using System.Collections.Generic;
using UnityEngine;

enum AnimState
{
    isRunning,
    isFiring,
}

[RequireComponent(typeof(CapsuleCollider), typeof(ZPlayerHealth))]
[RequireComponent(typeof(Animator), typeof(ZDetector), typeof(ZWeapon))]
public class SideScrollController : MonoBehaviour
{
    [Header("Movement")]
    public string joystickName = "Movement";
    public float moveSpeed = 5f;
    public float rotationSpeed = 10f;

    [Header("Projectile Shooting")]
    public Transform firePoint;
    public float fireRate = 0.5f;

    private Animator animator;
    private ZDetector detector;
    public ZWeapon weaponManager;

    private bool isDead = false;
    private bool isShooting = false;

    void Awake()
    {
        animator = GetComponent<Animator>();
        detector = GetComponent<ZDetector>();

        if (weaponManager == null)
            weaponManager = GetComponent<ZWeapon>();
    }

    void Update()
    {
        if (isDead) return;

        HandleMovement();
        HandleTargetingAndShooting();
        HandleContinuousShooting();
    }

    void HandleMovement()
    {
        float h = UltimateJoystick.GetHorizontalAxis(joystickName);
        float v = UltimateJoystick.GetVerticalAxis(joystickName);
        Vector3 dir = new Vector3(h, 0f, v);

        bool moving = dir.sqrMagnitude > 0.01f;
        if (moving)
        {
            transform.Translate(dir.normalized * moveSpeed * Time.deltaTime, Space.World);
            Quaternion targetRot = Quaternion.LookRotation(dir, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);

            animator?.SetBool("isRunning", true);
            animator?.SetBool("isFiring", false);
        }
        else
        {
            animator?.SetBool("isRunning", false);
            animator?.SetBool("isFiring", false);
        }
    }

    void HandleTargetingAndShooting()
    {
        if (detector.detectedEnemies.Count == 0)
        {
            isShooting = false;
            return;
        }

        float h = UltimateJoystick.GetHorizontalAxis(joystickName);
        float v = UltimateJoystick.GetVerticalAxis(joystickName);
        bool moving = new Vector3(h, 0f, v).sqrMagnitude > 0.01f;

        if (!moving)
        {
            Transform closest = GetClosestEnemy(detector.detectedEnemies);
            if (closest != null)
            {
                Vector3 toEnemy = closest.position - transform.position;
                toEnemy.y = 0f;
                if (toEnemy.sqrMagnitude > 0.01f)
                {
                    Quaternion lookRot = Quaternion.LookRotation(toEnemy);
                    transform.rotation = Quaternion.Slerp(transform.rotation, lookRot, rotationSpeed * Time.deltaTime);
                }

                animator?.SetBool("isFiring", true);
                animator?.SetBool("isRunning", false);
                isShooting = true;
            }
        }
        else
        {
            animator?.SetBool("isFiring", false);
            isShooting = false;
        }
    }

    void HandleContinuousShooting()
    {
        if (isShooting)
        {
            if (!IsInvoking(nameof(TryShoot)))
                InvokeRepeating(nameof(TryShoot), 0f, weaponManager.GetFireRate());
        }
        else
        {
            if (IsInvoking(nameof(TryShoot)))
                CancelInvoke(nameof(TryShoot));
        }
    }

    // Called by InvokeRepeating or AnimationEvent
    public void TryShoot()
    {
        if (firePoint == null || ProjectilePoolManager.Instance == null || weaponManager == null)
            return;

        if (!weaponManager.CanShoot())
            return;

        GameObject proj = ProjectilePoolManager.Instance.GetProjectile(firePoint.position, firePoint.rotation);
        if (proj != null)
        {
            Projectile script = proj.GetComponent<Projectile>();
            if (script != null)
                script.damage = weaponManager.GetDamage();
        }

        weaponManager.ConsumeAmmo();
    }

    Transform GetClosestEnemy(List<Transform> enemies)
    {
        Transform closest = null;
        float minDist = Mathf.Infinity;
        foreach (var e in enemies)
        {
            float dist = (e.position - transform.position).sqrMagnitude;
            if (dist < minDist)
            {
                minDist = dist;
                closest = e;
            }
        }
        return closest;
    }

#if UNITY_EDITOR
    void OnDrawGizmos()
    {
        if (!Application.isPlaying || detector.detectedEnemies.Count == 0 || firePoint == null)
            return;

        Transform closest = GetClosestEnemy(detector.detectedEnemies);
        if (closest != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(firePoint.position, closest.position);
        }
    }
#endif

    public void DisableEnemyHealthCanvases()
    {
        foreach (var enemy in detector.detectedEnemies)
        {
            var eh = enemy.GetComponent<ZEnemyHealth>();
            if (eh != null && eh.healthCanvas != null)
                eh.healthCanvas.SetActive(false);
        }
    }

    public void DisableEnemyAnimations()
    {
        foreach (var enemy in detector.detectedEnemies)
        {
            var anim = enemy.GetComponent<Animator>();
            if (anim != null)
                anim.enabled = false;
        }
    }

    private void Die()
    {
        isDead = true;
        DisableEnemyHealthCanvases();
        DisableEnemyAnimations();
        animator?.SetBool(AnimState.isRunning.ToString(), false);
        animator?.SetBool(AnimState.isFiring.ToString(), false);
        animator?.Play("Death");
    }
}
