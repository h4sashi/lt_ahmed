using System.Collections.Generic;
using SleepySailor.ColdStateUI;
using UnityEngine;

namespace SixPathStudios.BundlesUI
{
    /// <summary>The bundle's operatives, side by side in the container lane.</summary>
    public sealed class BundleShopPreview : MonoBehaviour
    {
        ColdLane lane;
        public IReadOnlyList<GameObject> Actors => lane != null ? lane.Models : System.Array.Empty<GameObject>();
        public Camera PreviewCamera => lane != null && lane.Stage != null ? lane.Stage.View : null;
        public GameObject Stage => lane != null && lane.Stage != null ? lane.Stage.gameObject : null;
        public GameObject Actor => Actors.Count > 0 ? Actors[0] : null;
        public bool Available => Actors.Count > 0;
        public void Initialize(ColdLane target) => lane = target;

        public void Show(GameObject prefab, params GameObject[] additional)
        {
            var all = new List<GameObject>(); if (prefab != null) all.Add(prefab);
            if (additional != null) foreach (var item in additional) if (item != null) all.Add(item);
            lane.ShowOperatives(null, all.ToArray());
        }
        public void Rotate() => lane.Rotate(45);

        /// <summary>The lowest point of the posed body, so its soles can meet the ground.</summary>
        public static float LowestVertex(GameObject actor)
        {
            float lowest = float.PositiveInfinity;
            var pose = new Mesh(); var vertices = new List<Vector3>();
            foreach (var renderer in actor.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!renderer.enabled) continue;
                // Compensate the imported renderer scale before transforming the baked vertices to world space.
                renderer.BakeMesh(pose, true); pose.GetVertices(vertices);
                foreach (var vertex in vertices) lowest = Mathf.Min(lowest, renderer.transform.TransformPoint(vertex).y);
                pose.Clear();
            }
            if (Application.isPlaying) Destroy(pose); else DestroyImmediate(pose);
            return lowest;
        }
        public void Clear() { if (lane != null) lane.Clear(); }
    }
}
