using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LtAhmed.Missions;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

public static partial class WindpipeReconstruction
{
    const string ReliefRoot = "Rolling playable ground / graded access lanes";
    const string ObservationCover = "Observation pockets / screened flanks and open meeting sightlines";
    // Resolve shared stance constants after the partial class has finished static initialization.
    static SightProbe[] observationSightProbes => new[] {
        new SightProbe("Western front barricade", WestObserve, new Vector3(3,0,-2), new Vector3(12,0,-2)),
        new SightProbe("Eastern front barricade", EastObserve, new Vector3(3,0,-2), new Vector3(12,0,-2)),
        new SightProbe("Western separate courier screen", WestConfirm, new Vector3(3,0,-2), new Vector3(12,0,-2)),
        new SightProbe("Eastern separate courier screen", EastConfirm, new Vector3(3,0,-2), new Vector3(12,0,-2)),
        new SightProbe("Western observation stance", new Vector3(-23,0,20), new Vector3(-14,0,20), new Vector3(-14,0,15)),
        new SightProbe("Eastern observation north screen", new Vector3(25,0,8), new Vector3(25,0,17), new Vector3(31,0,17)),
        new SightProbe("Eastern observation south screen", new Vector3(25,0,8), new Vector3(25,0,0), new Vector3(19,0,0))
    };
    public static void CaptureAccessGameplay(string name) => RuntimeCapture("../area-readability/" + name);
    static IEnumerator ExercisePassingObservationGuards(PlayerScript player,NPCController guard,FieldOfView fov,NavMeshAgent agent)
    {
        foreach(var lane in new[]{new[]{WestObserve,new Vector3(-14,0,16),new Vector3(-14,0,24)},new[]{EastObserve,new Vector3(32.5f,0,9),new Vector3(32.5f,0,13)}})
        {
            Warp(player,lane[0]);Require(agent.Warp(Floor(lane[1])),"Passing guard starts on navigation");agent.isStopped=false;agent.updateRotation=false;var endpoint=Floor(lane[2]);Require(agent.SetDestination(endpoint),"Passing guard accepts exterior route");int before=guard.PlayerDetectionCount;float end=Time.time+15;bool captured=false;float travelled=0;var previous=guard.transform.position;
            while(Time.time<end&&(agent.pathPending||Vector3.Distance(guard.transform.position,endpoint)>.6f))
            {
                travelled+=Vector3.Distance(previous,guard.transform.position);previous=guard.transform.position;guard.transform.rotation=Quaternion.LookRotation(player.transform.position-guard.transform.position);Physics.SyncTransforms();fov.SendMessage("FindPlayer",SendMessageOptions.RequireReceiver);fov.SendMessage("DrawFieldOfView",SendMessageOptions.RequireReceiver);
                Require(guard.PlayerDetectionCount==before,"A passing guard must not see through the observation screen");
                if(!captured&&travelled>1){captured=true;RuntimeCapture(lane[0].x<0?"access-pass/gameplay-west-passing-guard":"access-pass/gameplay-east-passing-guard");}
                yield return null;
            }
            agent.isStopped=true;agent.ResetPath();agent.updateRotation=true;
            Check(Time.time<end&&travelled>2&&guard.PlayerDetectionCount==before,"Moving guard crosses outside the "+(lane[0].x<0?"western":"eastern")+" observation pocket while looking toward the concealed player");
        }
    }
    static void ValidateAccessPass()
    {
        if (!HasRelief) return;
        Physics.SyncTransforms();
        File.WriteAllText(Evidence+"/access-pass/observation-cover.txt",string.Join("\n",All<BoxCollider>().Where(c=>Hierarchy(c.transform).Contains("Identification / low forward barricades")).Select(c=>Hierarchy(c.transform)+" enabled="+c.enabled+" active="+c.gameObject.activeInHierarchy+" layer="+c.gameObject.layer+" bounds="+c.bounds))+"\n"+string.Join("\n",observationSightProbes.Take(2).Select(p=>p.name+" from="+(Floor(p.watcher)+Vector3.up*1.6f)+" to="+(Floor(p.hidden)+Vector3.up*1.6f))));
        var ground = All<Transform>().Single(t => t.name == ReliefRoot).GetComponent<MeshCollider>();
        Check(ground.enabled && ground.sharedMesh.vertexCount > 10000, "Rolling terrain is real connected collision geometry");
        foreach (var point in new[] { new Vector3(-23,0,34), new Vector3(-23,0,8), new Vector3(23,0,28), new Vector3(28,0,18) })
        {
            var p = Floor(point); Check(p.y > .3f && Route(Insertion, p) > 0, "Player can traverse raised ground at " + point + " / height " + p.y.ToString("F2"));
        }
        foreach (var point in new[] { new Vector3(-23,0,32), new Vector3(-28,0,21), new Vector3(-20.5f,0,8), new Vector3(27,0,24), new Vector3(19,0,16), WestObserve, EastObserve })
        {
            var p = Floor(point); Check(!Physics.CheckCapsule(p + Vector3.up * 1.3f, p + Vector3.up * 1.8f, 1.25f, 1, QueryTriggerInteraction.Ignore), "At least 2.5m of physical passage clearance at " + point);
        }
        foreach (var probe in observationSightProbes)
        {
            Check(Physics.Linecast(Floor(probe.watcher) + Vector3.up * 1.6f, Floor(probe.hidden) + Vector3.up * 1.6f, 1, QueryTriggerInteraction.Ignore), "Opaque observation screen blocks passing patrol from " + probe.name);
            Check(!Physics.Linecast(Floor(probe.watcher) + Vector3.up * 1.6f, Floor(probe.exposed) + Vector3.up * 1.6f, 1, QueryTriggerInteraction.Ignore), "Leaving the observation screen restores exposure at " + probe.name);
        }
    }
    static float GroundElevation(float x, float z)
    {
        float Hill(float px, float pz, float rx, float rz, float height)
        {
            float r = Mathf.Sqrt(Mathf.Pow((x - px) / rx, 2) + Mathf.Pow((z - pz) / rz, 2));
            return height * Mathf.Pow(Mathf.Clamp01(1 - r * r), 2);
        }
        float h = Hill(-23, 34, 12, 11, 1.7f) + Hill(-23, 7, 11, 13, 1.5f) + Hill(23, 28, 13, 14, 2.1f) + Hill(28, 15, 12, 11, 1.5f) + Hill(44, 39, 13, 11, 2.8f);
        float pad = Mathf.SmoothStep(0, 1, Mathf.Min(55 - Mathf.Abs(x), 47 - Mathf.Abs(z)) / 5);
        foreach (var p in new[] { Insertion, WestObserve, EastObserve, new Vector3(3, 0, 1), new Vector3(4, 0, -5), new Vector3(0, 0, 48) })
            pad = Mathf.Min(pad, Mathf.SmoothStep(0, 1, (Vector2.Distance(new Vector2(x, z), new Vector2(p.x, p.z)) - 4) / 5));
        // Existing building and industrial foundations stay at their authored level.
        foreach (var r in new[] { new Vector4(-42, 4, 14.5f, 15), new Vector4(-44, 33, 11, 10), new Vector4(41, -9, 14, 13), new Vector4(43, -32, 12, 11), new Vector4(45, 27, 8, 8) })
        {
            float dx = Mathf.Max(0, Mathf.Abs(x - r.x) - r.z), dz = Mathf.Max(0, Mathf.Abs(z - r.y) - r.w);
            pad = Mathf.Min(pad, Mathf.SmoothStep(0, 1, Mathf.Sqrt(dx * dx + dz * dz) / 5));
        }
        pad = Mathf.Min(pad, Mathf.SmoothStep(0, 1, (z + 19) / 6));
        return h * pad;
    }
    static bool HasRelief => All<Transform>().Any(t => t.name == ReliefRoot);
    public static void RefineAccess()
    {
        Open(); world = All<Transform>().Single(t => t.name == World); solid = world.Cast<Transform>().Single(t => t.name == "Navigation / collision and purposeful cover"); dressing = world.Cast<Transform>().Single(t => t.name == "Dressing / noncolliding terrain and debris");
        Directory.CreateDirectory(CampaignReadabilityAuthoring.Evidence);
        var flow = All<MissionFlowController>().Single(); string graph = EditorJsonUtility.ToJson(flow);
        string timeline = AssetDatabase.GetAssetDependencyHash(AssetDatabase.GetAssetPath(flow.manager.missionCinematic.opening.playableAsset)).ToString();
        Require(!HasRelief, "Access pass already authored; do not apply placement offsets twice.");
        Directory.CreateDirectory(Evidence + "/access-pass");
        Capture("access-pass/before-overhead", new Vector3(55, 105, 165), new Vector3(0, 2, -8), true, 52);
        Capture("access-pass/before-west", new Vector3(-4, 25, 49), new Vector3(-23, 1, 22));
        Capture("access-pass/before-east", new Vector3(51, 23, 36), new Vector3(26, 1, 15));

        // The old rotated colliders had been sized from world AABBs and rotated
        // again. Tight local mesh bounds remove their invisible overhangs.
        int tightened = 0;
        foreach (var box in solid.GetComponentsInChildren<BoxCollider>().Where(c => c.enabled && !c.isTrigger && PrefabUtility.IsAnyPrefabInstanceRoot(c.gameObject)))
        {
            bool found = false; var bounds = new Bounds();
            foreach (var mesh in box.GetComponentsInChildren<MeshFilter>())
            {
                if (mesh.sharedMesh == null) continue;
                var b = mesh.sharedMesh.bounds; var matrix = box.transform.worldToLocalMatrix * mesh.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var p = matrix.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)));
                    if (!found) { bounds = new Bounds(p, Vector3.zero); found = true; } else bounds.Encapsulate(p);
                }
            }
            if (found) { box.center = bounds.center; box.size = bounds.size; tightened++; }
        }
        var oldCover = All<Transform>().Single(t => t.name == StealthCover);
        void MoveWall(string name, Vector3 point)
        {
            var t = oldCover.Cast<Transform>().Single(c => c.name == name); var b = Bounds(t.gameObject); t.position += point + Vector3.up * b.extents.y - b.center;
        }
        MoveWall("West / staggered inner screen", new Vector3(-31, 0, 32));
        MoveWall("West / observation back wall", new Vector3(-22, 0, 25.5f));
        MoveWall("West / last screened crossing", new Vector3(-15.5f, 0, -5));
        MoveWall("East / loading lane screen", new Vector3(33, 0, 22));
        MoveWall("East / observation side wall", new Vector3(30.5f, 0, 9));
        var oldReturn = oldCover.Cast<Transform>().Single(c => c.name == "East / observation return"); Object.DestroyImmediate(oldReturn.gameObject);
        var returnWall = Fit("SM_Prop_BaseWall_01", oldCover, new Vector3(25.5f, 1.4f, 3), new Vector3(12, 2.8f, 1.2f)); returnWall.name = "East / observation return";
        // Consolidate crossing cargo against cover rather than across the lanes.
        var islands = solid.Cast<Transform>().Single(t => t.name == "Distributed cover / cargo islands");
        foreach (var t in islands.Cast<Transform>().ToArray())
        {
            var b = Bounds(t.gameObject); Vector3 delta = Vector3.zero;
            if (b.center.x > -29 && b.center.x < -20 && b.center.z > 21 && b.center.z < 29) delta = new Vector3(9, 0, 1);
            else if (b.center.x > -23 && b.center.x < -14 && b.center.z > -11 && b.center.z < -1) delta = new Vector3(-6, 0, -2);
            else if (b.center.x > 16 && b.center.x < 25 && b.center.z > 15 && b.center.z < 24) delta = new Vector3(-6, 0, 0);
            if (delta == Vector3.zero) continue;
            foreach (var proxy in dressing.GetComponentsInChildren<Transform>().Where(p => PrefabUtility.IsAnyPrefabInstanceRoot(p.gameObject) && p.parent.name == "Dispatch / maintenance / loading / ruined-office clusters").ToArray())
                if (b.Contains(Bounds(proxy.gameObject).center)) proxy.position += delta;
            t.position += delta;
        }
        // Shift the west rock shoulder off the walking corridor.
        foreach (var t in oldCover.Cast<Transform>().Where(t => t.name.StartsWith("SM_Env_Rock_03"))) if (t.position.x < -28) t.position += Vector3.left * 4;
        var pocket = Group(ObservationCover, solid); var noTop = pocket.gameObject.AddComponent<Unity.AI.Navigation.NavMeshModifier>(); noTop.overrideArea = true; noTop.area = NavMesh.GetAreaFromName("Not Walkable");
        void Screen(string name, Vector3 p, Vector3 size, float yaw = 0) { var go = Fit("SM_Prop_BaseWall_01", pocket, p + Vector3.up * size.y / 2, size, yaw); go.name = name; }
        Screen("West / opaque east flank", new Vector3(-18.5f, 0, 20.8f), new Vector3(.7f, 3.4f, 7), 90);
        Screen("East / opaque north back", new Vector3(25.5f, 0, 12.4f), new Vector3(8.8f, 3.4f, .7f));
        // Cargo edges make the viewing positions read as sheltered work recesses.
        foreach (var p in new[] { new Vector3(-25.8f, 0, 23), new Vector3(28.5f, 0, 10.7f) })
            Fit("SM_Prop_Crate_Wood_01", pocket, p + Vector3.up * .75f, new Vector3(1.6f, 1.5f, 1.8f));

        var plants = All<Transform>().Single(t => t.name == StealthPlanting);
        foreach (var tree in plants.GetComponentsInChildren<Transform>().Where(t => PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject) && Bounds(t.gameObject).size.y > 1).ToArray())
        {
            var b = Bounds(tree.gameObject); Vector3 nearest = Vector3.zero; float distance = float.PositiveInfinity;
            foreach (var route in new[] { westernStealthPath, easternStealthPath }) for (int i = 1; i < route.Length; i++)
            {
                var a = route[i - 1]; var d = route[i] - a; var p = a + d * Mathf.Clamp01(Vector3.Dot(new Vector3(b.center.x, 0, b.center.z) - a, d) / d.sqrMagnitude); float n = Vector3.Distance(p, new Vector3(b.center.x, 0, b.center.z));
                if (n < distance) { distance = n; nearest = p; }
            }
            float clearance = 2.6f + Mathf.Min(1.8f, Mathf.Max(b.extents.x, b.extents.z));
            if (distance < clearance)
            {
                var direction = new Vector3(b.center.x, 0, b.center.z) - nearest;
                if (direction.sqrMagnitude < .01f) direction = Vector3.right * Mathf.Sign(b.center.x);
                tree.position += direction.normalized * (clearance - distance);
            }
        }
        BuildPlayableRelief();
        Bake();
        foreach (var g in All<NPCController>())
        {
            // Patrols stay on the outside of the two recesses; no perception stat changes.
            foreach (var w in g.waypoints)
            {
                var p = w.transform.position;
                if (Vector2.Distance(new Vector2(p.x, p.z), new Vector2(WestObserve.x, WestObserve.z)) < 9) p.x = -14;
                if (Vector2.Distance(new Vector2(p.x, p.z), new Vector2(EastObserve.x, EastObserve.z)) < 9) p.x = 34;
                w.transform.position = Floor(new Vector3(p.x, 0, p.z));
            }
            var agent = g.GetComponent<NavMeshAgent>(); g.transform.position = g.waypoints[0].transform.position + Vector3.up * agent.baseOffset * Mathf.Abs(g.transform.lossyScale.y);
        }
        ConfigureGameplayCamera(); Physics.SyncTransforms();
        Require(EditorJsonUtility.ToJson(flow) == graph, "Access refinement preserves objective wiring");
        Require(AssetDatabase.GetAssetDependencyHash(AssetDatabase.GetAssetPath(flow.manager.missionCinematic.opening.playableAsset)).ToString() == timeline, "Opening Timeline is unchanged");
        Save();
        File.WriteAllText(CampaignReadabilityAuthoring.Evidence + "/windpipe-authoring.txt", "Base f17ae35e. Tightened " + tightened + " scene-local mesh-bounded colliders. Repositioned crossing cargo and foliage, opened passage widths, added opaque observation screens and graded collision ground. Foundations and interaction landings remain level. Native NavMesh and minimap rebuilt.\n");
        Validate(); CaptureFinal(); Capture("access-pass/after-west", new Vector3(-4, 25, 49), new Vector3(-23, 1, 22)); Capture("access-pass/after-east", new Vector3(51, 23, 36), new Vector3(26, 1, 15));
    }
    static void BuildPlayableRelief()
    {
        var root = Group(ReliefRoot, solid); root.gameObject.layer = LayerMask.NameToLayer("Clickable");
        var apron = solid.Cast<Transform>().Single(t => t.name == "Connected courtyard and perimeter approaches");
        foreach (var c in apron.GetComponentsInChildren<Collider>()) c.enabled = false;
        foreach (var r in apron.GetComponentsInChildren<Renderer>()) r.enabled = false;
        var v = new List<Vector3>(); var triangles = new List<int>();
        for (int x = -62; x < 62; x += 2) for (int z = -58; z < 58; z += 2)
        {
            int n = v.Count; Vector3 P(float px, float pz) => new Vector3(px, GroundElevation(px, pz), pz);
            v.Add(P(x, z)); v.Add(P(x, z + 2)); v.Add(P(x + 2, z)); v.Add(P(x + 2, z + 2)); triangles.AddRange(new[] { n, n + 1, n + 2, n + 2, n + 1, n + 3 });
        }
        root.gameObject.AddComponent<MeshCollider>().sharedMesh = Mesh("WindpipePlayableRelief", v, triangles);
        DrapeAccessSurfaces();
        // Keep ground-based project props seated on the rolling surface.
        foreach (var t in world.GetComponentsInChildren<Transform>().Where(t => PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject)).ToArray())
        {
            if (t.GetComponentsInChildren<Renderer>().Length == 0) continue;
            var b = Bounds(t.gameObject);
            if (b.min.y < -.5f || b.min.y > .35f || Mathf.Abs(b.center.x) > 58 || Mathf.Abs(b.center.z) > 50) continue;
            float height = GroundElevation(b.center.x, b.center.z);
            if (height > .02f) t.position += Vector3.up * height;
        }
    }
    static float GroundSurfaceHeight(float x, float z)
    {
        float gx = Mathf.Floor(x / 2) * 2, gz = Mathf.Floor(z / 2) * 2, u = (x - gx) / 2, w = (z - gz) / 2;
        float a = GroundElevation(gx, gz), b = GroundElevation(gx + 2, gz), c = GroundElevation(gx, gz + 2), d = GroundElevation(gx + 2, gz + 2);
        return u + w <= 1 ? a + (b - a) * u + (c - a) * w : d + (c - d) * (1 - u) + (b - d) * (1 - w);
    }
    static void DrapeAccessSurfaces()
    {
        // Subdivide large skins: moving only their original corners leaves the
        // visible pavement flat while the agent climbs the collision underneath.
        foreach (var filter in dressing.GetComponentsInChildren<MeshFilter>().Where(f => f.sharedMesh != null && AssetDatabase.GetAssetPath(f.sharedMesh).StartsWith(Folder + "/") && f.GetComponent<Renderer>() != null && f.GetComponent<Renderer>().bounds.max.y < .3f).ToArray())
        {
            var name = filter.sharedMesh.name.Replace("Access_", "");
            if (name.Contains("Road") || name.Contains("Valley") || name.Contains("Minimap")) continue;
            var source = AssetDatabase.LoadAssetAtPath<Mesh>(Folder + "/" + name + ".asset"); if (source == null) continue;
            var vertices = new List<Vector3>(); var indices = new List<int>();
            Vector3 Drape(Vector3 point) { var p = filter.transform.TransformPoint(point); p.y += GroundSurfaceHeight(p.x, p.z); return filter.transform.InverseTransformPoint(p); }
            if (name.StartsWith("WindpipeApron_"))
            {
                var b = source.bounds;
                for (float x = b.min.x; x < b.max.x - .1f; x += 2) for (float z = b.min.z; z < b.max.z - .1f; z += 2)
                {
                    int n = vertices.Count; vertices.Add(Drape(new Vector3(x, b.center.y, z))); vertices.Add(Drape(new Vector3(x, b.center.y, z + 2))); vertices.Add(Drape(new Vector3(x + 2, b.center.y, z))); vertices.Add(Drape(new Vector3(x + 2, b.center.y, z + 2))); indices.AddRange(new[] { n, n + 1, n + 2, n + 2, n + 1, n + 3 });
                }
            }
            else
            {
                var points = source.vertices; var tris = source.triangles;
                for (int t = 0; t < tris.Length; t += 3)
                {
                    var a = points[tris[t]]; var b = points[tris[t + 1]]; var c = points[tris[t + 2]];
                    int steps = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(Vector3.Distance(a, b), Vector3.Distance(a, c), Vector3.Distance(b, c)) / 2), 1, 24);
                    Vector3 P(int i, int j) => Drape(a + (b - a) * ((float)i / steps) + (c - a) * ((float)j / steps));
                    void Tri(Vector3 p, Vector3 q, Vector3 r) { int n = vertices.Count; vertices.Add(p); vertices.Add(q); vertices.Add(r); indices.Add(n); indices.Add(n + 1); indices.Add(n + 2); }
                    for (int i = 0; i < steps; i++) for (int j = 0; j < steps - i; j++) { Tri(P(i, j), P(i + 1, j), P(i, j + 1)); if (i + j < steps - 1) Tri(P(i + 1, j), P(i + 1, j + 1), P(i, j + 1)); }
                }
            }
            filter.sharedMesh = Mesh("Access_" + name, vertices, indices);
        }
    }
    public static void PolishAccessGround()
    {
        Open(); world = All<Transform>().Single(t => t.name == World); solid = world.Cast<Transform>().Single(t => t.name == "Navigation / collision and purposeful cover"); dressing = world.Cast<Transform>().Single(t => t.name == "Dressing / noncolliding terrain and debris");
        Require(HasRelief, "Author the access pass first");
        // Bring every already-raised skin into this one repair pass as well.
        foreach (var f in dressing.GetComponentsInChildren<MeshFilter>().Where(f => f.sharedMesh != null && f.sharedMesh.name.StartsWith("Access_")))
        {
            var original = AssetDatabase.LoadAssetAtPath<Mesh>(Folder + "/" + f.sharedMesh.name.Replace("Access_", "") + ".asset"); if (original != null) f.sharedMesh = original;
        }
        DrapeAccessSurfaces();
        var islands = solid.Cast<Transform>().Single(t => t.name == "Distributed cover / cargo islands");
        if (islands.Cast<Transform>().Any(t => Vector2.Distance(new Vector2(Bounds(t.gameObject).center.x, Bounds(t.gameObject).center.z), new Vector2(18.6f, 18)) < .1f))
        {
            foreach (var t in islands.Cast<Transform>().ToArray())
            {
                var b = Bounds(t.gameObject);
                if (b.center.x < 14 || b.center.x > 20 || b.center.z < 15 || b.center.z > 24) continue;
                foreach (var proxy in dressing.GetComponentsInChildren<Transform>().Where(p => PrefabUtility.IsAnyPrefabInstanceRoot(p.gameObject) && p.parent.name == "Dispatch / maintenance / loading / ruined-office clusters").ToArray())
                    if (b.Contains(Bounds(proxy.gameObject).center)) proxy.position += Vector3.left * 2;
                t.position += Vector3.left * 2;
            }
        }
        var barrier = islands.Cast<Transform>().FirstOrDefault(t => t.GetComponent<BoxCollider>() != null && Vector2.Distance(new Vector2(Bounds(t.gameObject).center.x, Bounds(t.gameObject).center.z), new Vector2(-24, 7)) < 1);
        if (barrier != null) barrier.position += Vector3.left * 3;
        var ground = solid.Cast<Transform>().Single(t => t.name == ReliefRoot).GetComponent<MeshCollider>(); var v = new List<Vector3>(); var tris = new List<int>();
        for (int x = -62; x < 62; x += 2) for (int z = -58; z < 58; z += 2) { int n = v.Count; v.Add(new Vector3(x, GroundElevation(x, z), z)); v.Add(new Vector3(x, GroundElevation(x, z + 2), z + 2)); v.Add(new Vector3(x + 2, GroundElevation(x + 2, z), z)); v.Add(new Vector3(x + 2, GroundElevation(x + 2, z + 2), z + 2)); tris.AddRange(new[] { n, n + 1, n + 2, n + 2, n + 1, n + 3 }); }
        ground.sharedMesh = Mesh("WindpipePlayableRelief", v, tris); Bake(); ConfigureGameplayCamera(); Save(); Validate(); CaptureFinal();
        Capture("access-pass/after-relief", new Vector3(-6, 8, 39), new Vector3(-24, .8f, 23));
    }
}
