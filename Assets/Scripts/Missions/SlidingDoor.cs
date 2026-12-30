using UnityEngine;
using UnityEngine.AI;

namespace LtAhmed.Missions
{
    // Two panels that slide apart. Shut, it stops people, shots and eyes.
    public sealed class SlidingDoor : MonoBehaviour
    {
        public Transform left, right; public Vector3 slide = new Vector3(1.9f, 0, 0); public float seconds = .8f; public Collider block; public NavMeshObstacle carve; public bool open;
        public float Share { get; private set; } Vector3 l, r; bool ready;
        void Awake() { l = left.localPosition; r = right.localPosition; ready = true; if (carve != null) carve.enabled = !open; Place(open ? 1 : 0); }
        public void Place(float share) { if (!ready) { l = left.localPosition; r = right.localPosition; ready = true; } Share = share; float k = Mathf.SmoothStep(0, 1, share); left.localPosition = l - slide * k; right.localPosition = r + slide * k; }
        void Update()
        {
            float to = open ? 1 : 0; if (Share != to) Place(Mathf.MoveTowards(Share, to, Time.deltaTime / seconds)); bool shut = Share < .6f;
            if (block != null && block.enabled != shut) block.enabled = shut; if (carve != null && carve.enabled != shut) carve.enabled = shut;
        }
    }
}
