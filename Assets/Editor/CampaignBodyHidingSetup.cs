using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Plans and verifies authored hiding spots without saving or replacing an open scene.
[InitializeOnLoad]
public static class CampaignBodyHidingSetup
{
    public const string Reference = "Assets/Scenes/PAPER TRAIL PROTOCOL 1.unity";
    public const string PrefabPath = "Assets/Prefabs/BodyHidingSpot.prefab";
    const string Folder = "Library/BodyHidingCampaign";
    static Queue<string> pending;
    static readonly List<ScenePlan> plans = new List<ScenePlan>();
    static readonly Vector3 Offset = new Vector3(50000, 0, 50000);
    static bool verify, verifyActiveSpotsOnly;
    static SphereCollider clearanceProbe;
    static int clearRejected, approachRejected, storageRejected;
    [Serializable] public sealed class Placement
    {
        public string cover;
        public Vector3 storage, removal, approach;
        public float yaw;
    }
    [Serializable] public sealed class NavigationRepair
    {
        public long component;
        public string asset, guid;
    }
    [Serializable] public sealed class AnchorRepair
    {
        public long transform, instance;
        public string sourceGuid;
        public Vector3 localPosition;
    }
    [Serializable] public sealed class ScenePlan
    {
        public string scene;
        public int existing, verified;
        public string notes;
        public List<NavigationRepair> navigation = new List<NavigationRepair>();
        public List<AnchorRepair> anchors = new List<AnchorRepair>();
        public List<Placement> placements = new List<Placement>();
    }
    sealed class Candidate
    {
        public string cover;
        public Vector3 storage, removal, approach;
    }
    static CampaignBodyHidingSetup() { EditorApplication.update += Tick; }
    public static string[] Scenes() => Directory.GetFiles("Assets/Scenes", "*.unity")
        .Where(path => !new[] {"Game_Menu", "Login_Screen", "LoadingScene", "fov", "fovStencil"}.Contains(Path.GetFileNameWithoutExtension(path)))
        .Concat(new[] {"Assets/ZDomain/Scenes/VEILED SURGE 1.unity"}).OrderBy(path => path).ToArray();
    static void Tick()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (File.Exists("Library/BodyHiding-Plan.request") || File.Exists("Library/BodyHiding-Verify.request"))
        {
            verify = File.Exists("Library/BodyHiding-Verify.request");
            bool resume = !verify && File.ReadAllText("Library/BodyHiding-Plan.request").Trim() == "resume";
            File.Delete("Library/BodyHiding-Plan.request"); File.Delete("Library/BodyHiding-Verify.request");
            Directory.CreateDirectory(Folder); File.Delete(Folder + "/error.txt");
            File.Delete(Folder + (verify ? "/verify.done" : "/plan.done"));
            plans.Clear();
            if (resume && File.Exists(Folder + "/placements.json")) plans.AddRange(JsonUtility.FromJson<PlanFile>(File.ReadAllText(Folder + "/placements.json")).scenes);
            pending = new Queue<string>(Scenes().Where(path => plans.All(plan => plan.scene != path)));
            if (!verify && AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null) CreatePrefab();
        }
        if (pending == null) return;
        try
        {
            plans.Add(Inspect(pending.Dequeue()));
            File.WriteAllText(Folder + (verify ? "/verification.json" : "/placements.json"), JsonUtility.ToJson(new PlanFile {scenes = plans.ToArray()}, true));
            if (pending.Count == 0)
            {
                pending = null;
                File.WriteAllText(Folder + (verify ? "/verify.done" : "/plan.done"), DateTime.UtcNow.ToString("O") + "\n" +
                    (verify ? "PASS: " + plans.Sum(p => p.verified) + " authored hiding spots across " + plans.Count + " scenes.\n" : "Placement plan ready.\n"));
            }
        }
        catch (Exception error) { pending = null; File.WriteAllText(Folder + "/error.txt", error.ToString()); Debug.LogException(error); }
    }
    [Serializable] public sealed class PlanFile { public ScenePlan[] scenes; }
    static void Require(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
    static void CreatePrefab()
    {
        var scene = EditorSceneManager.OpenPreviewScene(Reference);
        try
        {
            var template = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<BodyHidingSpot>(true)).First(spot => spot.name == "BodyHide");
            var root = new GameObject("BodyHide"); SceneManager.MoveGameObjectToScene(root, scene);
            var spot = root.AddComponent<BodyHidingSpot>();
            var storage = new GameObject("Storage Anchor").transform; storage.SetParent(root.transform, false);
            var removal = new GameObject("Removal Anchor").transform; removal.SetParent(root.transform, false); removal.localPosition = Vector3.back * 2;
            var settings = new SerializedObject(spot);
            settings.FindProperty("storageAnchor").objectReferenceValue = storage;
            settings.FindProperty("removalAnchor").objectReferenceValue = removal;
            settings.ApplyModifiedPropertiesWithoutUndo();
            var trigger = root.AddComponent<BoxCollider>(); trigger.isTrigger = true; trigger.center = Vector3.up * 1.5f; trigger.size = new Vector3(3, 3, 3);
            var source = template.transform.Find("BodyHideAura"); Require(source != null, "Reference aura is missing.");
            var aura = (GameObject)PrefabUtility.InstantiatePrefab(PrefabUtility.GetCorrespondingObjectFromSource(source.gameObject), root.transform);
            PrefabUtility.SetPropertyModifications(aura, PrefabUtility.GetPropertyModifications(source.gameObject));
            aura.name = "BodyHideAura";
            aura.transform.localPosition = source.position - template.transform.position;
            aura.transform.localRotation = source.rotation;
            aura.transform.localScale = source.lossyScale;
            aura.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }
    // Read-only verification of one explicitly selected mission; never queues other scenes.
    public static ScenePlan VerifyAuthoredScene(string path, bool activeSpotsOnly=false)
    {
        Directory.CreateDirectory(Folder);bool previous=verify, previousActive=verifyActiveSpotsOnly;verify=true;verifyActiveSpotsOnly=activeSpotsOnly;
        try{return Inspect(path);}finally{verify=previous;verifyActiveSpotsOnly=previousActive;}
    }
    static ScenePlan Inspect(string path)
    {
        var scene = EditorSceneManager.OpenPreviewScene(path);
        var instances = new List<NavMeshDataInstance>();
        try
        {
            var components = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Component>(true)).ToArray();
            var probeObject = new GameObject("Disposable clearance probe"); SceneManager.MoveGameObjectToScene(probeObject, scene);
            clearanceProbe = probeObject.AddComponent<SphereCollider>(); clearanceProbe.radius = .5f; clearanceProbe.isTrigger = true;
            var surfaces = components.OfType<NavMeshSurface>().Where(s => s.isActiveAndEnabled).ToArray();
            var plan = new ScenePlan {scene = path};
            foreach (var surface in surfaces)
            {
                surface.RemoveData();
                if (surface.navMeshData == null)
                {
                    Require(!verify, path + ": Missing navigation on " + surface.name);
                    string folder = "Assets/Scenes/BodyHidingNavigation";
                    if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/Scenes", "BodyHidingNavigation");
                    long id = (long)GlobalObjectId.GetGlobalObjectIdSlow(surface).targetObjectId;
                    Require(id != 0, "Cannot identify the authored navigation surface in " + path);
                    string asset = folder + "/" + Path.GetFileNameWithoutExtension(path) + "-" + id + ".asset";
                    var baked = AssetDatabase.LoadAssetAtPath<NavMeshData>(asset);
                    // Each repaired surface owns its environment hierarchy, avoiding overlapping full-scene bakes.
                    surface.collectObjects = CollectObjects.Children;
                    surface.BuildNavMesh(); var generated = surface.navMeshData;
                    Require(generated != null, "Cannot restore navigation for " + path);
                    if (baked == null) { baked = generated; AssetDatabase.CreateAsset(baked, asset); }
                    else { EditorUtility.CopySerialized(generated, baked); Object.DestroyImmediate(generated); EditorUtility.SetDirty(baked); }
                    AssetDatabase.SaveAssetIfDirty(baked);
                    surface.navMeshData = baked;
                    plan.navigation.Add(new NavigationRepair {component = id, asset = asset, guid = AssetDatabase.AssetPathToGUID(asset)});
                }
                instances.Add(NavMesh.AddNavMeshData(surface.navMeshData, surface.transform.position + Offset, surface.transform.rotation));
            }
            Require(surfaces.Length > 0, path + ": No active navigation surface.");
            var player = components.OfType<PlayerScript>().First();
            var agent = player.GetComponent<NavMeshAgent>();
            var filter = new NavMeshQueryFilter {agentTypeID = agent.agentTypeID, areaMask = agent.areaMask};
            // Missions enable guards when play starts; their authored areas still need hiding coverage.
            var guards = components.OfType<NPCController>().ToArray();
            var actors = guards.Select(g => g.transform.position)
                .Concat(guards.SelectMany(g => g.waypoints ?? Array.Empty<Waypoint>()).Where(w => w != null).Select(w => w.transform.position))
                .Prepend(player.transform.position).ToArray();
            var colliders = components.OfType<Collider>().Where(c => c.enabled && !c.isTrigger && c.gameObject.activeInHierarchy &&
                c.GetComponentInParent<PlayerScript>() == null && c.GetComponentInParent<NPCController>() == null && c.GetComponentInParent<TriggerEvent>() == null).ToArray();
            Physics.SyncTransforms();
            var spots = components.OfType<BodyHidingSpot>().Where(s=>!verifyActiveSpotsOnly||s.isActiveAndEnabled).ToArray(); plan.existing = spots.Length;
            float rootHeight = guards.Select(g => g.GetComponent<NavMeshAgent>()).Where(a => a != null).Select(a => a.baseOffset * Mathf.Abs(a.transform.lossyScale.y)).DefaultIfEmpty(.288f).Average();
            File.WriteAllText(Folder + "/navigation-diagnostic.txt", path + "\nActors on NavMesh: " + actors.Count(a => Sample(a, 3, filter, out _)) + "/" + actors.Length + "\n" +
                string.Join("\n", spots.Select(s => s.name + " removal=" + s.RemovalPosition + " floor=" + (Sample(s.RemovalPosition - Vector3.up * rootHeight, 10, filter, out var floor) ? floor.ToString() : "NONE"))));
            foreach (var spot in spots)
            {
                Require(spot.isActiveAndEnabled && spot.HasPlacement, path + ": Invalid anchors on " + spot.name);
                Require(spot.transform.Find("BodyHideAura") != null && spot.GetComponentsInChildren<ParticleSystem>(true).Length > 0, path + ": Missing child particles on " + spot.name);
                bool onMesh = Sample(spot.RemovalPosition - Vector3.up * rootHeight, .75f, filter, out var removal);
                if (!onMesh || !Approach(removal, actors, colliders, filter, out _))
                {
                    Require(!verify, path + ": No clear reachable interaction approach for " + spot.name);
                    var settings = new SerializedObject(spot);
                    var anchor = (Transform)settings.FindProperty("removalAnchor").objectReferenceValue;
                    Vector3 original = anchor.position; bool repaired = false;
                    for (int radius = 1; radius <= 6 && !repaired; radius++)
                    for (int angle = 0; angle < 16 && !repaired; angle++)
                    {
                        var test = original + Quaternion.Euler(0, angle * 22.5f, 0) * Vector3.forward * radius;
                        if (!Sample(test, .75f, filter, out var floor) || !ClearStanding(floor, colliders) || !Approach(floor, actors, colliders, filter, out _)) continue;
                        anchor.position = floor + Vector3.up * (onMesh ? original.y - removal.y : rootHeight);
                        long id = (long)GlobalObjectId.GetGlobalObjectIdSlow(anchor).targetObjectId;
                        Require(id != 0, "Cannot identify the authored removal anchor in " + path);
                        plan.anchors.Add(AnchorChange(anchor));
                        repaired = true;
                    }
                    // A few old markers sit underneath non-walkable buildings. Move the entire
                    // authored spot to the nearest usable ground so its aura and anchors stay together.
                    for (int radius = 7; radius <= 60 && !repaired && spot.Concealer == null; radius++)
                    for (int angle = 0; angle < 24 && !repaired; angle++)
                    {
                        var test = original + Quaternion.Euler(0, angle * 15, 0) * Vector3.forward * radius;
                        if (!Sample(test, 2, filter, out var floor) || !ClearStanding(floor, colliders) ||
                            !Approach(floor, actors, colliders, filter, out _) || spots.Any(other => other != spot && HorizontalDistance(other.RemovalPosition, floor) < 5)) continue;
                        var destination = floor + Vector3.up * rootHeight;
                        var delta = destination - original;
                        var storage = (Transform)settings.FindProperty("storageAnchor").objectReferenceValue;
                        if (!Sample(storage.position + delta - Vector3.up * rootHeight, .75f, filter, out _)) continue;
                        spot.transform.position += delta;
                        long id = (long)GlobalObjectId.GetGlobalObjectIdSlow(spot.transform).targetObjectId;
                        Require(id != 0, "Cannot identify the obstructed hiding spot in " + path);
                        plan.anchors.Add(AnchorChange(spot.transform));
                        repaired = true;
                    }
                    Require(repaired, path + ": Unable to repair the blocked removal anchor for " + spot.name);
                }
                plan.verified++;
            }
            if (verify) { Require(spots.Length > 0, path + ": No authored hiding spots."); return plan; }
            if (spots.Length > 0) return plan;
            var covers = components.OfType<MeshRenderer>().Where(r => r.enabled && r.gameObject.activeInHierarchy && r.GetComponentInParent<NPCController>() == null && r.GetComponentInParent<PlayerScript>() == null &&
                !r.name.Contains("FirstAid") && System.Text.RegularExpressions.Regex.IsMatch(r.name, "(?i)(crate|box|rock|boulder|cabinet|shelf|dumpster|container|barrel|desk|hedge|bush|tree)") &&
                r.bounds.size.y > .6f && r.bounds.size.y < 10 && Mathf.Max(r.bounds.size.x, r.bounds.size.z) > 1 && Mathf.Max(r.bounds.size.x, r.bounds.size.z) < 18).ToArray();
            var candidates = new List<Candidate>();
            clearRejected = approachRejected = storageRejected = 0;
            foreach (var cover in covers)
            {
                var bounds = cover.bounds;
                foreach (var direction in new[] {Vector3.forward, Vector3.back, Vector3.left, Vector3.right})
                {
                    var point = bounds.center + Vector3.Scale(bounds.extents + Vector3.one * 1.05f, direction);
                    point.y = actors.OrderBy(a => HorizontalDistance(a, point)).First().y;
                    if (actors.Min(a => HorizontalDistance(a, point)) > 32 || !Sample(point, 4, filter, out var removal)) continue;
                    AddCandidate(candidates, cover.name, removal, -direction, rootHeight, actors, colliders, filter);
                }
            }
            // Natural alcoves and wall edges cover maps without standalone container props.
            foreach (var actor in actors)
            for (int i = 0; i < 16; i++)
            {
                var direction = Quaternion.Euler(0, i * 22.5f, 0) * Vector3.forward;
                if (!Sample(actor + direction * 10, 4, filter, out var point) || !NavMesh.FindClosestEdge(point + Offset, out var edge, filter) || edge.distance > 12) continue;
                var edgePoint = edge.position - Offset;
                var inward = Vector3.ProjectOnPlane(point - edgePoint, Vector3.up).normalized;
                if (inward.sqrMagnitude < .5f) continue;
                if (Sample(edgePoint + inward * 1.2f, .5f, filter, out var removal))
                    AddCandidate(candidates, "Sheltered map edge", removal, -inward, rootHeight, actors, colliders, filter);
            }
            int count = Mathf.Clamp(Mathf.CeilToInt(guards.Length / 3f), 5, 12);
            var remaining = new List<Vector3>(actors);
            while (plan.placements.Count < count && candidates.Count > 0)
            {
                var best = candidates.OrderByDescending(c => remaining.Sum(a => Mathf.Max(0, 32 - HorizontalDistance(a, c.removal))) +
                    (c.cover != "Sheltered map edge" ? 12 : 0)).First();
                var direction = (best.storage - best.removal).normalized;
                plan.placements.Add(new Placement {cover = best.cover, storage = best.storage, removal = best.removal, approach = best.approach, yaw = Quaternion.LookRotation(direction).eulerAngles.y});
                remaining.RemoveAll(a => HorizontalDistance(a, best.removal) < 24);
                candidates.RemoveAll(c => HorizontalDistance(c.removal, best.removal) < 12);
            }
            plan.notes = "Candidates rejected: clearance=" + clearRejected + ", approach=" + approachRejected + ", storage=" + storageRejected;
            return plan;
        }
        finally { foreach (var instance in instances) instance.Remove(); EditorSceneManager.ClosePreviewScene(scene); }
    }
    static float HorizontalDistance(Vector3 a, Vector3 b) => Vector3.ProjectOnPlane(a - b, Vector3.up).magnitude;
    static bool Sample(Vector3 point, float range, NavMeshQueryFilter filter, out Vector3 floor)
    {
        bool valid = NavMesh.SamplePosition(point + Offset, out var hit, range, filter); floor = hit.position - Offset; return valid;
    }
    static bool ClearLine(Vector3 a, Vector3 b, Collider[] colliders)
    {
        var delta = b - a; var ray = new Ray(a, delta.normalized);
        return !colliders.Any(c => c.bounds.IntersectRay(ray, out float enter) && enter <= delta.magnitude && c.Raycast(ray, out _, delta.magnitude));
    }
    static bool ClearStanding(Vector3 floor, Collider[] colliders)
    {
        // Clearance at the waist and carried-body shoulder, beyond NavMesh's smaller agent radius.
        foreach (var height in new[] {.8f, 1.6f, 2.5f})
        {
            var center = floor + Vector3.up * height;
            foreach (var collider in colliders)
            {
                if (collider.bounds.SqrDistance(center) > .36f) continue;
                if (Physics.ComputePenetration(clearanceProbe, center, Quaternion.identity, collider,
                    collider.transform.position, collider.transform.rotation, out _, out float depth) && depth > .01f) return false;
            }
        }
        return true;
    }
    static AnchorRepair AnchorChange(Transform anchor)
    {
        var source = PrefabUtility.GetCorrespondingObjectFromSource(anchor);
        var repair = new AnchorRepair { localPosition = anchor.localPosition,
            instance = (long)GlobalObjectId.GetGlobalObjectIdSlow(anchor).targetPrefabId };
        if (source != null) AssetDatabase.TryGetGUIDAndLocalFileIdentifier(source, out repair.sourceGuid, out repair.transform);
        else repair.transform = (long)GlobalObjectId.GetGlobalObjectIdSlow(anchor).targetObjectId;
        return repair;
    }
    static bool Approach(Vector3 removal, Vector3[] actors, Collider[] colliders, NavMeshQueryFilter filter, out Vector3 approach)
    {
        for (int i = 0; i < 12; i++)
        {
            var candidate = removal + Quaternion.Euler(0, i * 30, 0) * Vector3.forward * 1.1f;
            if (!Sample(candidate, .25f, filter, out var floor) || Mathf.Abs(floor.y - removal.y) > .3f || !ClearStanding(floor, colliders) ||
                NavMesh.Raycast(floor + Offset, removal + Offset, out _, filter) || !ClearLine(floor + Vector3.up, removal + Vector3.up, colliders)) continue;
            foreach (var actor in actors.OrderBy(a => HorizontalDistance(a, removal)).Take(5))
            {
                if (!Sample(actor, 3, filter, out var origin)) continue;
                var path = new NavMeshPath();
                if (NavMesh.CalculatePath(origin + Offset, floor + Offset, filter, path) && path.status == NavMeshPathStatus.PathComplete)
                { approach = floor; return true; }
            }
        }
        approach = default; return false;
    }
    static void AddCandidate(List<Candidate> candidates, string cover, Vector3 removal, Vector3 towardsCover, float rootHeight, Vector3[] actors, Collider[] colliders, NavMeshQueryFilter filter)
    {
        if (!ClearStanding(removal, colliders)) { clearRejected++; return; }
        if (!Approach(removal, actors, colliders, filter, out var approach)) { approachRejected++; return; }
        var wanted = removal + towardsCover * 1.8f;
        // Keep the stored corpse on this floor, beside the cover rather than below the map.
        if (!Sample(wanted, 1.5f, filter, out var storage) || Mathf.Abs(storage.y - removal.y) > .35f || HorizontalDistance(storage, removal) < .6f) { storageRejected++; return; }
        candidates.Add(new Candidate {cover = cover, storage = storage + Vector3.up * rootHeight, removal = removal + Vector3.up * rootHeight, approach = approach});
    }
}
