using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LtAhmed.Missions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static partial class CampaignReadabilityAuthoring
{
    const string CueRoot = "Area cues / active objectives and extraction";
    static partial void Dispatch(string command)
    {
        if (command == "cues") BuildCues();
        else if (command == "access") WindpipeReconstruction.RefineAccess();
        else if (command == "ground-polish") WindpipeReconstruction.PolishAccessGround();
        else if (command == "cue-validate") ValidateCues();
        else if (command == "cue-playtest") BeginCuePlaytest();
        else throw new ArgumentException(command);
    }
    internal static Material CueMaterial()
    {
        Directory.CreateDirectory(Folder); AssetDatabase.Refresh();
        var path = Folder + "/ObjectiveAccent.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(mat, path); }
        mat.color = new Color(.3f, 1.4f, 1.7f); EditorUtility.SetDirty(mat); return mat;
    }
    static void BuildCues()
    {
        var material = CueMaterial();
        var integrity = new System.Text.StringBuilder("Cue authoring scope: PAPER TRAIL PROTOCOL 1, GENESIS OF BREATH, WINDPIPE SURREAL.\n");
        foreach (string path in Scenes)
        {
            EditorSceneManager.OpenScene(path);
            var flow = All<MissionFlowController>().Single();
            string graph = EditorJsonUtility.ToJson(flow);
            string collision = PhysicsSignature(), nav = NavigationSignature();
            string opening = AssetDatabase.GetAssetDependencyHash(AssetDatabase.GetAssetPath(flow.manager.missionCinematic.opening.playableAsset)).ToString();
            var previous = All<Transform>().SingleOrDefault(t => t.name == CueRoot);
            if (previous != null) Object.DestroyImmediate(previous.gameObject);
            var parent = new GameObject(CueRoot).transform; parent.SetParent(flow.transform, false);
            var anchors = new List<Transform>();
            foreach (var stage in flow.stages.Where(s => s.condition == MissionCondition.Interact || s.condition == MissionCondition.Reach))
            {
                if (stage.destination != null && !anchors.Any(t => (t.position - stage.destination.position).sqrMagnitude < .25f)) anchors.Add(stage.destination);
                foreach (var alt in stage.alternativeDestinations ?? Array.Empty<Transform>())
                    if (!anchors.Any(t => (t.position - alt.position).sqrMagnitude < .25f)) anchors.Add(alt);
            }
            foreach (var anchor in anchors)
            {
                var stages = flow.stages.Where(s => (s.destination != null && (s.destination.position - anchor.position).sqrMagnitude < .25f) ||
                    (s.alternativeDestinations ?? Array.Empty<Transform>()).Any(t => (t.position - anchor.position).sqrMagnitude < .25f)).ToArray();
                // Both Windpipe viewpoints can become the optional opposite view at runtime.
                string[] ids = stages.Select(s => s.objectiveId).ToArray();
                if (path.Contains("WINDPIPE") && stages.Any(s => s.objectiveId == "observe-exchange")) ids = ids.Concat(new[] { "second-observation" }).Distinct().ToArray();
                AddCue(parent, flow, anchor, ids, false, stages.Any(s => s.required), material);
            }
            AddCue(parent, flow, flow.extraction.transform, Array.Empty<string>(), true, true, material);
            if (EditorJsonUtility.ToJson(flow) != graph) throw new Exception("Cue authoring changed mission wiring: " + path);
            if (PhysicsSignature() != collision || NavigationSignature() != nav || AssetDatabase.GetAssetDependencyHash(AssetDatabase.GetAssetPath(flow.manager.missionCinematic.opening.playableAsset)).ToString() != opening) throw new Exception("Cues changed collision, navigation or opening: " + path);
            integrity.AppendLine("PASS: " + path + " GUID " + AssetDatabase.AssetPathToGUID(path) + "; objective graph, physics, navigation and opening Timeline unchanged by cues.");
            integrity.AppendLine(nav);
            foreach (var c in All<MissionAreaCue>()) EditorUtility.SetDirty(c);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene()); EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        }
        AssetDatabase.SaveAssets(); File.WriteAllText(Evidence + "/cue-scene-integrity.txt", integrity.ToString()); ValidateCues();
    }
    static string PhysicsSignature() => string.Join("\n", All<Collider>().OrderBy(c => PathOf(c.transform)).Select(c => PathOf(c.transform) + " " + c.enabled + " " + c.gameObject.layer + " " + c.isTrigger + " " + c.bounds));
    static string NavigationSignature() => string.Join("\n", All<Unity.AI.Navigation.NavMeshSurface>().Where(s => s.navMeshData != null).Select(s => AssetDatabase.GetAssetPath(s.navMeshData) + " " + AssetDatabase.GetAssetDependencyHash(AssetDatabase.GetAssetPath(s.navMeshData))));
    internal static void AddCue(Transform parent, MissionFlowController flow, Transform anchor, string[] ids, bool extraction, bool required, Material material)
    {
        var root = new GameObject("Cue / " + (extraction ? "ground extraction" : anchor.name)); root.transform.SetParent(parent, false); root.transform.position = anchor.position;
        var cue = root.AddComponent<MissionAreaCue>(); cue.flow = flow; cue.anchor = anchor; cue.objectiveIds = ids; cue.extractionCue = extraction;
        cue.color = extraction ? new Color(.2f, 1f, .55f) : required ? new Color(.22f, .9f, 1f) : new Color(1f, .67f, .24f);
        var visual = new GameObject("Pulsing ground accents and nearby prop rims"); visual.transform.SetParent(root.transform, false); cue.visualRoot = visual;
        float floor = anchor.position.y;
        if (NavMesh.SamplePosition(anchor.position, out var hit, 5, NavMesh.AllAreas) && Vector2.Distance(new Vector2(hit.position.x, hit.position.z), new Vector2(anchor.position.x, anchor.position.z)) < 2) floor = hit.position.y;
        var vertices = new List<Vector3>(); var triangles = new List<int>();
        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int n = vertices.Count; vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
            triangles.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
        }
        float y = floor - anchor.position.y + .09f, radius = extraction ? 2.4f : required ? 2.05f : 1.6f;
        for (int segment = 0; segment < 24; segment++)
        {
            float a = segment * Mathf.PI / 12, b = a + Mathf.PI / 17;
            Vector3 P(float angle, float r) => new Vector3(Mathf.Sin(angle) * r, y, Mathf.Cos(angle) * r);
            Quad(P(a, radius), P(a, radius + .11f), P(b, radius + .11f), P(b, radius));
        }
        var nearby = All<MeshRenderer>().Where(r => r.enabled && r.gameObject.isStatic && r.gameObject.activeInHierarchy && !r.transform.IsChildOf(parent) && r.GetComponentInParent<Canvas>() == null &&
            r.bounds.size.x < 6 && r.bounds.size.z < 6 && r.bounds.size.y > .3f && r.bounds.size.y < 4 &&
            Vector3.Distance(r.bounds.ClosestPoint(anchor.position + Vector3.up), anchor.position + Vector3.up) < 3.8f).OrderBy(r => (r.bounds.center - anchor.position).sqrMagnitude).Take(3).ToArray();
        foreach (var prop in nearby)
        {
            var b = prop.bounds;
            foreach (float x in new[] { b.min.x - .05f, b.max.x + .05f })
            foreach (float z in new[] { b.min.z - .05f, b.max.z + .05f })
            {
                var p = new Vector3(x, Mathf.Max(floor + .12f, b.max.y - Mathf.Min(.65f, b.size.y)) + .04f, z) - anchor.position;
                float h = Mathf.Min(.65f, b.size.y), inward = x < b.center.x ? 1 : -1;
                Quad(p, p + Vector3.right * .045f, p + new Vector3(.045f, h, 0), p + Vector3.up * h);
                Quad(p, p + Vector3.right * inward * .5f, p + new Vector3(inward * .5f, .045f, 0), p + Vector3.up * .045f);
            }
        }
        var mesh = new Mesh { name = "Objective ground ring and local prop accents" }; mesh.SetVertices(vertices); mesh.SetTriangles(triangles, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
        string meshPath = Folder + "/" + System.IO.Path.GetFileNameWithoutExtension(SceneManager.GetActiveScene().path).Replace(' ', '_') + "_" + (extraction ? "exit" : string.Join("-", ids)) + "_" + Mathf.RoundToInt(anchor.position.x) + ".asset";
        var saved = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
        if (saved == null) { saved = mesh; AssetDatabase.CreateAsset(saved, meshPath); } else { EditorUtility.CopySerialized(mesh, saved); Object.DestroyImmediate(mesh); EditorUtility.SetDirty(saved); }
        visual.AddComponent<MeshFilter>().sharedMesh = saved;
        var renderer = visual.AddComponent<MeshRenderer>(); renderer.sharedMaterial = material; renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
        var block = new MaterialPropertyBlock(); block.SetColor("_BaseColor", cue.color * 1.5f); renderer.SetPropertyBlock(block); cue.accents = new Renderer[] { renderer };
        var lightRoot = new GameObject("Localized objective glow"); lightRoot.transform.SetParent(visual.transform, false); lightRoot.transform.localPosition = new Vector3(0, y + 1.1f, 0);
        var light = lightRoot.AddComponent<Light>(); light.type = LightType.Point; light.color = cue.color; light.range = 5.5f; light.intensity = 7; light.shadows = LightShadows.None; cue.localLight = light;
        var beacon = new GameObject("Objective beacon / above foreground cover"); beacon.transform.SetParent(visual.transform, false); beacon.transform.localPosition = new Vector3(0, floor - anchor.position.y + (SceneManager.GetActiveScene().path.Contains("PAPER TRAIL") ? 8.4f : 4.2f), 0); cue.overheadBeacon = beacon.transform;
        string beaconPath = Folder + "/ObjectiveBeacon.asset"; var beaconMesh = AssetDatabase.LoadAssetAtPath<Mesh>(beaconPath);
        if (beaconMesh == null)
        {
            var points = new[] { new Vector3(0,.42f,0), new Vector3(.3f,0,0), new Vector3(0,-.42f,0), new Vector3(-.3f,0,0) }; var bv = new List<Vector3>(); var bt = new List<int>();
            for (int i = 0; i < 4; i++) { var a = points[i]; var b = points[(i+1)%4]; var n = Vector3.Cross(Vector3.forward, b-a).normalized * .028f; int k = bv.Count; bv.Add(a-n); bv.Add(a+n); bv.Add(b+n); bv.Add(b-n); bt.AddRange(new[]{k,k+2,k+1,k,k+3,k+2}); }
            beaconMesh = new Mesh { name = "ObjectiveBeacon" }; beaconMesh.SetVertices(bv); beaconMesh.SetTriangles(bt,0); beaconMesh.RecalculateNormals(); beaconMesh.RecalculateBounds(); AssetDatabase.CreateAsset(beaconMesh,beaconPath);
        }
        beacon.AddComponent<MeshFilter>().sharedMesh = beaconMesh; var beaconRenderer = beacon.AddComponent<MeshRenderer>(); beaconRenderer.sharedMaterial = material; beaconRenderer.shadowCastingMode = ShadowCastingMode.Off; beaconRenderer.receiveShadows = false; cue.accents = new Renderer[] { renderer, beaconRenderer };
        foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;
    }
    static void ValidateCues()
    {
        var text = new System.Text.StringBuilder("Native authoring validation\n");
        foreach (string path in Scenes)
        {
            EditorSceneManager.OpenScene(path); var flow = All<MissionFlowController>().Single(); flow.ValidatePlan();
            var cues = All<MissionAreaCue>();
            foreach (var stage in flow.stages.Where(s => s.destination != null && (s.condition == MissionCondition.Interact || s.condition == MissionCondition.Reach)))
            {
                if (!cues.Any(c => c.objectiveIds.Contains(stage.objectiveId) && (c.anchor.position - stage.destination.position).sqrMagnitude < .25f)) throw new Exception("Missing cue: " + path + " / " + stage.objectiveId);
                foreach (var alt in stage.alternativeDestinations ?? Array.Empty<Transform>())
                    if (!cues.Any(c => c.objectiveIds.Contains(stage.objectiveId) && c.anchor == alt)) throw new Exception("Missing alternative cue");
                text.AppendLine("PASS: " + path + " / " + stage.objectiveId);
            }
            if (cues.Count(c => c.extractionCue && c.anchor == flow.extraction.transform) != 1 || cues.Any(c => c.GetComponentsInChildren<Collider>(true).Length > 0 || c.localLight.shadows != LightShadows.None || c.overheadBeacon == null)) throw new Exception("Cue collision, shadows, beacon or extraction binding invalid");
            text.AppendLine("PASS: " + cues.Length + " scene-owned cues; no collision, no realtime shadows; extraction uses original gate.");
        }
        File.WriteAllText(Evidence + "/cue-authoring-validation.txt", text.ToString());
    }
}
