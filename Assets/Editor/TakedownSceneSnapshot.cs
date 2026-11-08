using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// Read-only scene capture for reproducing camera geometry in an isolated project.
public static class TakedownSceneSnapshot
{
    const string Output = "/private/tmp/lt-ahmed-takedown-scene.json";
    [Serializable] public class Snapshot
    {
        public string scene;
        public bool playing;
        public List<Shape> colliders = new List<Shape>();
        public List<Actor> actors = new List<Actor>();
    }
    [Serializable] public class Actor
    {
        public string name;
        public Vector3 position, scale;
        public Quaternion rotation;
        public bool player, pairedTakedowns, cinematicCamera;
        public float radius, baseOffset;
    }
    [Serializable] public class Shape
    {
        public string name, kind, mesh;
        public long meshId;
        public int layer, direction;
        public Vector3 position, scale, center, size;
        public Quaternion rotation;
        public float radius, height;
        public bool convex, eventVolume, visibleGeometry;
    }

    [MenuItem("Tools/Combat/Export Camera Scene Geometry")]
    public static void Capture()
    {
        var snapshot = new Snapshot { scene = SceneManager.GetActiveScene().path, playing = EditorApplication.isPlaying };
        foreach (var agent in UnityEngine.Object.FindObjectsByType<UnityEngine.AI.NavMeshAgent>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var player = agent.GetComponent<PlayerScript>();
            if (player == null && agent.GetComponent<NPCController>() == null) continue;
            snapshot.actors.Add(new Actor { name = agent.name, position = agent.transform.position,
                rotation = agent.transform.rotation, scale = agent.transform.lossyScale, player = player != null,
                pairedTakedowns = player != null && player.enablePairedTakedowns,
                cinematicCamera = player != null && new SerializedObject(player).FindProperty("enableTakedownCamera").boolValue,
                radius = agent.radius, baseOffset = agent.baseOffset });
        }
        foreach (var collider in UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsSortMode.None))
        {
            if (!collider.enabled || collider.isTrigger || collider.GetComponentInParent<PlayerScript>() != null ||
                collider.GetComponentInParent<NPCController>() != null) continue;
            string path = collider.name;
            for (Transform parent = collider.transform.parent; parent != null; parent = parent.parent)
                path = parent.name + "/" + path;
            var shape = new Shape { name = path, kind = collider.GetType().Name, layer = collider.gameObject.layer,
                position = collider.transform.position, rotation = collider.transform.rotation, scale = collider.transform.lossyScale,
                eventVolume = collider.TryGetComponent<TriggerEvent>(out _) };
            foreach (var renderer in collider.GetComponentsInChildren<Renderer>(true))
                shape.visibleGeometry |= renderer.enabled && renderer.gameObject.activeInHierarchy;
            if (collider is BoxCollider box) { shape.center = box.center; shape.size = box.size; }
            else if (collider is SphereCollider sphere) { shape.center = sphere.center; shape.radius = sphere.radius; }
            else if (collider is CapsuleCollider capsule)
            { shape.center = capsule.center; shape.radius = capsule.radius; shape.height = capsule.height; shape.direction = capsule.direction; }
            else if (collider is MeshCollider mesh && mesh.sharedMesh != null)
            {
                shape.mesh = AssetDatabase.GetAssetPath(mesh.sharedMesh);
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(mesh.sharedMesh, out string guid, out shape.meshId);
                shape.convex = mesh.convex;
            }
            else continue;
            snapshot.colliders.Add(shape);
        }
        File.WriteAllText(Output, JsonUtility.ToJson(snapshot, true));
        Debug.Log("Camera geometry captured without changing the scene: " + Output + " (" + snapshot.colliders.Count + " colliders)");
    }
}
