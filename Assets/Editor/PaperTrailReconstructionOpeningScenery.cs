using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using LtAhmed.Missions;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static partial class PaperTrailReconstruction
{
    static bool openingSceneryOnly;
    const string OpeningSceneryName = "Opening only / registry neighborhood";

    // Explicit, repeatable authoring on the existing target scene. No runtime spawning or navigation bake.
    static void BuildOpeningScenery()
    {
        Open();
        Directory.CreateDirectory(Evidence + "/opening-scenery");
        var cine = All<MissionCinematicController>().Single();
        var presentation = All<PaperTrailArchitecturalPresentation>().Single();
        foreach (var existing in world.Cast<Transform>().Where(t => t.name == OpeningSceneryName).ToArray())
            Object.DestroyImmediate(existing.gameObject);
        presentation.SetEnclosed(true);
        cine.stagedActors.SetActive(true);
        cine.opening.time = 3; cine.opening.Evaluate(); cine.EvaluateStaging();
        OpeningSceneryCapture("before", cine.shots[0].transform, cine.shots[0].m_Lens.FieldOfView);
        // Keep the establishing shot at street height and include the avenue in its foreground.
        var establishingPosition = new Vector3(28, 4.2f, -44);
        cine.shots[0].transform.SetPositionAndRotation(establishingPosition,
            Quaternion.LookRotation(new Vector3(23, 3, 1) - establishingPosition));

        var root = ProductionGroup(world, OpeningSceneryName);
        cine.openingScenery = root.gameObject;
        var streets = ProductionGroup(root, "Street and sidewalks");
        var buildings = ProductionGroup(root, "Neighboring buildings");
        var vehicles = ProductionGroup(root, "Parked civilian cars");
        var foliage = ProductionGroup(root, "Trees and planted verges");
        var streetProps = ProductionGroup(root, "Street furniture");
        var audit = new StringBuilder("Opening-only scenery: existing project prefabs, visual geometry only.\n");

        GameObject Prop(string path, string name, Vector3 floor, float height, float yaw, Transform parent)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Require(source != null, "Missing opening scenery prefab: " + path);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(source, parent);
            // Scene-local decoration; remove prefab behaviours, physics and navigation components.
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            foreach (var component in go.GetComponentsInChildren<Component>(true))
                if (!(component is Transform) && !(component is MeshFilter) && !(component is MeshRenderer) && !(component is LODGroup))
                    Object.DestroyImmediate(component);
            go.name = name;
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var bounds = BoundsOf(go);
            go.transform.localScale *= height / Mathf.Max(.001f, bounds.size.y);
            go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            bounds = BoundsOf(go);
            go.transform.position += floor - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            foreach (var renderer in go.GetComponentsInChildren<MeshRenderer>(true)) {
                renderer.renderingLayerMask = 1;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            // No static batching: this entire hierarchy must be cheap to disable after arrival.
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) { t.gameObject.isStatic = false; t.gameObject.layer = 0; }
            audit.AppendLine(name + " | " + path + " | " + BoundsOf(go).size.ToString("F2"));
            return go;
        }
        const string br = "Assets/PolygonBattleRoyale/Prefabs/";
        const string military = "Assets/PolygonMilitary/Prefabs/";
        var asphalt = ProductionMaterial("Opening_Asphalt", new Color(.12f, .145f, .15f));
        var paving = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Production_Limestone.mat");
        var green = ProductionMaterial("Opening_Verge", new Color(.23f, .29f, .17f));
        var paint = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/FacilityPaper.mat");
        VisualBox(streets, "Extended neighborhood ground", new Vector3(40, -.95f, 40), new Vector3(400, .2f, 440), green);
        VisualBox(streets, "Arrival avenue", new Vector3(40, -.34f, -34), new Vector3(290, .12f, 14), asphalt);
        VisualBox(streets, "Opposite pavement", new Vector3(40, -.25f, -46), new Vector3(290, .22f, 10), paving);
        VisualBox(streets, "Registry pavement", new Vector3(40, -.25f, -23), new Vector3(180, .22f, 8), paving);
        foreach (float x in new[] { -23f, 105f }) {
            VisualBox(streets, "Side street", new Vector3(x, -.55f, 65), new Vector3(12, .12f, 184), asphalt);
            VisualBox(streets, "Side planted verge", new Vector3(x + (x < 0 ? 9 : -9), -.37f, 65), new Vector3(4, .16f, 172), green);
        }
        for (int i = -11; i <= 18; i++)
            VisualBox(streets, "Avenue center dash", new Vector3(i * 8, -.27f, -34), new Vector3(3, .015f, .14f), paint);

        // Flanking blocks and a rear row fill the horizon from both the street and elevated handoff.
        string[] housing = { "SM_Bld_House_01", "SM_Bld_House_02", "SM_Bld_House_03", "SM_Bld_SmallBuilding_01", "SM_Bld_SmallBuilding_02", "SM_Bld_SmallBuilding_03" };
        for (int side = 0; side < 2; side++) for (int i = 0; i < 5; i++) {
            float x = side == 0 ? -48 : 135;
            Prop(br + "Buildings/" + housing[(i + side) % housing.Length] + ".prefab", "Adjacent city block", new Vector3(x, -.5f, 4 + i * 29), 12 + i % 3 * 3, side == 0 ? 90 : 270, buildings);
        }
        for (int i = 0; i < 5; i++)
            Prop(br + "Buildings/" + housing[(i + 3) % housing.Length] + ".prefab", "Rear skyline building", new Vector3(-20 + i * 34, -.5f, 158 + i % 2 * 15), 16 + i % 3 * 4, 180, buildings);
        for (int i = 0; i < 4; i++)
            Prop(br + "Buildings/" + housing[i] + ".prefab", "Opposite street building", new Vector3(-28 + i * 43, -.5f, -70), 12 + i % 2 * 4, 0, buildings);

        Vector3[] parking = { new Vector3(8, -.13f, -22), new Vector3(35, -.13f, -22), new Vector3(55, -.13f, -22), new Vector3(78, -.13f, -22), new Vector3(-3, -.13f, -46), new Vector3(48, -.13f, -46), new Vector3(91, -.13f, -46) };
        for (int i = 0; i < parking.Length; i++)
            Prop(br + "Vehicles/" + (i % 2 == 0 ? "SM_Veh_Car_Clean_01" : "SM_Veh_Car_01") + ".prefab", "Parked civilian car", parking[i], 1.75f, i < 4 ? 90 : 270, vehicles);

        int treeIndex = 0;
        foreach (float x in new[] { -14f, 96f }) foreach (float z in new[] { -9f, 22f, 52f, 82f, 115f, 141f })
            Prop(military + "Generic/SM_Generic_Tree_0" + (1 + treeIndex++ % 4) + ".prefab", "Avenue shade tree", new Vector3(x, -.25f, z), 9 + treeIndex % 3 * 1.4f, treeIndex * 47 % 360, foliage);
        foreach (float x in new[] { -62f, -28f, 5f, 39f, 73f, 110f, 151f })
            Prop(military + "Generic/SM_Generic_Tree_0" + (1 + treeIndex++ % 4) + ".prefab", "Skyline tree", new Vector3(x, -.5f, 136), 13 + treeIndex % 3 * 2, treeIndex * 43 % 360, foliage);
        foreach (float x in new[] { -5f, 59f })
            Prop(military + "Generic/SM_Generic_Tree_03.prefab", "Forecourt shade tree", new Vector3(x, -.25f, -11), 8.5f, x * 3, foliage);
        foreach (float x in new[] { -14f, 96f }) for (int i = 0; i < 14; i++)
            Prop(military + "Generic/SM_Generic_Grass_Patch_0" + (1 + i % 3) + ".prefab", "Planted verge grasses", new Vector3(x, -.25f, -14 + i * 11), .45f + i % 3 * .12f, i * 63 % 360, foliage);
        foreach (float x in new[] { -32f, 0f, 65f, 102f }) {
            Prop(military + "Props/SM_Prop_Street_Light_02.prefab", "Avenue lamp", new Vector3(x, -.13f, -25), 7.5f, 0, streetProps);
            Prop(br + "Props/SM_Prop_Barrel_01.prefab", "Street bin", new Vector3(x + 1.5f, -.13f, -24), .9f, 0, streetProps);
        }

        var renderers = root.GetComponentsInChildren<Renderer>(true);
        Require(world.Cast<Transform>().Count(t => t.name == OpeningSceneryName) == 1, "Opening scenery must have exactly one authored root.");
        foreach (var r in renderers) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.gameObject.isStatic = false; }
        Require(root.GetComponentsInChildren<Collider>(true).Length == 0, "Opening props must not affect gameplay collision.");
        Require(root.GetComponentsInChildren<MonoBehaviour>(true).Length == 0, "Opening props must have no runtime scripts.");
        Require(renderers.All(r => r.sharedMaterials.All(m => m != null && m.shader != null)), "Opening props have missing materials.");
        foreach (var route in new[] { PublicRoute, OfficeRoute, ServiceRoute }) for (int i = 1; i < route.Length; i++)
            Require(PathLength(route[i - 1], route[i]) > 0, "Opening scenery interrupted a mission route.");
        for (int i = 0; i < cine.shots.Length; i++) {
            cine.opening.time = i * 6 + 3; cine.opening.Evaluate(); cine.EvaluateStaging();
            All<MissionCinematicWorldAction>().Single().Evaluate(); presentation.SetEnclosed(i < 4);
            OpeningSceneryCapture("opening-" + (i + 1), cine.shots[i].transform, cine.shots[i].m_Lens.FieldOfView);
        }
        cine.opening.time = 0; cine.opening.Evaluate(); cine.EvaluateStaging(); cine.opening.Stop();
        cine.stagedActors.SetActive(false); root.gameObject.SetActive(true); presentation.SetEnclosed(true);
        Save();
        audit.AppendLine("PASS: " + vehicles.childCount + " cars, " + buildings.childCount + " buildings, " + foliage.childCount + " foliage groups; " + renderers.Length + " opening-only renderers.");
        audit.AppendLine("PASS: No colliders, scripts or added lights. Existing mission navigation routes remain reachable. Scene saved with scenery visible for the first frame.");
        File.WriteAllText(Evidence + "/opening-scenery/authoring-validation.txt", audit.ToString());
        Open();
    }

    static void OpeningSceneryCapture(string name, Transform shot, float fov)
    {
        var go = new GameObject("Opening scenery review camera");
        var camera = go.AddComponent<Camera>(); camera.CopyFrom(Camera.main);
        camera.transform.SetPositionAndRotation(shot.position, shot.rotation); camera.fieldOfView = fov;
        camera.enabled = false;
        var texture = new RenderTexture(1280, 720, 24);
        var previous = RenderTexture.active;
        var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        using (var silhouettes = new TakedownSilhouettes()) try {
            camera.targetTexture = texture; camera.Render(); RenderTexture.active = texture;
            image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); image.Apply();
            File.WriteAllBytes(Evidence + "/opening-scenery/" + name + ".png", image.EncodeToPNG());
        } finally {
            RenderTexture.active = previous; camera.targetTexture = null;
            Object.DestroyImmediate(image); Object.DestroyImmediate(texture); Object.DestroyImmediate(go);
        }
    }

    static IEnumerator OpeningSceneryScenario()
    {
        yield return Wait(1);
        var cine = Manager.missionCinematic;
        Check(All<Transform>().Count(t => t.name == OpeningSceneryName) == 1, "Exactly one opening neighborhood is authored");
        Check(cine.openingScenery != null && cine.openingScenery.activeInHierarchy, "Opening neighborhood is visible at startup");
        RuntimeCapture("opening-scenery/runtime-establishing", 1280, 720);
        while (cine.IsBlockingGameplay) yield return null;
        Check(!cine.openingScenery.activeSelf && cine.RestoreCount == 1 && cine.player.CanAcceptGameplayInput, "Natural end disables scenery and restores gameplay once");
        Check(cine.openingScenery.GetComponentsInChildren<Renderer>(true).All(r => !r.gameObject.activeInHierarchy), "All opening scenery renderers leave the active hierarchy");
        yield return Wait(1);
        RuntimeCapture("opening-scenery/runtime-gameplay", 1280, 720);
        var zoom = cine.player.GetComponent<CameraZoom>();
        zoom.ExecuteZoom(); yield return Wait(.7f);
        RuntimeCapture("opening-scenery/runtime-gameplay-2x", 1280, 720);
        zoom.ExecuteZoom(); yield return Wait(.7f);
        yield return Reload(); cine = Manager.missionCinematic;
        Check(cine.openingScenery.activeInHierarchy, "Scene reload restores opening scenery");
        cine.Skip(); cine.Skip(); yield return null;
        Check(!cine.openingScenery.activeSelf && cine.RestoreCount == 1 && cine.player.CanAcceptGameplayInput, "Repeated Skip disables scenery and restores gameplay once");
        yield return Reload(); cine = Manager.missionCinematic;
        cine.enabled = false; yield return null;
        Check(!cine.openingScenery.activeSelf && !cine.IsBlockingGameplay && cine.RestoreCount == 1, "Interrupted controller disables scenery");
        yield return Reload(); cine = Manager.missionCinematic;
        Manager.FailMission("Validation / opening scenery interrupted"); yield return null;
        Check(!cine.openingScenery.activeSelf && !cine.IsBlockingGameplay && cine.RestoreCount == 1, "Failure during opening disables scenery");
        Check(runtimeErrors.Count == 0, "No game-script errors in opening scenery lifecycle checks");
    }
}
