using UnityEngine;

namespace LtAhmed.Missions
{
    // The world that slides past a train which stands still. Every tile is the same, so jumping back by one length cannot be seen.
    [DefaultExecutionOrder(70)]
    public sealed class RollingScenery : MonoBehaviour
    {
        public Transform[] tiles = System.Array.Empty<Transform>();
        [Min(1)] public float length = 144;
        [Tooltip("World X of the first tile when nothing has moved.")] public float first = -200;
        [Tooltip("Units per second, towards the west.")] public float speed = 18;
        public float Travelled { get; private set; }
        void OnEnable() => Place();
        void Update() { Travelled = Mathf.Repeat(Travelled + speed * Time.deltaTime, length); Place(); }
        void Place() { for (int i = 0; i < tiles.Length; i++) if (tiles[i] != null) { var p = tiles[i].localPosition; p.x = first + i * length - Travelled; tiles[i].localPosition = p; } }
    }
}
