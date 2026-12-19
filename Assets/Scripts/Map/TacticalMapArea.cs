using UnityEngine;

// Optional authored room name. Existing world signs supply the area's detailed notes.
public sealed class TacticalMapArea : MonoBehaviour
{
    public string title;
    public Vector3 localAnchor;
    public Vector2 size = new Vector2(12, 12);
    public Vector3 WorldAnchor => transform.TransformPoint(localAnchor);
}
