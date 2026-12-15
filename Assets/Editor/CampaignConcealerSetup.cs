using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

// Exports precise additions for the text installer. Never saves the editing scene.
[InitializeOnLoad]
public static class CampaignConcealerSetup
{
    const string Folder = "Library/CampaignConcealers";
    static Queue<string> pending;
    static readonly List<Placement> placements = new List<Placement>();
    static bool verify;
    [Serializable] public sealed class Placement
    {
        public string scene, name, sourceGuid, prefab, prefabGuid;
        public long component, instance, storageTransform, rootTransform, removalTransform, prefabRoot, prefabObject;
        public Vector3 position, storageLocal, rootLocal, removalLocal;
        public Quaternion rotation;
        public string notes;
    }
    [Serializable] public sealed class Plan { public Placement[] placements; }
    static CampaignConcealerSetup() => EditorApplication.update += Tick;
    static void Tick()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        try
        {
            if (File.Exists("Library/CampaignConcealers-Plan.request") || File.Exists("Library/CampaignConcealers-Verify.request"))
            {
                bool resume = File.Exists("Library/CampaignConcealers-Plan.request") && File.ReadAllText("Library/CampaignConcealers-Plan.request").Trim() == "resume";
                verify = File.Exists("Library/CampaignConcealers-Verify.request");
                File.Delete("Library/CampaignConcealers-Plan.request"); File.Delete("Library/CampaignConcealers-Verify.request");
                Directory.CreateDirectory(Folder); File.Delete(Folder + "/error.txt"); File.Delete(Folder + "/done.txt");
                placements.Clear();
                if (resume && !verify && File.Exists(Folder + "/placements.json")) placements.AddRange(JsonUtility.FromJson<Plan>(File.ReadAllText(Folder + "/placements.json")).placements);
                pending = new Queue<string>(CampaignBodyHidingSetup.Scenes().Where(path => !placements.Any(p => p.scene == path)));
                if (!verify) BuildPrefabs();
            }
            if (pending == null) return;
            Inspect(pending.Dequeue());
            File.WriteAllText(Folder + (verify ? "/verification.json" : "/placements.json"), JsonUtility.ToJson(new Plan { placements = placements.ToArray() }, true));
            if (pending.Count == 0)
            {
                pending = null;
                File.WriteAllText(Folder + "/done.txt", $"PASS: {placements.Count} physical containers across {placements.Select(p => p.scene).Distinct().Count()} scenes.\n");
            }
        }
        catch (Exception error) { pending = null; File.WriteAllText(Folder + "/error.txt", error.ToString()); Debug.LogException(error); }
    }
    static void Require(bool condition, string message) { if (!condition) throw new Exception(message); }
    static string PropPath(bool office, bool narrow = false) => "Assets/Prefabs/" + (narrow ? "BodyHideUtilityLocker" : office ? "BodyHideOfficeCabinet" : "BodyHideSupplyCrate") + ".prefab";
    static Vector3 Size(bool office, bool narrow = false) => narrow ? new Vector3(1.25f, 3.1f, 1.15f) : office ? new Vector3(2.2f, 3.1f, 1.25f) : new Vector3(2.8f, 1.65f, 1.5f);
    static void BuildPrefabs()
    {
        foreach (int kind in new[] {0, 1, 2})
        {
            bool office = kind == 0, narrow = kind == 2;
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PropPath(office, narrow)) != null) continue;
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var root = new GameObject(narrow ? "Concealment - Utility Locker" : office ? "Concealment - Office Storage Cabinet" : "Concealment - Supply Crate");
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
                string source = narrow ? "Assets/PolygonMilitary/Prefabs/Props/Military/SM_Prop_Locker_01.prefab" : office ? "Assets/LowPolyOfficeInterior/Prefabs/Int_Furniture/Cabinet1_C1.prefab" : "Assets/PolygonMilitary/Prefabs/Props/SM_Prop_Crate_Wood_03.prefab";
                var visual = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(source), root.transform);
                visual.transform.localPosition = Vector3.zero; visual.transform.localRotation = Quaternion.identity;
                Bounds bounds = new Bounds(); bool first = true;
                foreach (var mesh in visual.GetComponentsInChildren<MeshFilter>())
                {
                    var b = mesh.sharedMesh.bounds;
                    for (int i = 0; i < 8; i++)
                    {
                        var point = mesh.transform.TransformPoint(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)));
                        if (first) { bounds = new Bounds(point, Vector3.zero); first = false; } else bounds.Encapsulate(point);
                    }
                }
                var size = Size(office, narrow);
                visual.transform.localScale = new Vector3(size.x / bounds.size.x, size.y / bounds.size.y, size.z / bounds.size.z);
                visual.transform.localPosition = -Vector3.Scale(bounds.center - Vector3.up * bounds.extents.y, visual.transform.localScale);
                foreach (var collider in visual.GetComponentsInChildren<Collider>()) UnityEngine.Object.DestroyImmediate(collider);
                var box = root.AddComponent<BoxCollider>(); box.size = size; box.center = Vector3.up * size.y * .5f;
                var obstacle = root.AddComponent<NavMeshObstacle>(); obstacle.shape = NavMeshObstacleShape.Box;
                obstacle.size = size; obstacle.center = box.center; obstacle.carving = true; obstacle.carveOnlyStationary = true;
                PrefabUtility.SaveAsPrefabAsset(root, PropPath(office, narrow));
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
    static void Inspect(string path)
    {
        var scene = EditorSceneManager.OpenPreviewScene(path);
        try
        {
            var components = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Component>(true)).ToArray();
            var spots = components.OfType<BodyHidingSpot>().ToArray();
            // The office furniture pack identifies the indoor office missions; military and landscape maps use supply crates.
            bool office = components.OfType<MeshFilter>().Count(m => AssetDatabase.GetAssetPath(m.sharedMesh).Contains("LowPolyOfficeInterior")) > 15;
            var colliders = components.OfType<Collider>().Where(c => c.enabled && !c.isTrigger && c.gameObject.activeInHierarchy &&
                c.GetComponentInParent<PlayerScript>() == null && c.GetComponentInParent<NPCController>() == null && c.GetComponentInParent<TriggerEvent>() == null).ToArray();
            var npc = components.OfType<NPCController>().First();
            float height = npc.GetComponent<NavMeshAgent>().baseOffset * Mathf.Abs(npc.transform.lossyScale.y);
            Physics.SyncTransforms();
            foreach (var spot in spots)
            {
                var settings = new SerializedObject(spot);
                var storage = (Transform)settings.FindProperty("storageAnchor").objectReferenceValue;
                var container = (Transform)settings.FindProperty("concealer").objectReferenceValue;
                var placement = new Placement { scene = path, name = spot.name };
                if (verify)
                {
                    Require(container != null, path + ": no physical container for " + spot.name);
                    var box = container.GetComponent<BoxCollider>();
                    Require(box != null && box.enabled && !box.isTrigger && container.GetComponentsInChildren<MeshRenderer>().Any(r => r.enabled), path + ": invalid container " + spot.name);
                    Require(Vector3.Distance(box.ClosestPoint(storage.position + Vector3.up * .15f), storage.position + Vector3.up * .15f) < .001f, path + ": storage outside container " + spot.name);
                    Require(Vector3.Distance(box.ClosestPoint(spot.RemovalPosition), spot.RemovalPosition) > .001f, path + ": removal inside container " + spot.name);
                    Require(Vector3.Distance(box.ClosestPoint(spot.RemovalPosition + Vector3.up * .8f), spot.RemovalPosition + Vector3.up * .8f) >= .65f,
                        path + ": inadequate approach clearance " + spot.name);
                    Require(container.GetComponent<NavMeshObstacle>().carving, "Container must carve navigation.");
                    placement.position = container.position; placement.prefab = AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(container.gameObject));
                    placements.Add(placement); continue;
                }
                Vector3 direction = Vector3.ProjectOnPlane(spot.RemovalPosition - storage.position, Vector3.up).normalized;
                if (direction.sqrMagnitude < .5f) direction = -spot.transform.forward;
                Quaternion facing = Quaternion.LookRotation(direction);
                string prefabPath = PropPath(office);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                var prop = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                var probe = prop.GetComponent<BoxCollider>(); var size = Size(office);
                Vector3 floor = spot.RemovalPosition - Vector3.up * height;
                bool found = false; var diagnostics = new List<string>();
                // A utility locker fits tight service alleys where a broad crate cannot.
                for (int kind = 0; kind < 2 && !found; kind++)
                {
                if (kind == 1)
                {
                    UnityEngine.Object.DestroyImmediate(prop);
                    prefabPath = PropPath(false, true);
                    prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                    prop = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                    probe = prop.GetComponent<BoxCollider>();
                }
                // Search compact clear footprints around the already reachable approach.
                for (int radius = 0; radius < 9 && !found; radius++)
                foreach (float angle in new[] {0f, -30f, 30f, -60f, 60f, -90f, 90f, -120f, 120f, 180f})
                {
                    Vector3 outward = Quaternion.Euler(0, angle, 0) * direction;
                    Quaternion rotation = Quaternion.LookRotation(outward);
                    Vector3 test = floor - outward * (1.65f + radius * .2f);
                    // Authored marker roots may lie below the walking surface. Seat props on actual floor geometry.
                    var floorHits = colliders.Select(c => c.Raycast(new Ray(test + Vector3.up * 1.2f, Vector3.down), out var hit, 2.5f) ? (float?)hit.point.y : null).Where(y => y.HasValue).Select(y => y.Value).ToArray();
                    if (floorHits.Length == 0) continue;
                    test.y = floorHits.Where(y => Mathf.Abs(y - floor.y) <= .85f).DefaultIfEmpty(float.NaN).Max();
                    if (float.IsNaN(test.y)) continue;
                    prop.transform.SetPositionAndRotation(test, rotation); Physics.SyncTransforms();
                    Vector3 approach = spot.RemovalPosition + Vector3.up * .8f;
                    if (Vector3.Distance(probe.ClosestPoint(approach), approach) < .72f) continue;
                    bool blocked = colliders.Any(other => other.bounds.max.y > test.y + .35f &&
                        Physics.ComputePenetration(probe, prop.transform.position + Vector3.up * .08f, rotation,
                            other, other.transform.position, other.transform.rotation, out _, out float depth) && depth > .08f);
                    if (blocked) {
                        if (diagnostics.Count < 12) diagnostics.Add(test + ": " + string.Join(", ", colliders.Where(other => other.bounds.max.y > test.y + .35f && Physics.ComputePenetration(probe, prop.transform.position + Vector3.up * .08f, rotation, other, other.transform.position, other.transform.rotation, out _, out float depth) && depth > .08f).Select(c => c.name + " " + c.bounds)));
                        continue;
                    }
                    placement.position = test; placement.rotation = rotation; found = true; break;
                }
                }
                if (!found) File.WriteAllText(Folder + "/footprint-diagnostic.txt", path + " removal=" + spot.RemovalPosition + " height=" + height + "\n" + string.Join("\n", diagnostics));
                Require(found, path + ": no unobstructed container footprint for " + spot.name + " at " + storage.position);
                var source = PrefabUtility.GetCorrespondingObjectFromSource(spot);
                placement.instance = (long)GlobalObjectId.GetGlobalObjectIdSlow(spot).targetPrefabId;
                if (source != null) AssetDatabase.TryGetGUIDAndLocalFileIdentifier(source, out placement.sourceGuid, out placement.component);
                else placement.component = (long)GlobalObjectId.GetGlobalObjectIdSlow(spot).targetObjectId;
                var storageSource = PrefabUtility.GetCorrespondingObjectFromSource(storage);
                placement.storageTransform = storageSource != null ? (long)GlobalObjectId.GetGlobalObjectIdSlow(storageSource).targetObjectId : (long)GlobalObjectId.GetGlobalObjectIdSlow(storage).targetObjectId;
                var rootSource = PrefabUtility.GetCorrespondingObjectFromSource(spot.transform);
                placement.rootTransform = (long)GlobalObjectId.GetGlobalObjectIdSlow(rootSource != null ? rootSource : spot.transform).targetObjectId;
                var removal = (Transform)settings.FindProperty("removalAnchor").objectReferenceValue;
                var removalSource = PrefabUtility.GetCorrespondingObjectFromSource(removal);
                placement.removalTransform = (long)GlobalObjectId.GetGlobalObjectIdSlow(removalSource != null ? removalSource : removal).targetObjectId;
                Vector3 delta = placement.position + Vector3.up * height - storage.position;
                placement.rootLocal = spot.transform.parent != null ? spot.transform.parent.InverseTransformPoint(spot.transform.position + delta) : spot.transform.position + delta;
                placement.removalLocal = removal.parent.InverseTransformPoint(removal.position - delta);
                placement.storageLocal = storage.localPosition;
                placement.prefab = prefabPath; placement.prefabGuid = AssetDatabase.AssetPathToGUID(placement.prefab);
                placement.prefabRoot = (long)GlobalObjectId.GetGlobalObjectIdSlow(prefab.transform).targetObjectId;
                placement.prefabObject = (long)GlobalObjectId.GetGlobalObjectIdSlow(prefab).targetObjectId;
                placement.notes = prefabPath == PropPath(false, true) ? "Utility locker for restricted footprint" : office ? "Office storage cabinet" : "Closed military supply crate";
                placements.Add(placement);
                // Include new footprints in subsequent spacing checks.
                colliders = colliders.Concat(new Collider[] { probe }).ToArray();
            }
            if (verify && (path.Contains("PERFORMANCE REVIEW PANIC") || path.Contains("ALVEOLI ABYSS") || path.Contains("VOCAL CORD VORTEX")))
                RenderReview(scene, spots, path);
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }
    static void RenderReview(UnityEngine.SceneManagement.Scene scene, BodyHidingSpot[] spots, string path)
    {
        var chosen = path.Contains("VOCAL") ? spots.First(s => s.name.EndsWith("05")) : spots.First();
        var box = chosen.Concealer.GetComponent<BoxCollider>();
        var camera = new GameObject("Disposable container review camera").AddComponent<Camera>();
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camera.gameObject, scene);
        camera.scene = scene; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.15f,.18f,.22f);
        camera.fieldOfView = 48; camera.nearClipPlane = .1f; camera.farClipPlane = 150;
        Vector3 centre = box.bounds.center;
        Vector3 forward = Vector3.ProjectOnPlane(chosen.RemovalPosition - centre, Vector3.up).normalized;
        camera.transform.position = centre + forward * 8 + Vector3.up * 5 + chosen.Concealer.right * 3;
        camera.transform.LookAt(centre);
        var fill = new GameObject("Disposable review fill light").AddComponent<Light>();
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(fill.gameObject, scene);
        fill.type = LightType.Directional; fill.intensity = 1.2f; fill.transform.rotation = camera.transform.rotation;
        var texture = new RenderTexture(1024,768,24);
        var image = new Texture2D(1024,768,TextureFormat.RGB24,false);
        var previous = RenderTexture.active;
        try
        {
            camera.targetTexture = texture; camera.Render(); RenderTexture.active = texture;
            image.ReadPixels(new Rect(0,0,1024,768),0,0); image.Apply();
            File.WriteAllBytes(Folder + "/" + Path.GetFileNameWithoutExtension(path) + "-container.png", image.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = previous; camera.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(texture); UnityEngine.Object.DestroyImmediate(image);
        }
    }
}
