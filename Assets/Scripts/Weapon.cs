using UnityEngine;

public class Weapon : MonoBehaviour
{
    public float damage = 9f;
    public float shootingRange = 12.5f;

    public Transform origin;
    public ParticleSystem[] muzzleFlash;
    public GameObject impactFX;

    public bool isFiring;
    /// <summary>A guard opens fire: from where, and at whom.</summary>
    public static event System.Action<Vector3, Vector3> Fired;

    GameObject droppedWeapon;
    Transform heldModel, heldParent;
    Vector3 heldPosition, heldScale;
    Quaternion heldRotation;
    Transform[] weaponParts;
    int[] heldLayers;
    Collider[] weaponColliders;
    bool[] heldColliderStates;

    public void DropForExecution()
    {
        StopShooting();
        if (droppedWeapon != null || origin == null) return;
        // The shared enemy rifle owns Origin; the Weapon component lives on the NPC.
        Transform model = origin.parent;
        if (model == null || model == transform || !model.IsChildOf(transform) ||
            model.GetComponent<MeshRenderer>() == null) return;

        heldModel = model; heldParent = model.parent;
        heldPosition = model.localPosition; heldRotation = model.localRotation; heldScale = model.localScale;
        weaponParts = model.GetComponentsInChildren<Transform>(true);
        heldLayers = new int[weaponParts.Length];
        for (int i = 0; i < weaponParts.Length; i++)
        {
            heldLayers[i] = weaponParts[i].gameObject.layer;
            weaponParts[i].gameObject.layer = 0; // The dropped rifle is a world prop, outside enemy silhouette passes.
        }
        weaponColliders = model.GetComponentsInChildren<Collider>(true);
        heldColliderStates = new bool[weaponColliders.Length];
        for (int i = 0; i < weaponColliders.Length; i++)
        {
            heldColliderStates[i] = weaponColliders[i].enabled;
            weaponColliders[i].enabled = false;
        }

        // A separate physics root leaves the authored gun and attachment settings intact.
        droppedWeapon = new GameObject("Dropped " + model.name);
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(droppedWeapon, gameObject.scene);
        droppedWeapon.transform.SetPositionAndRotation(model.position, model.rotation);
        model.SetParent(droppedWeapon.transform, true);
        Bounds bounds = new Bounds();
        bool hasBounds = false;
        foreach (MeshRenderer mesh in model.GetComponentsInChildren<MeshRenderer>())
        {
            Bounds local = mesh.localBounds;
            for (int corner = 0; corner < 8; corner++)
            {
                Vector3 point = local.center + Vector3.Scale(local.extents,
                    new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1));
                point = droppedWeapon.transform.InverseTransformPoint(mesh.transform.TransformPoint(point));
                if (!hasBounds) { bounds = new Bounds(point, Vector3.zero); hasBounds = true; }
                else bounds.Encapsulate(point);
            }
        }
        var collider = droppedWeapon.AddComponent<BoxCollider>();
        collider.center = bounds.center;
        collider.size = Vector3.Max(bounds.size, Vector3.one * .02f);
        // The gun falls against the level without kicking either participant during the animation.
        foreach (Collider hitbox in GetComponentsInChildren<Collider>(true))
            Physics.IgnoreCollision(collider, hitbox);
        var player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
            foreach (Collider hitbox in player.GetComponentsInChildren<Collider>(true))
                Physics.IgnoreCollision(collider, hitbox);
        var body = droppedWeapon.AddComponent<Rigidbody>();
        body.mass = 2f;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
    }

    public void RestoreAfterCancelledExecution()
    {
        if (droppedWeapon == null || heldModel == null || heldParent == null) return;
        droppedWeapon.SetActive(false);
        heldModel.SetParent(heldParent, false);
        heldModel.localPosition = heldPosition; heldModel.localRotation = heldRotation; heldModel.localScale = heldScale;
        for (int i = 0; i < weaponParts.Length; i++)
            if (weaponParts[i] != null) weaponParts[i].gameObject.layer = heldLayers[i];
        for (int i = 0; i < weaponColliders.Length; i++)
            if (weaponColliders[i] != null) weaponColliders[i].enabled = heldColliderStates[i];
        Destroy(droppedWeapon);
        droppedWeapon = null; heldModel = heldParent = null;
        weaponParts = null; heldLayers = null; weaponColliders = null; heldColliderStates = null;
    }

    // Glass stops people and shots, not eyes. Levels without a collider on that layer never notice.
    public static bool GlassBetween(Vector3 from, Vector3 to)
    {
        int glass = LayerMask.GetMask("Glass");
        return glass != 0 && Physics.Linecast(from + Vector3.up * 1.2f, to + Vector3.up * 1.2f, glass, QueryTriggerInteraction.Ignore);
    }

    public void Shoot(Transform target)
    {
        if (droppedWeapon != null) return;
        Fired?.Invoke(transform.position, target.position);
        // Calculate the direction to the target
        Vector3 direction = target.position - origin.position;
        float distance = direction.magnitude;

        // Draw a line from the weapon's origin to the target's position
        Debug.DrawLine(origin.position, target.position, Color.red, 1.0f);
        // Debug.Log("Shooting distance = " + distance);
        // Play the muzzle flash effects
        foreach (var p in muzzleFlash)
        {
            p.Play();
            p.loop = true;
        }

        // Apply damage to the player
        if (distance <= shootingRange && !GlassBetween(transform.position, target.position))
        {
            target.GetComponent<PlayerHealth>().TakeDamage(damage);
        }


        // Create impact effect at the target's position
        GameObject impactGO = Instantiate(impactFX, target.position, Quaternion.LookRotation(direction));
        Destroy(impactGO, 1f);
    }

    public void StopShooting()
    {
        isFiring = false;
        if (muzzleFlash == null) return;
        foreach (var p in muzzleFlash)
        {
            if (p == null) continue;
            p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = p.main;
            main.loop = false;
        }
    }

    // Method to align the weapon's z rotation with the enemy's transform
    public void AlignWithEnemy(Transform player)
    {
        if (droppedWeapon != null) return;
        Vector3 direction = player.position - origin.position;
        direction.y = 0f; // Ensure no rotation around y-axis
        Quaternion rotation = Quaternion.LookRotation(direction);
        Vector3 enemyDir = player.position - transform.position;
        Quaternion enemyRot = Quaternion.LookRotation(enemyDir);
        transform.rotation = enemyRot;
        origin.rotation = rotation;
    }
}
