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
        cine.keepOpeningSceneryEnabled = true;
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
        Check(cine.openingScenery.activeInHierarchy && cine.RestoreCount == 1 && cine.player.CanAcceptGameplayInput, "Natural end keeps scenery enabled and restores gameplay once");
        Check(cine.openingScenery.GetComponentsInChildren<Renderer>(true).Any(r => r.gameObject.activeInHierarchy), "Neighborhood renderers remain in the active hierarchy during gameplay");
        yield return Wait(1);
        RuntimeCapture("opening-scenery/runtime-gameplay", 1280, 720);
        var zoom = cine.player.GetComponent<CameraZoom>();
        zoom.ExecuteZoom(); yield return Wait(.7f);
        RuntimeCapture("opening-scenery/runtime-gameplay-2x", 1280, 720);
        zoom.ExecuteZoom(); yield return Wait(.7f);
        yield return Reload(); cine = Manager.missionCinematic;
        Check(cine.openingScenery.activeInHierarchy, "Scene reload restores opening scenery");
        cine.Skip(); cine.Skip(); yield return null;
        Check(cine.openingScenery.activeInHierarchy && cine.RestoreCount == 1 && cine.player.CanAcceptGameplayInput, "Repeated Skip preserves scenery and restores gameplay once");
        yield return Reload(); cine = Manager.missionCinematic;
        cine.enabled = false; yield return null;
        Check(cine.openingScenery.activeInHierarchy && !cine.IsBlockingGameplay && cine.RestoreCount == 1, "Interrupted controller preserves scenery");
        yield return Reload(); cine = Manager.missionCinematic;
        Manager.FailMission("Validation / opening scenery interrupted"); yield return null;
        Check(cine.openingScenery.activeInHierarchy && !cine.IsBlockingGameplay && cine.RestoreCount == 1, "Failure during opening preserves scenery");
        Check(runtimeErrors.Count == 0, "No game-script errors in opening scenery lifecycle checks");
    }
}

public static partial class PaperTrailReconstruction
{
    static bool exfilSceneryOnly;
    const string ExfilEvidence="Docs/CampaignRedesign/Evidence/paper-trail-exfil-hair";
    static void FixExtractionSceneryAndHair()
    {
        Open();Directory.CreateDirectory(ExfilEvidence);Directory.CreateDirectory(ExfilEvidence+"/document-extraction");
        var cine=All<MissionCinematicController>().Single();var close=All<MissionClosingSequence>().Single();
        Require(cine.openingScenery!=null,"The existing neighborhood scenery must be authored before this fix.");
        close.extractionScenery=cine.openingScenery;EditorUtility.SetDirty(close);
        foreach(var collider in close.extractionScenery.GetComponentsInChildren<Collider>(true))collider.enabled=false;
        var hair=AssetDatabase.LoadAssetAtPath<LtAhmed.SecondaryMotion.SpringBoneProfile>("Assets/SecondaryMotion/Profiles/AhmedLocs.asset");
        var source=AssetDatabase.LoadAssetAtPath<GameObject>(AhmedSpringBoneSetup.PrefabPath);
        var avatar=source.GetComponentInChildren<Animator>(true).avatar;
        foreach(var rig in All<LtAhmed.SecondaryMotion.SpringBoneRig>().Where(r=>r.animator!=null&&r.animator.avatar==avatar)){
            foreach(var chain in rig.chains)if(chain.profile!=null&&chain.profile.name=="Locs")chain.profile=hair;
            EditorUtility.SetDirty(rig);
        }
        Save();Open();validation.Clear();count=0;
        cine=All<MissionCinematicController>().Single();close=All<MissionClosingSequence>().Single();
        Check(close.extractionScenery==cine.openingScenery,"Recovery restores the existing neighborhood scenery, without duplicate props");
        Check(close.extractionScenery.GetComponentsInChildren<Collider>(true).All(c=>!c.enabled),"Restored exterior props keep decorative collision disabled");
        Check(PathLength(close.actorStaging[0].start,close.flow.extraction.transform.position)>100,"Archive-to-extraction navigation remains complete");
        Check(source.GetComponent<LtAhmed.SecondaryMotion.SpringBoneRig>().chains.All(c=>c.profile==hair),"Ahmed prefab uses the restrained profile for gameplay and dynamically bound cinematics");
        var baseline=AssetDatabase.LoadAssetAtPath<LtAhmed.SecondaryMotion.SpringBoneProfile>("Assets/SecondaryMotion/Profiles/Locs.asset");
        Check(baseline.stiffness==160&&baseline.damping==12&&baseline.inertia==.7f,"Shared hair preset for other characters is unchanged");
        var before=MeasureHairResponse(source,baseline);var after=MeasureHairResponse(source,hair);
        Check(after.x<before.x*.75f,"Subtle movement hair excursion reduced: "+before.x+" -> "+after.x+" degrees");
        Check(after.y<before.y*.75f,"Hair motion settles with less oscillation: "+before.y+" -> "+after.y+" degrees of accumulated tail motion");
        File.WriteAllText(ExfilEvidence+"/edit-validation.txt",validation+"PASS: "+count+" native EditMode checks.\n");
    }
    // Native solver/actual Ahmed bones: 1s settle, 3s subtle 1.5cm/5deg head-root motion, 1s settle.
    static Vector2 MeasureHairResponse(GameObject prefab,LtAhmed.SecondaryMotion.SpringBoneProfile profile)
    {
        var go=Object.Instantiate(prefab);go.name="Temporary hair response validation";
        try{
            var rig=go.GetComponent<LtAhmed.SecondaryMotion.SpringBoneRig>();rig.enabled=false;rig.animator.enabled=false;
            rig.lodObserver=go.transform;rig.reducedDistance=0;rig.sleepDistance=0;
            foreach(var chain in rig.chains)chain.profile=profile;rig.Rebuild();
            var bones=rig.chains.SelectMany(c=>c.bones).Distinct().ToArray();
            for(int frame=0;frame<120;frame++)rig.Simulate(1f/120);
            var rest=bones.Select(b=>b.localRotation).ToArray();var last=rest.ToArray();float excursion=0,tailTravel=0;
            for(int frame=0;frame<480;frame++){
                float t=frame/120f;float wave=t<3?Mathf.Sin(t*Mathf.PI*4):0;
                go.transform.SetPositionAndRotation(new Vector3(wave*.015f,0,0),Quaternion.Euler(0,wave*5,0));rig.Simulate(1f/120);
                for(int i=0;i<bones.Length;i++){
                    if(t<3)excursion=Mathf.Max(excursion,Quaternion.Angle(rest[i],bones[i].localRotation));
                    if(t>=3)tailTravel+=Quaternion.Angle(last[i],bones[i].localRotation);last[i]=bones[i].localRotation;
                }
            }
            return new Vector2(excursion,tailTravel);
        }finally{Object.DestroyImmediate(go);}
    }
}

public static partial class PaperTrailReconstruction
{
    static void ValidatePlayableHairProfiles()
    {
        const string reportFolder="Docs/CampaignRedesign/Evidence/playable-hair-restraint";
        Directory.CreateDirectory(reportFolder);var report=new StringBuilder();bool passed=true;
        var baseline=AssetDatabase.LoadAssetAtPath<LtAhmed.SecondaryMotion.SpringBoneProfile>("Assets/SecondaryMotion/Profiles/Locs.asset");
        var controlled=AssetDatabase.LoadAssetAtPath<LtAhmed.SecondaryMotion.SpringBoneProfile>("Assets/SecondaryMotion/Profiles/RestrainedLocs.asset");
        Require(baseline!=null&&controlled!=null,"Both baseline and restrained hair profiles must load.");
        report.AppendLine("Character,Chains,Bones,BeforeExcursionDegrees,AfterExcursionDegrees,BeforeSettleTravelDegrees,AfterSettleTravelDegrees,Result");
        foreach(var path in Directory.GetFiles("Assets/Prefabs/PlayableCharacters","*.prefab").OrderBy(p=>p)){
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);var rig=prefab.GetComponent<LtAhmed.SecondaryMotion.SpringBoneRig>();
            if(rig==null){report.AppendLine(prefab.name+",0,0,,,,,NO HAIR RIG");continue;}
            var expected=prefab.name=="Ahmed"?AssetDatabase.LoadAssetAtPath<LtAhmed.SecondaryMotion.SpringBoneProfile>("Assets/SecondaryMotion/Profiles/AhmedLocs.asset"):controlled;
            bool binding=rig.chains.Length>0&&rig.chains.All(c=>c.profile==expected&&c.bones.Length>0&&c.bones.All(b=>b!=null));
            Require(binding,"Restrained profile/chain binding missing on "+prefab.name);
            var before=MeasureHairResponse(prefab,baseline);var after=MeasureHairResponse(prefab,expected);
            bool reduced=after.x<before.x&&after.y<before.y;passed&=reduced;
            report.AppendLine(string.Join(",",prefab.name,rig.chains.Length,rig.chains.Sum(c=>c.bones.Length),before.x,after.x,before.y,after.y,reduced?"PASS":"FAIL"));
        }
        File.WriteAllText(reportFolder+"/native-solver-results.csv",report.ToString());
        File.WriteAllText(reportFolder+"/result.txt",passed?"PASS: All playable hair rigs have verified profile bindings and reduced excursion/settling motion under the same native solver input.":"FAIL: Review per-character solver results.");
        Require(passed,"One or more characters need further hair tuning; see native-solver-results.csv.");
    }
}
