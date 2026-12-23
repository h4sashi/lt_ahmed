using System.Collections.Generic;
using UnityEngine;

// One optional, explicitly authored container. Ordinary world cover never sets concealment.
[DisallowMultipleComponent]
public sealed class BodyHidingSpot : MonoBehaviour
{
    [Tooltip("Body root placement inside the container. Required, and must be a child of this spot.")]
    [SerializeField] Transform storageAnchor;
    [Tooltip("Reachable interaction and body removal position outside the container. Required.")]
    [SerializeField] Transform removalAnchor;
    [Tooltip("Opaque physical container enclosing Storage Anchor.")]
    [SerializeField] Transform concealer;
    [SerializeField, Min(.1f)] float interactionRange = 2.5f;
    public static readonly HashSet<BodyHidingSpot> ActiveSpots = new HashSet<BodyHidingSpot>();
    NPCController storedBody;
    BodyCarry reservation;
    GameObject bodyHideAura;
    PlayerScript player;
    readonly Dictionary<Renderer, bool> storedVisibility = new Dictionary<Renderer, bool>();
    public Transform Concealer => concealer;
    public Vector3 StoragePosition => storageAnchor != null ? storageAnchor.position : transform.position;
    public NPCController StoredBody => Contains(storedBody) ? storedBody : null;
    public Vector3 RemovalPosition => removalAnchor != null ? removalAnchor.position : transform.position;
    public Vector3 InteractionPosition => RemovalPosition;
    public bool HasPlacement => storageAnchor != null && storageAnchor != transform && storageAnchor.IsChildOf(transform) &&
        removalAnchor != null && !removalAnchor.IsChildOf(storageAnchor);

    public bool InRange(Vector3 position) => isActiveAndEnabled &&
        (position - InteractionPosition).sqrMagnitude <= interactionRange * interactionRange;

    public bool Contains(NPCController body) => isActiveAndEnabled && HasPlacement && body != null &&
        body == storedBody && body.isDead && body.gameObject.activeInHierarchy &&
        body.Carrier == null && (body.transform.position - storageAnchor.position).sqrMagnitude < .04f;

    public bool CanStore(BodyCarry carrier) => carrier != null && InRange(carrier.transform.position) &&
        HasPlacement && StoredBody == null && (reservation == null || reservation == carrier);

    internal bool TryReserve(BodyCarry carrier)
    {
        ValidateContents();
        if (!CanStore(carrier) || carrier.Phase != BodyCarry.CarryPhase.Carrying || carrier.CarriedBody == null)
            return false;
        reservation = carrier;
        return true;
    }

    internal void CancelReservation(BodyCarry carrier)
    {
        if (reservation == carrier) reservation = null;
    }

    // Called only by BodyCarry after both existing End clips complete, after releasing the pair.
    internal bool CompleteHide(BodyCarry carrier, NPCController body)
    {
        bool valid = reservation == carrier && CanStore(carrier) && body != null && body.isDead &&
            body.Carrier == null && body.gameObject.activeInHierarchy && carrier.CarriedBody == body &&
            carrier.Phase == BodyCarry.CarryPhase.Dropping && carrier.CanReachBodyAt(body, InteractionPosition);
        CancelReservation(carrier);
        if (!valid) return false;
        storedBody = body;
        body.transform.SetPositionAndRotation(storageAnchor.position, storageAnchor.rotation);
        body.HidingSpot = this;
        // A stored body is inside a closed container. Keep its simulation alive,
        // but prevent the final death pose clipping through the doors or lid.
        if (concealer != null)
            foreach (var renderer in body.GetComponentsInChildren<Renderer>(true))
            {
                storedVisibility[renderer] = renderer.enabled;
                renderer.enabled = false;
            }
        return true;
    }

    // Checkpoint only: put a body back that was already stored here.
    internal void RestoreHidden(NPCController body)
    {
        if (body == null || !body.isDead || !HasPlacement) return;
        storedBody = body;
        body.transform.SetPositionAndRotation(storageAnchor.position, storageAnchor.rotation);
        body.HidingSpot = this;
        if (concealer != null)
            foreach (var renderer in body.GetComponentsInChildren<Renderer>(true))
            {
                storedVisibility[renderer] = renderer.enabled;
                renderer.enabled = false;
            }
    }

    internal bool RemoveBody(BodyCarry carrier)
    {
        ValidateContents();
        if (carrier == null || !InRange(carrier.transform.position) || StoredBody == null ||
            !carrier.CanReachBodyAt(storedBody, removalAnchor.position)) return false;
        ReleaseStoredBody(true);
        return true;
    }

    void ValidateContents()
    {
        if (!ReferenceEquals(storedBody, null) && !Contains(storedBody)) ReleaseStoredBody(false);
        if (reservation != null && (!reservation.IsActive || reservation.CarriedBody == null)) reservation = null;
    }

    void ReleaseStoredBody(bool placeOutside)
    {
        foreach (var item in storedVisibility)
            if (item.Key != null) item.Key.enabled = item.Value;
        storedVisibility.Clear();
        if (storedBody != null)
        {
            if (storedBody.HidingSpot == this) storedBody.HidingSpot = null;
            if (placeOutside && removalAnchor != null && storedBody.gameObject.activeInHierarchy)
                storedBody.transform.SetPositionAndRotation(removalAnchor.position, removalAnchor.rotation);
        }
        storedBody = null;
    }

    void Awake()
    {
        Transform aura = transform.Find("BodyHideAura");
        if (aura != null) bodyHideAura = aura.gameObject;
        SetAuraVisible(false);
    }

    void SetAuraVisible(bool visible)
    {
        if (bodyHideAura != null && bodyHideAura.activeSelf != visible)
            bodyHideAura.SetActive(visible);
    }

    void UpdateAura()
    {
        if (bodyHideAura == null) return;
        if (player == null || !player.gameObject.activeInHierarchy)
            player = FindFirstObjectByType<PlayerScript>();
        SetAuraVisible(player != null && player.gameObject.activeInHierarchy && player.IsCarryingBody &&
            player.Carry.CarriedBody != null && player.Carry.CarriedBody.isDead &&
            player.Carry.CarriedBody.gameObject.activeInHierarchy);
    }

    void OnEnable()
    {
        ActiveSpots.Add(this);
        UpdateAura();
    }

    void LateUpdate()
    {
        ValidateContents();
        UpdateAura();
    }

    void OnDisable()
    {
        ActiveSpots.Remove(this);
        SetAuraVisible(false);
        reservation = null;
        ReleaseStoredBody(true);
    }
    void OnDestroy() => ActiveSpots.Remove(this);
}
