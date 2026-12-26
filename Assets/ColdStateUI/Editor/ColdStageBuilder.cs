using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace SleepySailor.ColdStateUI.EditorTools
{
    /// <summary>Cuts the three small menu scenes out of LARYNX LABYRINTH. The level itself is only read.</summary>
    public static class ColdStageBuilder
    {
        const string Level = "Assets/Scenes/LARYNX LABYRINTH.unity", Output = "Assets/ColdStateUI/Resources", Parts = "Assets/ColdStateUI/Stages", Log = "Logs/cold-state/stages.txt";
        const float Shrink = .6f, Tall = 1.75f, Seat = .44f;
        static readonly StringBuilder report = new StringBuilder();

        [MenuItem("Tools/Cold State/3. Build 3D Scenes")]
        public static void BuildAll() => Build("");

        /// <summary>Builds the named scenes, or all three when the text names none: campfire, yard, lane.</summary>
        public static void Build(string only)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play mode first.");
            Directory.CreateDirectory(Parts); Directory.CreateDirectory(Output); Directory.CreateDirectory("Logs/cold-state"); report.Clear();
            bool named = only != null && (only.Contains("campfire") || only.Contains("yard") || only.Contains("lane") || only.Contains("portraits"));
            if (!named || only.Contains("portraits")) { Portraits(); if (only == "portraits") return; }
            var level = EditorSceneManager.OpenPreviewScene(Level);
            try
            {
                if (!named || only.Contains("campfire")) Campfire(level);
                if (!named || only.Contains("yard")) Yard(level);
                if (!named || only.Contains("lane")) Lane(level);
                AssetDatabase.SaveAssets();
            }
            finally { EditorSceneManager.ClosePreviewScene(level); File.WriteAllText(Log, report.ToString()); }
        }

        // ---------------------------------------------------------------- the three scenes

        static void Campfire(Scene level) => Make(ColdStage.Campfire, stage =>
        {
            stage.eye = new Vector3(-.1f, 1.95f, 10.3f); stage.target = new Vector3(0, .98f, 0); stage.fieldOfView = 25; stage.centre = 880; stage.room = new Vector2(570, 40); stage.reach = new Vector2(1.95f, 1.95f); stage.most = 1.22f; stage.floor = 566; stage.drift = .22f; stage.driftSeconds = 48;
            Air(stage, "#232338", "#10131F", 13, 44, new Color(.085f, .1f, .15f));
            Copy(level, stage, new Vector3(72, 0, -127), 0, Box(30, 118, -178, -113), Box(50, 92, -137, -100), Box(60, 84, -124, -100));
            Sky(stage, "#05070F", "#232338"); Moon(stage, new Vector3(6, 9, -7), "#9AB4E6", .55f);
            stage.fire = Lamp(stage, "Fire light", new Vector3(0, .95f, .12f), "#FF9448", 11, 19); Lamp(stage, "Warm fill", new Vector3(-.3f, 1.7f, 3.2f), "#FFB070", 1.5f, 9);
            Hearth(stage);
            Flames(stage);
            var sit = Loop("Cold Seated", "Assets/Animation/Cinematics/Sitting Idle.fbx", 1); var stand = Find("BundlePreviewIdle");
            var seated = Company("Cold Seated Company", sit.layers[0].stateMachine.defaultState.motion as AnimationClip, true); var standing = Company("Cold Standing Company", stand.layers[0].stateMachine.defaultState.motion as AnimationClip, false);
            var group = stage.gameObject.AddComponent<ColdGathering>();
            void Sit(string id, float x, float z, float turn) => group.people.Add(new ColdGathering.Person { body = Person(stage, id, x, z, turn, seated, true), seated = true });
            void Stand(string id, float x, float z, float turn) => group.people.Add(new ColdGathering.Person { body = Person(stage, id, x, z, turn, standing, false) });
            Sit("ahmed", .52f, -1.42f, -20); Sit("rook", -.62f, -1.45f, 23); Sit("kairo", 1.42f, -.62f, -66); Sit("papyrus", -1.45f, -.66f, 66);
            Sit("lowtide", 1.5f, .5f, -108); Sit("yaaz", -1.5f, .5f, 108); Sit("dial", .98f, 1.3f, -143);
            void Prop(string model, float x, float z, float turn, float width) { var prop = Place(stage, "Assets/PolygonMilitary/Prefabs/Props/" + model + ".prefab", new Vector3(x, 0, z), turn); Fit(prop, width, 0); }
            // Seen from the camera, +x is on the left.
            Prop("Military/SM_Prop_Crate_Ammo_01", 3.75f, -1.9f, 12, 1.25f); Prop("Military/SM_Prop_Barrel_01", 2.6f, -1.6f, 0, .55f);
            Prop("Military/SM_Prop_Barrel_03", -2.7f, -1.9f, 0, .6f); Prop("SM_Prop_Crate_Wood_02", -3.55f, -1.9f, -18, .85f); Prop("SM_Prop_Stool_01", -3, -.5f, 20, .42f);
            Stand("octane", 1.78f, -2.35f, -46); Stand("taji", 1, -2.55f, 52); Stand("switch", -1.02f, -2.55f, 20); Stand("kenji", -1.72f, -2.25f, 40);
        });

        static void Yard(Scene level) => Make(ColdStage.Yard, stage =>
        {
            stage.eye = new Vector3(3.7f, 3.3f, 12.5f); stage.target = new Vector3(3.2f, 1, -6); stage.fieldOfView = 34; stage.centre = 1040; stage.sharpness = .6f;
            Air(stage, "#0B101C", "#0B101C", 16, 58, new Color(.09f, .11f, .17f));
            Copy(level, stage, new Vector3(60, 0, -98), 0, Box(6, 103, -150, -56));
            Moon(stage, new Vector3(8, 12, 4), "#8AA6DE", .5f);
            foreach (var at in new[] { new Vector2(1.7f, 3.8f), new Vector2(2.2f, 11), new Vector2(1.7f, -5.2f), new Vector2(-8.9f, -11.8f) })
            {
                var place = new Vector3(at.x, 3.6f, at.y); Lamp(stage, "Lamp", place, "#FFB46A", 11, 13);
                if (at.y < 9) Glow(stage, "Lamp glow", place, 1.5f, new Color(1, .8f, .55f, .5f));
            }
            var walk = Loop("Cold Patrol", "Assets/Model/Y Bot@Walk With Rifle.fbx", .8f);
            Guard(stage, walk, 4.3f, 8.6f, 3.7f, -1.5f, 1.2f); Guard(stage, walk, 2.7f, -5.5f, 2.9f, 6.2f, 5.1f); Guard(stage, walk, 13, 2, 4.8f, 2, 7.4f);
            Guard(stage, walk, 9, -6, 1.6f, -5.9f, 2.6f); Guard(stage, walk, 1.5f, -1, -8, -1, 3.3f);
        });

        static void Lane(Scene level) => Make(ColdStage.Lane, stage =>
        {
            stage.eye = new Vector3(0, 1.35f, 6.9f); stage.target = Vector3.up; stage.fieldOfView = 22; stage.centre = 880;
            Air(stage, "#090B12", "#090B12", 8, 30, new Color(.045f, .055f, .08f));
            var walls = Copy(level, stage, new Vector3(57, 0, -82.3f), 116, Box(41, 96, -101, -68), Box(40, 67, -102, -85.5f), Box(40, 52, -86, -79.4f), Box(53.5f, 67, -86, -79.15f), Box(52, 53.5f, -86, -79.15f));
            var key = Lamp(stage, "Key light", new Vector3(-.5f, 5.6f, 2.3f), "#FFE0B4", 48, 12); key.type = LightType.Spot; key.spotAngle = 41; key.innerSpotAngle = 26; key.shadows = LightShadows.Soft; key.shadowStrength = .85f;
            key.transform.localRotation = Quaternion.LookRotation(new Vector3(0, .55f, 0) - key.transform.localPosition);
            Moon(stage, new Vector3(-3, 4, -6), "#7D9BD6", .5f); Lamp(stage, "Low fill", new Vector3(-.6f, 1.2f, 2.6f), "#FFC48A", 1, 5);
            stage.crate = Place(stage, "Assets/PolygonMilitary/Prefabs/Props/Military/SM_Prop_Crate_Ammo_01.prefab", Vector3.zero, 0); stage.crate.name = "Weapon crate"; Fit(stage.crate, 1.35f, 0); stage.crate.SetActive(false);
            Lamp(stage, "Container glow", new Vector3(-2.7f, 2.1f, -.6f), "#FF9A54", 1.4f, 4);
            WallTitle(stage, walls);
        });

        // ---------------------------------------------------------------- one scene

        static void Make(string name, Action<ColdStage> fill)
        {
            var scene = EditorSceneManager.NewPreviewScene(); var root = new GameObject(name); SceneManager.MoveGameObjectToScene(root, scene); Current = root.transform;
            try
            {
                report.AppendLine("== " + name); var stage = root.AddComponent<ColdStage>(); fill(stage); stage.Adopt(root);
                foreach (var item in root.GetComponentsInChildren<Renderer>(true)) item.SetPropertyBlock(null);
                PrefabUtility.SaveAsPrefabAsset(root, Output + "/" + name + ".prefab"); Picture(stage, scene, name);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
        static Transform Current;

        static void Air(ColdStage stage, string sky, string fog, float start, float end, Color ambient)
        {
            stage.sky = ColdTheme.Hex(sky); stage.fog = ColdTheme.Hex(fog); stage.fogStart = start; stage.fogEnd = end; stage.ambient = ambient;
        }
        static Light Lamp(ColdStage stage, string name, Vector3 at, string color, float strength, float range)
        {
            var light = new GameObject(name).AddComponent<Light>(); light.transform.SetParent(stage.transform, false); light.transform.localPosition = at;
            light.type = LightType.Point; light.color = ColdTheme.Hex(color); light.intensity = strength; light.range = range; light.cullingMask = ColdStage.Mask; light.shadows = LightShadows.None; return light;
        }
        static void Moon(ColdStage stage, Vector3 from, string color, float strength)
        {
            var light = Lamp(stage, "Moon", from, color, strength, 10); light.type = LightType.Directional; light.transform.localRotation = Quaternion.LookRotation(-from);
        }

        // ---------------------------------------------------------------- level geometry

        static Rect Box(float x0, float x1, float z0, float z1) => Rect.MinMaxRect(x0, z0, x1, z1);

        sealed class Piece { public readonly List<Vector3> at = new List<Vector3>(), normal = new List<Vector3>(); public readonly List<Vector2> uv = new List<Vector2>(); public readonly List<Color32> tint = new List<Color32>(); public readonly List<int> index = new List<int>(); }

        /// <summary>Copies what the camera can see inside the box, joined into one mesh with a part per material.</summary>
        static Mesh Copy(Scene level, ColdStage stage, Vector3 origin, float turn, Rect box, params Rect[] without)
        {
            var move = Matrix4x4.Rotate(Quaternion.Euler(0, turn, 0)) * Matrix4x4.Scale(Vector3.one * Shrink) * Matrix4x4.Translate(-origin);
            var views = Views(stage); var pieces = new Dictionary<Material, Piece>(); int kept = 0;
            foreach (var renderer in level.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MeshRenderer>(false)))
            {
                var filter = renderer.GetComponent<MeshFilter>();
                if (!renderer.enabled || filter == null || filter.sharedMesh == null || renderer.shadowCastingMode == ShadowCastingMode.ShadowsOnly || Skip(renderer)) continue;
                var area = renderer.bounds; var centre = new Vector2(area.center.x, area.center.z);
                bool ground = area.size.y < 1.5f && area.min.y < .5f && (area.size.x > 25 || area.size.z > 25) && area.max.x > box.xMin && area.min.x < box.xMax && area.max.z > box.yMin && area.min.z < box.yMax;
                if (!ground && (!box.Contains(centre) || without.Any(part => part.Contains(centre)))) continue;
                var placed = Turned(area, move); if (!views.Any(planes => GeometryUtility.TestPlanesAABB(planes, placed))) continue;
                bool earth = renderer.name.Contains("SM_Env_Grass") || renderer.name.Contains("Planecrash_Dirt");
                Add(filter.sharedMesh, earth ? new[] { Ground() } : renderer.sharedMaterials, move * renderer.localToWorldMatrix, pieces); kept++;
                report.AppendLine((ground ? "ground " : "  ") + Trail(renderer.transform) + "  " + area.center.ToString("F1") + " " + area.size.ToString("F1") + " " + string.Join(",", renderer.sharedMaterials.Select(item => item == null ? "none" : item.name + ":" + item.shader.name)));
            }
            var mesh = new Mesh { name = stage.name + " level", indexFormat = IndexFormat.UInt32 }; var all = new Piece(); var materials = pieces.Keys.ToArray(); var starts = new List<int>();
            foreach (var material in materials)
            {
                var piece = pieces[material]; int first = all.at.Count; starts.Add(first);
                all.at.AddRange(piece.at); all.normal.AddRange(piece.normal); all.uv.AddRange(piece.uv); all.tint.AddRange(piece.tint);
            }
            mesh.SetVertices(all.at); mesh.SetNormals(all.normal); mesh.SetUVs(0, all.uv); mesh.SetColors(all.tint); mesh.subMeshCount = materials.Length;
            for (int i = 0; i < materials.Length; i++) { int first = starts[i]; mesh.SetIndices(pieces[materials[i]].index.ConvertAll(at => at + first), MeshTopology.Triangles, i, false); }
            mesh.RecalculateBounds(); report.AppendLine(kept + " objects, " + all.at.Count + " vertices, " + materials.Length + " materials");
            var level3D = new GameObject("Level", typeof(MeshFilter), typeof(MeshRenderer)); level3D.transform.SetParent(stage.transform, false);
            level3D.GetComponent<MeshFilter>().sharedMesh = Save(mesh, stage.name + " level.asset"); level3D.GetComponent<MeshRenderer>().sharedMaterials = materials; return level3D.GetComponent<MeshFilter>().sharedMesh;
        }
        static string Trail(Transform item) => item.parent == null ? item.name : (item.parent.parent == null ? "" : item.parent.parent.name + "/") + item.parent.name + "/" + item.name;

        // Things that only mean something in the mission: markers, outlines, labels, enemies and what they carry.
        static bool Skip(Renderer renderer)
        {
            if (renderer.GetComponent<TMP_Text>() != null || renderer.GetComponentInParent<Animator>() != null) return true;
            for (var item = renderer.transform; item != null; item = item.parent)
            {
                string name = item.name.ToLowerInvariant();
                foreach (string word in new[] { "outline", "accent", "beacon", "objective", "minimap", "marker", "arrow", "alarm", "patrol", "waypoint", "vision", "trigger", "staged participants", "treedead", "dead tree" }) if (name.Contains(word)) return true;
            }
            return false;
        }
        static List<Plane[]> Views(ColdStage stage)
        {
            var list = new List<Plane[]>(); var eye = new GameObject("Eye").AddComponent<Camera>(); eye.transform.SetParent(stage.transform, false); eye.nearClipPlane = .1f; eye.farClipPlane = Mathf.Max(60, stage.fogEnd * 1.6f);
            foreach (float aspect in new[] { 4f / 3, 1688f / 780, 2.5f })
                foreach (float sway in new[] { -stage.drift, stage.drift }) { stage.Aim(eye, aspect, sway); list.Add(GeometryUtility.CalculateFrustumPlanes(eye.projectionMatrix * eye.worldToCameraMatrix)); }
            // Narrow screens and wide moves pull the shot back, so more of the level comes into view.
            if (stage.name == ColdStage.Lane) { float before = stage.fieldOfView; stage.fieldOfView = 40; foreach (float aspect in new[] { 4f / 3, 2.5f }) { stage.Aim(eye, aspect, 0); list.Add(GeometryUtility.CalculateFrustumPlanes(eye.projectionMatrix * eye.worldToCameraMatrix)); } stage.fieldOfView = before; }
            Object.DestroyImmediate(eye.gameObject); return list;
        }
        static Bounds Turned(Bounds area, Matrix4x4 move)
        {
            var result = new Bounds(move.MultiplyPoint3x4(area.center), Vector3.zero);
            for (int i = 0; i < 8; i++) result.Encapsulate(move.MultiplyPoint3x4(area.center + Vector3.Scale(area.extents, new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2 & 1) * 2 - 1)))); return result;
        }
        static void Add(Mesh source, Material[] materials, Matrix4x4 move, Dictionary<Material, Piece> pieces)
        {
            using (var data = MeshUtility.AcquireReadOnlyMeshData(source))
            {
                var mesh = data[0]; int count = mesh.vertexCount; bool flip = move.determinant < 0; var turn = move.inverse.transpose;
                using (var at = new Unity.Collections.NativeArray<Vector3>(count, Unity.Collections.Allocator.Temp))
                using (var normal = new Unity.Collections.NativeArray<Vector3>(count, Unity.Collections.Allocator.Temp))
                using (var uv = new Unity.Collections.NativeArray<Vector2>(count, Unity.Collections.Allocator.Temp))
                using (var tint = new Unity.Collections.NativeArray<Color32>(count, Unity.Collections.Allocator.Temp))
                {
                    mesh.GetVertices(at); bool hasNormal = mesh.HasVertexAttribute(VertexAttribute.Normal), hasUv = mesh.HasVertexAttribute(VertexAttribute.TexCoord0), hasTint = mesh.HasVertexAttribute(VertexAttribute.Color);
                    if (hasNormal) mesh.GetNormals(normal); if (hasUv) mesh.GetUVs(0, uv); if (hasTint) mesh.GetColors(tint);
                    for (int part = 0; part < mesh.subMeshCount; part++)
                    {
                        var material = materials.Length == 0 ? null : materials[Mathf.Min(part, materials.Length - 1)]; var info = mesh.GetSubMesh(part); if (material == null || info.topology != MeshTopology.Triangles) continue;
                        if (!pieces.TryGetValue(material, out var piece)) pieces[material] = piece = new Piece();
                        using (var index = new Unity.Collections.NativeArray<int>(info.indexCount, Unity.Collections.Allocator.Temp))
                        {
                            mesh.GetIndices(index, part); var known = new Dictionary<int, int>();
                            int Take(int old)
                            {
                                if (known.TryGetValue(old, out int now)) return now;
                                now = piece.at.Count; known[old] = now; piece.at.Add(move.MultiplyPoint3x4(at[old])); piece.normal.Add(hasNormal ? turn.MultiplyVector(normal[old]).normalized : Vector3.up);
                                piece.uv.Add(hasUv ? uv[old] : Vector2.zero); piece.tint.Add(hasTint ? tint[old] : new Color32(255, 255, 255, 255)); return now;
                            }
                            for (int i = 0; i + 2 < index.Length; i += 3)
                            {
                                int a = Take(index[i]), b = Take(index[i + 1]), c = Take(index[i + 2]);
                                piece.index.Add(a); piece.index.Add(flip ? c : b); piece.index.Add(flip ? b : c);
                            }
                        }
                    }
                }
            }
        }

        // ---------------------------------------------------------------- people

        static GameObject Place(ColdStage stage, string path, Vector3 at, float turn)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (source == null) throw new InvalidOperationException("Missing " + path);
            var copy = (GameObject)PrefabUtility.InstantiatePrefab(source, stage.gameObject.scene); PrefabUtility.UnpackPrefabInstance(copy, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            copy.transform.SetParent(stage.transform, false); copy.transform.localPosition = at; copy.transform.localRotation = Quaternion.Euler(0, turn, 0); copy.SetActive(true);
            foreach (var script in copy.GetComponentsInChildren<MonoBehaviour>(true)) if (script != null) Object.DestroyImmediate(script);
            foreach (var item in copy.GetComponentsInChildren<Component>(true).Reverse())
                if (item != null && !(item is Transform) && !(item is Animator) && !(item is MeshRenderer) && !(item is SkinnedMeshRenderer) && !(item is MeshFilter) && !(item is ParticleSystem) && !(item is ParticleSystemRenderer) && item.GetType().Name != "CanvasRenderer") Object.DestroyImmediate(item);
            foreach (var part in copy.GetComponentsInChildren<Transform>(true)) { part.gameObject.tag = "Untagged"; part.gameObject.isStatic = false; }
            return copy;
        }
        /// <summary>Scales a prop to a width and stands it on the ground.</summary>
        static void Fit(GameObject prop, float width, float height)
        {
            var area = Area(prop); float by = width > 0 ? width / Mathf.Max(area.size.x, area.size.z) : height / area.size.y; prop.transform.localScale *= by; area = Area(prop); prop.transform.position += Vector3.up * (Current.position.y - area.min.y);
        }
        static Bounds Area(GameObject prop) { var all = prop.GetComponentsInChildren<Renderer>(true).Where(item => !(item is ParticleSystemRenderer)).ToArray(); var area = all[0].bounds; foreach (var item in all) area.Encapsulate(item.bounds); return area; }

        static AnimatorController Find(string name)
        {
            string id = AssetDatabase.FindAssets(name + " t:AnimatorController").FirstOrDefault(); if (id == null) throw new InvalidOperationException("Missing " + name + ". Build the shop first.");
            return AssetDatabase.LoadAssetAtPath<AnimatorController>(AssetDatabase.GUIDToAssetPath(id));
        }
        static AnimatorController Loop(string name, string path, float speed)
        {
            var source = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(item => !item.name.StartsWith("__preview")); var clip = Object.Instantiate(source); clip.name = name;
            AnimationUtility.SetAnimationEvents(clip, Array.Empty<AnimationEvent>()); var settings = AnimationUtility.GetAnimationClipSettings(clip); settings.loopTime = true; AnimationUtility.SetAnimationClipSettings(clip, settings);
            clip = Save(clip, name + ".anim"); string at = Parts + "/" + name + ".controller"; var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(at);
            if (controller == null) { controller = AnimatorController.CreateAnimatorControllerAtPath(at); controller.AddMotion(clip); }
            var state = controller.layers[0].stateMachine.defaultState; state.motion = clip; state.speed = speed; EditorUtility.SetDirty(controller); return controller;
        }
        /// <summary>A copy of a clip that keeps its feet where they are.</summary>
        static AnimationClip Take(string name, string path, bool loop)
        {
            var clip = Object.Instantiate(AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(item => !item.name.StartsWith("__preview"))); clip.name = name;
            AnimationUtility.SetAnimationEvents(clip, Array.Empty<AnimationEvent>()); var settings = AnimationUtility.GetAnimationClipSettings(clip); settings.loopTime = loop;
            settings.loopBlendOrientation = settings.loopBlendPositionY = settings.loopBlendPositionXZ = settings.keepOriginalOrientation = settings.keepOriginalPositionY = settings.keepOriginalPositionXZ = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings); return Save(clip, name + ".anim");
        }
        /// <summary>Everything a person by the fire can do. ColdGathering decides who does what.</summary>
        static AnimatorController Company(string name, AnimationClip rest, bool seated)
        {
            const string films = "Assets/Animation/Cinematics/", ninja = "Assets/Ultimate_Ninja_Anims/Animations/Ninja_Idle_";
            var talk = Take("Cold Talking", films + "Talking.fbx", true); var nod = Take("Cold Nod", films + "Head Nod.fbx", false); var shake = Take("Cold Shake", films + "Shaking Head No.fbx", false);
            AvatarMask Only(string file, params AvatarMaskBodyPart[] parts)
            {
                var mask = new AvatarMask { name = file }; for (var part = AvatarMaskBodyPart.Root; part < AvatarMaskBodyPart.LastBodyPart; part++) mask.SetHumanoidBodyPartActive(part, parts.Contains(part)); return Save(mask, file + ".mask");
            }
            var head = Only("Cold Head", AvatarMaskBodyPart.Head);
            var arms = Only("Cold Arms", AvatarMaskBodyPart.Head, AvatarMaskBodyPart.LeftArm, AvatarMaskBodyPart.RightArm, AvatarMaskBodyPart.LeftFingers, AvatarMaskBodyPart.RightFingers);
            string at = Parts + "/" + name + ".controller"; var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(at);
            if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(at); while (controller.layers.Length > 1) controller.RemoveLayer(1);
            var machine = controller.layers[0].stateMachine; foreach (var old in machine.states) machine.RemoveState(old.state);
            // A gesture plays once and goes back to resting by itself.
            void Add(AnimatorStateMachine into, AnimatorState home, string state, AnimationClip clip, bool once)
            {
                var made = into.AddState(state); made.motion = clip; if (!once) return; var back = made.AddTransition(home); back.hasExitTime = true; back.exitTime = .85f; back.hasFixedDuration = true; back.duration = .5f;
            }
            var calm = machine.AddState("Rest"); calm.motion = rest; machine.defaultState = calm;
            if (!seated)
            {
                Add(machine, calm, "Talk", talk, false); Add(machine, calm, "Listen", Take("Cold Listening", films + "Listening Idle.fbx", false), true);
                Add(machine, calm, "Look", Take("Cold Looking", ninja + "LookingAround.fbx", false), true); Add(machine, calm, "Shift", Take("Cold Shifting", ninja + "Impatient.fbx", false), true);
            }
            AnimatorStateMachine Layer(string title, AvatarMask mask)
            {
                var own = new AnimatorStateMachine { name = title, hideFlags = HideFlags.HideInHierarchy }; AssetDatabase.AddObjectToAsset(own, controller);
                controller.AddLayer(new AnimatorControllerLayer { name = title, avatarMask = mask, defaultWeight = 1, blendingMode = AnimatorLayerBlendingMode.Override, stateMachine = own }); return own;
            }
            if (seated) { var upper = Layer("Arms", arms); upper.defaultState = upper.AddState("Rest"); Add(upper, upper.defaultState, "Talk", talk, false); }
            var top = Layer("Head", head); top.defaultState = top.AddState("Rest"); Add(top, top.defaultState, "Nod", nod, true); Add(top, top.defaultState, "Shake", shake, true);
            EditorUtility.SetDirty(controller); return controller;
        }
        static Animator Actor(GameObject body, RuntimeAnimatorController motion)
        {
            var animator = body.GetComponentInChildren<Animator>(true); animator.runtimeAnimatorController = null;
            CharacterVisualScale.FitStanding(body.transform, animator, body.GetComponentsInChildren<Renderer>(), Tall, Current.position.y);
            animator.runtimeAnimatorController = motion; animator.applyRootMotion = false; animator.enabled = true; animator.fireEvents = false; animator.updateMode = AnimatorUpdateMode.UnscaledTime; animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            Strike(animator, .05f); return animator;
        }
        /// <summary>Poses a figure from its clip. An Animator in a scene that is not playing does not always do it.</summary>
        static void Strike(Animator animator, float time)
        {
            var made = animator.runtimeAnimatorController as AnimatorController; var clip = made != null ? (AnimationClip)made.layers[0].stateMachine.defaultState.motion : animator.runtimeAnimatorController.animationClips[0]; var root = animator.transform; Vector3 at = root.localPosition, size = root.localScale; var turn = root.localRotation;
            clip.SampleAnimation(animator.gameObject, Mathf.Repeat(time, clip.length)); root.localPosition = at; root.localRotation = turn; root.localScale = size;
        }
        static Animator Person(ColdStage stage, string id, float x, float z, float turn, RuntimeAnimatorController motion, bool seated)
        {
            var entry = AssetDatabase.LoadAssetAtPath<PlayableCharacterCatalog>("Assets/Resources/PlayableCharacters.asset").characters.First(item => item.id == id);
            var body = Place(stage, AssetDatabase.GetAssetPath(entry.model), Vector3.zero, turn); body.name = entry.displayName; var animator = Actor(body, motion);
            // Boots on the ground, whatever the pose does.
            float sole = SixPathStudios.BundlesUI.BundleShopPreview.LowestVertex(body); if (!float.IsInfinity(sole)) body.transform.position += Vector3.up * (stage.transform.position.y - sole);
            var hips = stage.transform.InverseTransformPoint(animator.GetBoneTransform(HumanBodyBones.Hips).position); body.transform.localPosition += new Vector3(x - hips.x, 0, z - hips.z);
            report.AppendLine(entry.displayName + " hips " + hips.y.ToString("F2")); if (!seated) return animator;
            int number = Mathf.Abs(id.Length * 7 + id[0]) % 2; var crate = Place(stage, number == 0 ? "Assets/PolygonMilitary/Prefabs/Props/Military/SM_Prop_Crate_Ammo_01.prefab" : "Assets/PolygonMilitary/Prefabs/Props/SM_Prop_Crate_Wood_01.prefab", Vector3.zero, turn);
            crate.name = "Seat"; var size = Area(crate).size; crate.transform.localRotation = Quaternion.identity; size = Area(crate).size;
            float back = .5f, wide = .85f; bool longZ = size.z > size.x; crate.transform.localScale = Vector3.Scale(crate.transform.localScale, longZ ? new Vector3(back / size.x, Seat / size.y, wide / size.z) : new Vector3(wide / size.x, Seat / size.y, back / size.z));
            crate.transform.localRotation = Quaternion.Euler(0, turn + (longZ ? 90 : 0), 0); var middle = Area(crate).center;
            var want = stage.transform.TransformPoint(new Vector3(x, 0, z) - Quaternion.Euler(0, turn, 0) * Vector3.forward * .06f); crate.transform.position += new Vector3(want.x - middle.x, stage.transform.position.y - Area(crate).min.y, want.z - middle.z); return animator;
        }
        static void Guard(ColdStage stage, RuntimeAnimatorController walk, float x0, float z0, float x1, float z1, float offset)
        {
            var post = new GameObject("Guard").transform; post.SetParent(stage.transform, false);
            var body = Place(stage, "Assets/Prefabs/Terrorist.prefab", Vector3.zero, 0); body.name = "Body"; var animator = body.GetComponentInChildren<Animator>(true); var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            foreach (var part in body.GetComponentsInChildren<MeshRenderer>(true)) if (!part.transform.IsChildOf(hips) || part.name.ToLowerInvariant().Contains("minimap") || !part.gameObject.activeInHierarchy) Object.DestroyImmediate(part);
            animator = Actor(body, walk); body.transform.SetParent(post, false); body.transform.localPosition = new Vector3(0, body.transform.localPosition.y, 0);
            float sole = SixPathStudios.BundlesUI.BundleShopPreview.LowestVertex(body); if (!float.IsInfinity(sole)) body.transform.position += Vector3.up * (stage.transform.position.y - sole);
            var patrol = post.gameObject.AddComponent<ColdPatrol>(); patrol.from = new Vector3(x0, 0, z0); patrol.to = new Vector3(x1, 0, z1); patrol.offset = offset; patrol.Pose(offset);
            var beam = new GameObject("Flashlight", typeof(MeshFilter), typeof(MeshRenderer)); beam.transform.SetParent(post, false); beam.transform.localPosition = new Vector3(.1f, 1.25f, .45f); beam.transform.localRotation = Quaternion.Euler(9, 0, 0);
            beam.GetComponent<MeshFilter>().sharedMesh = Cone(); var look = beam.GetComponent<MeshRenderer>(); look.sharedMaterial = Soft("Cold Beam", null); look.shadowCastingMode = ShadowCastingMode.Off; look.receiveShadows = false;
        }

        // ---------------------------------------------------------------- fire, sky, glow, title

        static T Save<T>(T item, string file) where T : Object
        {
            string path = Parts + "/" + file; var old = AssetDatabase.LoadAssetAtPath<T>(path); if (old == null) { AssetDatabase.CreateAsset(item, path); return item; }
            // Keeps the file's id, so prefabs that already use it stay linked.
            if (old is Mesh kept && item is Mesh made) { kept.Clear(); EditorUtility.CopySerialized(made, kept); } else EditorUtility.CopySerialized(item, old);
            Object.DestroyImmediate(item); EditorUtility.SetDirty(old); return old;
        }
        static Texture2D Drawn(string name, int width, int height, Func<float, float, Color> paint)
        {
            string path = Parts + "/" + name + ".png"; var picture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            for (int y = 0; y < height; y++) for (int x = 0; x < width; x++) picture.SetPixel(x, y, paint((x + .5f) / width, (y + .5f) / height));
            File.WriteAllBytes(path, picture.EncodeToPNG()); Object.DestroyImmediate(picture); AssetDatabase.ImportAsset(path);
            var import = (TextureImporter)AssetImporter.GetAtPath(path); if (import.wrapMode != TextureWrapMode.Clamp || import.mipmapEnabled) { import.wrapMode = TextureWrapMode.Clamp; import.mipmapEnabled = false; import.alphaIsTransparency = true; import.textureCompression = TextureImporterCompression.Uncompressed; import.SaveAndReimport(); }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        /// <summary>A see-through material that ignores light and fog.</summary>
        static Material Soft(string name, Texture picture, int queue = 3000)
        {
            string path = Parts + "/" + name + ".mat"; var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null) { material = new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default")); AssetDatabase.CreateAsset(material, path); }
            if (picture != null) material.mainTexture = picture; material.renderQueue = queue; EditorUtility.SetDirty(material); return material;
        }
        /// <summary>The level's pale ground reads as snow at night, so the menus use the warm earth from the pictures.</summary>
        static Material Ground()
        {
            string path = Parts + "/Cold Ground.mat"; var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null) { material = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(material, path); }
            material.SetColor("_BaseColor", ColdTheme.Hex("#8E6B4B")); material.SetFloat("_Smoothness", 0); material.SetFloat("_SpecularHighlights", 0); material.EnableKeyword("_SPECULARHIGHLIGHTS_OFF"); EditorUtility.SetDirty(material); return material;
        }
        static Texture2D Dot() => Drawn("Cold Dot", 64, 64, (x, y) => { float far = Mathf.Clamp01(1 - new Vector2(x - .5f, y - .5f).magnitude * 2); return new Color(1, 1, 1, far * far); });
        static Mesh Sheet(string name, float width, float height, Color tint)
        {
            var mesh = new Mesh { name = name }; float x = width / 2, y = height / 2; mesh.vertices = new[] { new Vector3(-x, -y), new Vector3(x, -y), new Vector3(x, y), new Vector3(-x, y) };
            mesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }; mesh.colors = Enumerable.Repeat(tint, 4).ToArray(); mesh.normals = Enumerable.Repeat(Vector3.back, 4).ToArray(); mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 }; mesh.RecalculateBounds(); return Save(mesh, name + ".asset");
        }
        static MeshRenderer Show(ColdStage stage, string name, Mesh mesh, Material material, Vector3 at)
        {
            var item = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)); item.transform.SetParent(stage.transform, false); item.transform.localPosition = at; item.transform.localRotation = Quaternion.LookRotation(at - stage.eye);
            item.GetComponent<MeshFilter>().sharedMesh = mesh; var look = item.GetComponent<MeshRenderer>(); look.sharedMaterial = material; look.shadowCastingMode = ShadowCastingMode.Off; look.receiveShadows = false; return look;
        }
        static void Glow(ColdStage stage, string name, Vector3 at, float size, Color tint) => Show(stage, name, Sheet(stage.name + " " + name, size, size, tint), Soft("Cold Glow", Dot()), at);
        static void Sky(ColdStage stage, string top, string low)
        {
            Color high = ColdTheme.Hex(top), near = ColdTheme.Hex(low); var picture = Drawn("Cold Night Sky", 4, 128, (x, y) => Color.Lerp(near, high, Mathf.SmoothStep(0, 1, (y - .5f) * 3.2f)));
            var away = (stage.target - stage.eye).normalized; away.y = 0; Show(stage, "Sky", Sheet(stage.name + " Sky", 220, 90, Color.white), Soft("Cold Sky", picture, 2501), new Vector3(stage.eye.x, stage.eye.y, stage.eye.z) + away.normalized * 62).transform.localRotation = Quaternion.LookRotation(away);
        }
        static Mesh Cone()
        {
            const int sides = 20; const float far = 4.2f, near = .04f, wide = .8f; var at = new List<Vector3>(); var tint = new List<Color>(); var index = new List<int>();
            for (int i = 0; i <= sides; i++)
            {
                float angle = i * Mathf.PI * 2 / sides; var side = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)); at.Add(side * near); tint.Add(new Color(1, .93f, .78f, .1f)); at.Add(side * wide + Vector3.forward * far); tint.Add(new Color(1, .93f, .78f, 0));
                if (i < sides) { int first = i * 2; index.AddRange(new[] { first, first + 1, first + 2, first + 2, first + 1, first + 3 }); }
            }
            var mesh = new Mesh { name = "Cold Flashlight" }; mesh.SetVertices(at); mesh.SetColors(tint); mesh.SetUVs(0, Enumerable.Repeat(Vector2.one * .5f, at.Count).ToList()); mesh.SetTriangles(index, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds(); return Save(mesh, "Cold Flashlight.asset");
        }
        /// <summary>A ring of stones with crossed logs, low enough that nobody sits hidden behind it.</summary>
        static void Hearth(ColdStage stage)
        {
            for (int i = 0; i < 11; i++)
            {
                float angle = i * Mathf.PI * 2 / 11; var stone = Place(stage, "Assets/Lowpoly Style/Tropical Islands/Prefabs/RockGrey" + (i % 2 + 1) + ".prefab", new Vector3(Mathf.Sin(angle) * .47f, 0, Mathf.Cos(angle) * .47f), i * 67);
                stone.name = "Stone"; Fit(stone, .25f + i % 3 * .03f, 0); stone.transform.position += Vector3.down * .02f;
            }
            var bark = Bark();
            for (int i = 0; i < 5; i++)
            {
                var log = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Object.DestroyImmediate(log.GetComponent<Collider>()); log.name = "Log"; SceneManager.MoveGameObjectToScene(log, stage.gameObject.scene); log.transform.SetParent(stage.transform, false);
                var turn = Quaternion.Euler(0, i * 72 + 15, 0); log.transform.localRotation = turn * Quaternion.Euler(62, 0, 0); log.transform.localPosition = turn * new Vector3(0, .13f, -.15f); log.transform.localScale = new Vector3(.085f, .24f, .085f); log.GetComponent<MeshRenderer>().sharedMaterial = bark;
            }
        }
        static Material Bark()
        {
            string path = Parts + "/Cold Bark.mat"; var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null) { material = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(material, path); }
            material.SetColor("_BaseColor", ColdTheme.Hex("#4A2C1A")); material.SetFloat("_Smoothness", 0); EditorUtility.SetDirty(material); return material;
        }
        static void Flames(ColdStage stage)
        {
            Glow(stage, "Fire glow", new Vector3(0, .55f, .2f), 2.6f, new Color(1, .5f, .16f, .32f));
            var flame = Drawn("Cold Flame", 64, 64, (x, y) => { float wide = Mathf.Lerp(.42f, .04f, Mathf.Pow(y, 1.4f)) * Mathf.SmoothStep(0, 1, y * 5 + .25f), edge = Mathf.Clamp01((wide - Mathf.Abs(x - .5f)) * 11); return new Color(1, 1, 1, edge); });
            Color Hot(string code, float alpha) { var color = ColdTheme.Hex(code); color.a = alpha; return color; }
            Gradient Over(params (string code, float alpha, float time)[] keys)
            {
                var fade = new Gradient(); fade.SetKeys(keys.Select(key => new GradientColorKey(Hot(key.code, 1), key.time)).ToArray(), keys.Select(key => new GradientAlphaKey(key.alpha, key.time)).ToArray()); return fade;
            }
            var fire = Particles(stage, "Flames", Soft("Cold Flame", flame, 3001), 34, .8f, .8f, .4f, .17f, 60);
            var size = fire.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, .55f), new Keyframe(.25f, 1), new Keyframe(1, .12f)));
            var shade = fire.colorOverLifetime; shade.enabled = true; shade.color = Over(("#FFF3B0", 0, 0), ("#FFE27A", .95f, .15f), ("#FF9A30", .85f, .5f), ("#E8441A", 0, 1)); fire.transform.localPosition = new Vector3(0, .16f, 0);
            var look = fire.GetComponent<ParticleSystemRenderer>(); look.pivot = new Vector3(0, .35f, 0);
            var sparks = Particles(stage, "Sparks", Soft("Cold Glow", null), 7, 2.6f, 1.1f, .035f, .3f, 30); shade = sparks.colorOverLifetime; shade.enabled = true; shade.color = Over(("#FFD98A", 1, 0), ("#FF8A30", .9f, .7f), ("#FF5A1A", 0, 1));
            var drift = sparks.noise; drift.enabled = true; drift.strength = .35f; drift.frequency = .7f; sparks.transform.localPosition = new Vector3(0, .5f, 0);
        }
        static ParticleSystem Particles(ColdStage stage, string name, Material material, float rate, float life, float rise, float size, float spread, int most)
        {
            var system = new GameObject(name).AddComponent<ParticleSystem>(); system.transform.SetParent(stage.transform, false); system.transform.localRotation = Quaternion.Euler(-90, 0, 0); system.Stop();
            var main = system.main; main.loop = true; main.prewarm = true; main.useUnscaledTime = true; main.startLifetime = new ParticleSystem.MinMaxCurve(life * .7f, life * 1.2f); main.startSpeed = new ParticleSystem.MinMaxCurve(rise * .7f, rise * 1.3f);
            main.startSize = new ParticleSystem.MinMaxCurve(size * .6f, size * 1.15f); main.maxParticles = most; main.simulationSpace = ParticleSystemSimulationSpace.Local; main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var emit = system.emission; emit.rateOverTime = rate; var shape = system.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 7; shape.radius = spread;
            var look = system.GetComponent<ParticleSystemRenderer>(); look.sharedMaterial = material; look.shadowCastingMode = ShadowCastingMode.Off; look.receiveShadows = false; return system;
        }

        /// <summary>Finds the container wall left of the subject by looking for it, and hangs the title on it.</summary>
        static void WallTitle(ColdStage stage, Mesh walls)
        {
            var eye = new GameObject("Eye").AddComponent<Camera>(); eye.transform.SetParent(stage.transform, false); eye.nearClipPlane = .1f; eye.farClipPlane = 60; stage.Aim(eye, 1688f / 780, 0); var back = (eye.projectionMatrix * eye.worldToCameraMatrix).inverse;
            var hits = new List<Vector3>();
            foreach (float across in new[] { .06f, .1f, .14f, .18f, .22f, .26f, .3f })
            {
                Vector3 near = back.MultiplyPoint(new Vector3(across * 2 - 1, .25f, -1)), far = back.MultiplyPoint(new Vector3(across * 2 - 1, .25f, 1));
                if (Strike(walls, stage.transform.InverseTransformPoint(near), stage.transform.InverseTransformPoint(far) - stage.transform.InverseTransformPoint(near), out var point)) { hits.Add(point); report.AppendLine("wall " + across + " " + point.ToString("F2")); }
            }
            Object.DestroyImmediate(eye.gameObject);
            if (hits.Count < 2) { report.AppendLine("No wall found for the title"); hits = new List<Vector3> { new Vector3(3, 1.6f, 1), new Vector3(1.6f, 1.6f, -2) }; }
            Vector3 along = hits[hits.Count - 1] - hits[0]; along.y = 0; along.Normalize(); var face = Vector3.Cross(Vector3.up, along); if (Vector3.Dot(face, stage.eye - hits[0]) < 0) face = -face;
            float forward = hits.Max(point => Vector3.Dot(point, face)) + .03f; var root = new GameObject("Wall title").transform; root.SetParent(stage.transform, false); root.localRotation = Quaternion.LookRotation(-face, Vector3.up);
            // Starts just inside the left edge of the picture and runs along the wall.
            var start = hits[0]; start += face * (forward - Vector3.Dot(start, face)); start.y = 0; root.localPosition = start; stage.titleRoot = root.gameObject; report.AppendLine("title at " + start.ToString("F2") + " facing " + face.ToString("F2"));
            var cream = ColdTheme.Hex("#FFF0D2"); stage.title = Words(root, "Name", ColdScreenBuilder.FontFor(800, true), cream, 4.2f, new Vector3(1.3f, 1.88f, 0), new Vector2(2.6f, 1.2f), true);
            stage.title.lineSpacing = -22; stage.detail = Words(root, "Detail", ColdScreenBuilder.FontFor(600, false), cream, 1.5f, new Vector3(1.05f, 1.2f, 0), new Vector2(2.1f, 1), false);
            var bar = new GameObject("Bar", typeof(MeshFilter), typeof(MeshRenderer)); bar.transform.SetParent(root, false); bar.transform.localPosition = new Vector3(.36f, 1.3f, 0); bar.GetComponent<MeshFilter>().sharedMesh = Bar(); var look = bar.GetComponent<MeshRenderer>(); look.sharedMaterial = Soft("Cold Beam", null); look.shadowCastingMode = ShadowCastingMode.Off; stage.titleBar = bar.transform; stage.titleRoot.SetActive(false);
        }
        static TMP_Text Words(Transform root, string name, TMP_FontAsset font, Color color, float size, Vector3 at, Vector2 area, bool shrink)
        {
            var text = new GameObject(name).AddComponent<TextMeshPro>(); text.transform.SetParent(root, false); text.rectTransform.pivot = new Vector2(.5f, 1); text.rectTransform.sizeDelta = area; text.transform.localPosition = at;
            text.font = font; text.color = color; text.fontSize = size; text.alignment = TextAlignmentOptions.TopLeft; text.textWrappingMode = TextWrappingModes.Normal; if (shrink) { text.enableAutoSizing = true; text.fontSizeMin = 2; text.fontSizeMax = size; }
            text.text = name; var look = text.GetComponent<MeshRenderer>(); look.shadowCastingMode = ShadowCastingMode.Off; look.receiveShadows = false; return text;
        }
        static Mesh Bar()
        {
            var mesh = new Mesh { name = "Cold Title Bar" }; const float half = .36f, thick = .022f, slant = .02f; var yellow = ColdTheme.Yellow;
            mesh.vertices = new[] { new Vector3(-half - slant, -thick), new Vector3(half - slant, -thick), new Vector3(half + slant, thick), new Vector3(-half + slant, thick) }; mesh.uv = Enumerable.Repeat(Vector2.one * .5f, 4).ToArray(); mesh.colors = Enumerable.Repeat(yellow, 4).ToArray(); mesh.normals = Enumerable.Repeat(Vector3.back, 4).ToArray(); mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 }; mesh.RecalculateBounds(); return Save(mesh, "Cold Title Bar.asset");
        }
        static bool Strike(Mesh mesh, Vector3 from, Vector3 ray, out Vector3 point)
        {
            var at = mesh.vertices; var index = mesh.triangles; float best = 1; bool found = false;
            for (int i = 0; i < index.Length; i += 3)
            {
                Vector3 a = at[index[i]], ab = at[index[i + 1]] - a, ac = at[index[i + 2]] - a, p = Vector3.Cross(ray, ac); float det = Vector3.Dot(ab, p); if (Mathf.Abs(det) < 1e-9f) continue;
                Vector3 to = from - a; float u = Vector3.Dot(to, p) / det; if (u < 0 || u > 1) continue; var q = Vector3.Cross(to, ab); float v = Vector3.Dot(ray, q) / det; if (v < 0 || u + v > 1) continue;
                float t = Vector3.Dot(ac, q) / det; if (t > 0 && t < best) { best = t; found = true; }
            }
            point = from + ray * best; return found;
        }

        // ---------------------------------------------------------------- one small picture of each operative, all lit the same

        static void Portraits()
        {
            const string folder = "Assets/ColdStateUI/Images/Portraits"; const int size = 256; const float tall = .66f, away = 2.4f; Directory.CreateDirectory(folder);
            var scene = EditorSceneManager.NewPreviewScene(); var before = Current; var active = RenderTexture.active; var target = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; var pixels = new Texture2D(size, size, TextureFormat.RGBA32, false); var files = new List<string>();
            var stage = new GameObject("Portraits").AddComponent<ColdStage>(); SceneManager.MoveGameObjectToScene(stage.gameObject, scene); Current = stage.transform; stage.ambient = new Color(.2f, .18f, .18f);
            Moon(stage, new Vector3(-2, 2.4f, 4), "#FFDFB8", 1.5f); Moon(stage, new Vector3(3, 2, -3), "#FFA868", .9f);
            var eye = new GameObject("Portrait Camera").AddComponent<Camera>(); eye.transform.SetParent(stage.transform, false); eye.scene = scene; eye.clearFlags = CameraClearFlags.SolidColor; eye.backgroundColor = Color.clear; eye.nearClipPlane = .1f; eye.farClipPlane = 10; eye.allowHDR = false; eye.targetTexture = target; eye.fieldOfView = Mathf.Atan(tall * .5f / away) * 2 * Mathf.Rad2Deg;
            Unsupported.SetOverrideLightingSettings(scene);
            try
            {
                RenderSettings.fog = false; RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = stage.ambient; RenderSettings.skybox = null;
                foreach (var entry in AssetDatabase.LoadAssetAtPath<PlayableCharacterCatalog>("Assets/Resources/PlayableCharacters.asset").characters)
                {
                    var body = Place(stage, AssetDatabase.GetAssetPath(entry.model), Vector3.zero, 0); var animator = Actor(body, Find("BundlePreviewIdle")); stage.Adopt(body);
                    var middle = animator.GetBoneTransform(HumanBodyBones.Head).position + Vector3.up * .05f; eye.transform.position = middle + Vector3.forward * away; eye.transform.rotation = Quaternion.LookRotation(Vector3.back);
                    eye.Render(); RenderTexture.active = target; pixels.ReadPixels(new Rect(0, 0, size, size), 0, 0); pixels.Apply(); string file = folder + "/" + entry.id + ".png"; File.WriteAllBytes(file, pixels.EncodeToPNG()); files.Add(file); Object.DestroyImmediate(body);
                }
            }
            finally { Unsupported.RestoreOverrideLightingSettings(); RenderTexture.active = active; eye.targetTexture = null; Current = before; Object.DestroyImmediate(target); Object.DestroyImmediate(pixels); EditorSceneManager.ClosePreviewScene(scene); }
            foreach (string file in files)
            {
                AssetDatabase.ImportAsset(file); var import = (TextureImporter)AssetImporter.GetAtPath(file); if (import.alphaIsTransparency && !import.mipmapEnabled) continue;
                import.alphaIsTransparency = true; import.mipmapEnabled = false; import.wrapMode = TextureWrapMode.Clamp; import.SaveAndReimport();
            }
            ColdKitBuilder.Ensure();
        }

        // ---------------------------------------------------------------- the picture used to compare with the stills

        static void Picture(ColdStage stage, Scene scene, string name)
        {
            var eye = new GameObject("Picture Camera").AddComponent<Camera>(); SceneManager.MoveGameObjectToScene(eye.gameObject, scene); eye.transform.SetParent(stage.transform, false); eye.scene = scene; eye.cullingMask = ColdStage.Mask; eye.clearFlags = CameraClearFlags.SolidColor; eye.backgroundColor = stage.sky; eye.nearClipPlane = .1f; eye.farClipPlane = Mathf.Max(60, stage.fogEnd * 1.6f); eye.allowHDR = false;
            var target = new RenderTexture(1688, 780, 24) { antiAliasing = 2 }; var pixels = new Texture2D(1688, 780, TextureFormat.RGB24, false); var active = RenderTexture.active; GameObject model = null;
            if (stage.titleRoot != null) { stage.SetTitle("Larynx Labyrinth", "Find out who the food in D-17 is for, then leave the island by sea."); var entry = AssetDatabase.LoadAssetAtPath<PlayableCharacterCatalog>("Assets/Resources/PlayableCharacters.asset").characters[0]; model = Place(stage, AssetDatabase.GetAssetPath(entry.model), Vector3.zero, 0); Actor(model, Find("BundlePreviewIdle")); }
            stage.Adopt(stage.gameObject); int person = 0; foreach (var animator in stage.GetComponentsInChildren<Animator>()) Strike(animator, person++ * .9f); foreach (var system in stage.GetComponentsInChildren<ParticleSystem>()) if (system.transform.parent == stage.transform) system.Simulate(3, true, true);
            Unsupported.SetOverrideLightingSettings(scene);
            try
            {
                RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = stage.fog; RenderSettings.fogStartDistance = stage.fogStart; RenderSettings.fogEndDistance = stage.fogEnd; RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = stage.ambient; RenderSettings.skybox = null;
                eye.targetTexture = target; stage.Aim(eye, 1688f / 780, 0); eye.Render(); RenderTexture.active = target; pixels.ReadPixels(new Rect(0, 0, 1688, 780), 0, 0); pixels.Apply(); File.WriteAllBytes("Logs/cold-state/stage-" + name + ".png", pixels.EncodeToPNG()); eye.targetTexture = null;
            }
            finally { Unsupported.RestoreOverrideLightingSettings(); RenderTexture.active = active; Object.DestroyImmediate(target); Object.DestroyImmediate(pixels); if (model != null) Object.DestroyImmediate(model); }
        }
    }
}
