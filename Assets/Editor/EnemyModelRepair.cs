using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

/// <summary>Turns inside-out faces of a guard body round, so the game draws their outer side.
/// Positions, UVs, bone weights and the look of every other face stay as they are.</summary>
public static class EnemyModelRepair
{
    // Only this body has whole areas facing inwards: the jacket skirt, trousers and boots.
    public static readonly string[] Bodies = {"FaceOff"};

    [MenuItem("Tools/Lt Ahmed/Repair Inside-Out Guard Faces")]
    public static void RepairAll()
    {
        foreach (var name in Bodies)
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Prefabs/EnemyModels/" + name + "Body0.asset");
            int turned = Repair(mesh);
            Debug.Log(name + ": turned " + turned + " inside-out faces round.");
        }
        AssetDatabase.SaveAssets();
    }

    public static int Repair(Mesh mesh)
    {
        var points = mesh.vertices; var normals = mesh.normals; var triangles = mesh.triangles;
        var inward = FindInward(points, triangles);
        int count = inward.Count(x => x);
        if (count == 0) return 0;
        // A vertex used by both kinds of face needs a second copy, because its normal differs.
        var used = new bool[points.Length]; for (int i = 0; i < triangles.Length; i++) if (!inward[i / 3]) used[triangles[i]] = true;
        var copy = Enumerable.Range(0, points.Length).ToList(); var target = new Dictionary<int, int>();
        for (int f = 0; f < inward.Length; f++)
        {
            if (!inward[f]) continue;
            for (int k = 0; k < 3; k++)
            {
                int v = triangles[f * 3 + k];
                if (!target.TryGetValue(v, out int to)) { to = v; if (used[v]) { to = copy.Count; copy.Add(v); } target[v] = to; }
                triangles[f * 3 + k] = to;
            }
            (triangles[f * 3 + 1], triangles[f * 3 + 2]) = (triangles[f * 3 + 2], triangles[f * 3 + 1]);
        }
        var tangents = mesh.tangents; var uv = mesh.uv; var weights = mesh.boneWeights; var binds = mesh.bindposes; var bounds = mesh.bounds;
        var newNormals = copy.Select(i => normals[i]).ToArray(); var newTangents = copy.Select(i => tangents[i]).ToArray();
        foreach (var t in target)
        {
            newNormals[t.Value] = -normals[t.Key];
            var g = tangents[t.Key]; g.w = -g.w; newTangents[t.Value] = g;
        }
        mesh.Clear();
        mesh.vertices = copy.Select(i => points[i]).ToArray(); mesh.normals = newNormals; mesh.tangents = newTangents;
        mesh.uv = copy.Select(i => uv[i]).ToArray(); mesh.boneWeights = copy.Select(i => weights[i]).ToArray(); mesh.bindposes = binds;
        mesh.triangles = triangles; mesh.bounds = bounds;
        EditorUtility.SetDirty(mesh);
        return count;
    }

    // Looks at every face from forty directions around the body. A face that can be seen only from behind is inside out;
    // faces hidden from everywhere follow their neighbours.
    static bool[] FindInward(Vector3[] points, int[] triangles)
    {
        const int Directions = 40;
        int faces = triangles.Length / 3;
        var weld = new int[points.Length]; var keys = new Dictionary<Vector3Int, int>();
        for (int i = 0; i < points.Length; i++)
        {
            var key = Vector3Int.RoundToInt(points[i] * 10000f);
            if (!keys.TryGetValue(key, out weld[i])) keys[key] = weld[i] = i;
        }
        var t = triangles.Select(i => weld[i]).ToArray();
        var centre = new Vector3[faces]; var unit = new Vector3[faces]; var area = new float[faces]; var score = new float[faces];
        for (int f = 0; f < faces; f++)
        {
            Vector3 a = points[t[f * 3]], b = points[t[f * 3 + 1]], c = points[t[f * 3 + 2]];
            var n = Vector3.Cross(b - a, c - a); area[f] = n.magnitude; unit[f] = area[f] > 1e-9f ? n / area[f] : Vector3.zero; centre[f] = (a + b + c) / 3f;
        }
        for (int k = 0; k < Directions; k++)
        {
            float y = 1f - 2f * (k + .5f) / Directions, r = Mathf.Sqrt(1f - y * y), turn = k * 2.39996f;
            var d = new Vector3(r * Mathf.Cos(turn), y, r * Mathf.Sin(turn));
            var x = Vector3.Cross(d, Mathf.Abs(d.y) < .9f ? Vector3.up : Vector3.right).normalized; var z = Vector3.Cross(d, x);
            var flat = new Vector3[points.Length]; for (int i = 0; i < points.Length; i++) flat[i] = new Vector3(Vector3.Dot(points[i], x), Vector3.Dot(points[i], z), Vector3.Dot(points[i], d));
            // Faces are sorted into a coarse grid, so each view line only meets faces under it.
            const float Cell = .05f; var grid = new Dictionary<long, List<int>>();
            long Key(int u, int v) => ((long)u << 32) ^ (uint)v;
            for (int f = 0; f < faces; f++)
            {
                Vector3 a = flat[t[f * 3]], b = flat[t[f * 3 + 1]], c = flat[t[f * 3 + 2]]; var low = Vector3.Min(a, Vector3.Min(b, c)); var high = Vector3.Max(a, Vector3.Max(b, c));
                for (int u = Mathf.FloorToInt(low.x / Cell); u <= Mathf.FloorToInt(high.x / Cell); u++) for (int v = Mathf.FloorToInt(low.y / Cell); v <= Mathf.FloorToInt(high.y / Cell); v++)
                { var key = Key(u, v); if (!grid.TryGetValue(key, out var list)) grid[key] = list = new List<int>(); list.Add(f); }
            }
            Parallel.For(0, faces, f =>
            {
                if (area[f] < 1e-9f) return;
                float px = Vector3.Dot(centre[f], x), py = Vector3.Dot(centre[f], z), pd = Vector3.Dot(centre[f], d);
                foreach (int g in grid[Key(Mathf.FloorToInt(px / Cell), Mathf.FloorToInt(py / Cell))])
                {
                    if (g == f) continue;
                    Vector3 a = flat[t[g * 3]], b = flat[t[g * 3 + 1]], c = flat[t[g * 3 + 2]];
                    float whole = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x); if (Mathf.Abs(whole) < 1e-10f) continue;
                    float p = ((b.x - px) * (c.y - py) - (b.y - py) * (c.x - px)) / whole, q = ((c.x - px) * (a.y - py) - (c.y - py) * (a.x - px)) / whole;
                    if (p >= 0 && q >= 0 && p + q <= 1 && p * a.z + q * b.z + (1 - p - q) * c.z > pd + 1e-4f) return;
                }
                score[f] += Vector3.Dot(unit[f], d);
            });
        }
        // Two faces that share an edge agree when they run along it in opposite directions.
        var edges = new Dictionary<(int, int), List<(int face, bool forward)>>();
        for (int f = 0; f < faces; f++) for (int k = 0; k < 3; k++)
        {
            int a = t[f * 3 + k], b = t[f * 3 + (k + 1) % 3]; if (a == b) continue;
            var key = a < b ? (a, b) : (b, a); if (!edges.TryGetValue(key, out var list)) edges[key] = list = new List<(int, bool)>(); list.Add((f, a < b));
        }
        var near = new List<(int face, float pull)>[faces]; for (int f = 0; f < faces; f++) near[f] = new List<(int, float)>();
        foreach (var e in edges)
        {
            float length = Vector3.Distance(points[e.Key.Item1], points[e.Key.Item2]);
            for (int i = 0; i < e.Value.Count; i++) for (int j = i + 1; j < e.Value.Count; j++)
            {
                float pull = e.Value[i].forward != e.Value[j].forward ? length : -length;
                near[e.Value[i].face].Add((e.Value[j].face, pull)); near[e.Value[j].face].Add((e.Value[i].face, pull));
            }
        }
        var side = score.Select(s => s > .3f ? 1 : s < -.3f ? -1 : 0).ToArray();
        for (bool spread = true; spread;)
        {
            spread = false; var next = (int[])side.Clone();
            for (int f = 0; f < faces; f++) { if (side[f] != 0) continue; float sum = near[f].Sum(n => side[n.face] * n.pull); if (Mathf.Abs(sum) > 1e-7f) { next[f] = sum > 0 ? 1 : -1; spread = true; } }
            side = next;
        }
        for (int pass = 0; pass < 60; pass++)
        {
            bool changed = false;
            for (int f = 0; f < faces; f++)
            {
                float sum = score[f] * Mathf.Sqrt(area[f]) * .15f + near[f].Sum(n => side[n.face] * n.pull); int now = sum >= 0 ? 1 : -1;
                if (now != side[f]) { side[f] = now; changed = true; }
            }
            if (!changed) break;
        }
        return side.Select(s => s < 0).ToArray();
    }
}
