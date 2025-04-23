using UnityEngine;

public class CameraController : MonoBehaviour
{
    public Transform target; // Assign the player transform here
    public Vector3 offset = new Vector3(0f, 5f, -10f); // Default camera offset
    public float smoothSpeed = 5f; // Smoothing factor

    void LateUpdate()
    {
        if (target == null) return;

        Vector3 desiredPosition = target.position + offset;
        Vector3 smoothedPosition = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);

        transform.position = smoothedPosition;

        // Keep original camera rotation (no tracking of player's rotation)
        // If needed, you could also set a fixed rotation like this:
        // transform.rotation = Quaternion.Euler(30f, 0f, 0f);
    }
}
