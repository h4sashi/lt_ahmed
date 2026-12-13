using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// Copy into Assets/Editor in Tools/prepare_mission_design_validation.py's clone.
// Samples the real roster, meshes, humanoid clips and final takedown contact solve.
public static class HandWeaponGripValidation
{
    static readonly List<string> results = new List<string>();
    static int samples;
    static float worstPosition, worstAngle, worstScale;
    static readonly string[] Pairs = {
        "Paired_Knife_Stealth_GrabFlipStab", "Paired_Knife_Stealth_SpinStab", "Paired_Knife_Stealth_ClavicleStabDown"
    };
    static void Check(bool valid, string message)
    {
        if (!valid) throw new Exception(message);
        results.Add("PASS: " + message);
    }

    public static void Run()
    {
        try
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            HandWeaponGripSetup.Build();
            var catalog = Resources.Load<HandWeaponGripCatalog>(HandWeaponGripCatalog.ResourcePath);
            var roster = Resources.Load<PlayableCharacterCatalog>(PlayableCharacterCatalog.ResourcePath);
            Check(catalog != null && catalog.grips.Length == 9, "All nine selectable weapons have mesh-specific handle calibration");
            Check(roster != null && roster.characters.Length == 11, "All eleven playable characters are covered");
            var actor = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab"));
            actor.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var player = actor.GetComponent<PlayerScript>();
            var activator = actor.GetComponent<CharacterActivator>() ?? actor.AddComponent<CharacterActivator>();
            activator.catalog = roster;
            var selection = actor.GetComponent<WeaponActivator>();
            var sizes = selection.weapons.Select(w => w.weapon.transform.lossyScale).ToArray();
            var originals = selection.weapons.Select(w => w.weapon.transform).ToArray();
            var contact = actor.AddComponent<TakedownContact>();
            var enemy = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Terrorist.prefab"));
            var victim = enemy.GetComponent<Animator>();
            victim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animation/enemyAnim.controller");
            victim.Rebind();
            enemy.transform.position = Vector3.forward * .9f;
            // Bake render-only snapshots into a separate preview scene so the
            // built-in camera can render without unrelated URP gameplay effects.
            for (int character = 0; character < roster.characters.Length; character++)
            {
                contact.End();
                for (int w = 0; w < selection.weapons.Length; w++) selection.weapons[w].weapon.SetActive(w == 8);
                activator.ApplyCatalogCharacter(character);
                var animator = player.CharacterAnimator;
                var hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
                Check(selection.weapons.All(w => w.weapon != null && w.weapon.transform.parent == hand),
                    roster.characters[character].id + ": all complete weapon objects follow the active right hand");
                Check(selection.weapons.Select((w, i) => w.weapon.activeSelf == (i == 8)).All(v => v),
                    roster.characters[character].id + ": switching characters preserves equipped and unequipped visibility");
                for (int w = 0; w < selection.weapons.Length; w++)
                {
                    Check(selection.weapons[w].weapon.transform == originals[w], "Weapon object survives character switch: " + roster.characters[character].id + "/" + w);
                    worstScale = Mathf.Max(worstScale, Vector3.Distance(sizes[w], originals[w].lossyScale) / Mathf.Max(.0001f, sizes[w].magnitude));
                }

                foreach (string pair in Pairs)
                {
                    var definition = player.takedowns.Single(t => t.attackerState == pair + "_Att");
                    contact.Begin(animator, victim, definition);
                    for (int frame = 0; frame <= 24; frame++)
                    {
                        contact.RestoreAnimationPose();
                        float progress = frame / 24f;
                        animator.Play("Base Layer." + pair + "_Att", 0, progress);
                        victim.Play("Base Layer." + pair + "_Vic", 0, progress);
                        animator.Update(0f); victim.Update(0f);
                        contact.Apply();
                        if (!HandWeaponGrip.TryGetPalm(animator, out _, out var palm, out float length))
                            throw new Exception("Missing palm: " + roster.characters[character].id);
                        Vector3 expected = hand.position + palm * (catalog.palmOffset * length);
                        foreach (var weapon in selection.weapons)
                        {
                            if (!HandWeaponGrip.TryFind(weapon.weapon.transform, catalog, out var mesh, out var grip))
                                throw new Exception("Uncalibrated weapon: " + weapon.name);
                            Vector3 actual = mesh.transform.TransformPoint(grip.handle);
                            float error = Vector3.Distance(actual, expected);
                            float angle = Quaternion.Angle(palm * catalog.palmRotation, Quaternion.LookRotation(
                                mesh.transform.TransformVector(grip.bladeDirection), mesh.transform.TransformVector(grip.bladeNormal)));
                            worstPosition = Mathf.Max(worstPosition, error);
                            worstAngle = Mathf.Max(worstAngle, angle);
                            samples++;
                            if (error > .012f || angle > 2f)
                                throw new Exception(roster.characters[character].id + "/" + weapon.name + "/" + pair + "@" + progress +
                                    " handle error=" + error + " angle=" + angle);
                        }
                    }
                    contact.End();
                    Check(true, roster.characters[character].id + ": all nine grips stay in the palm through " + pair + " including contact IK");
                }
                // Capture every weapon on Ahmed; capture the dagger on every
                // rig, including centimetre-scaled Kenji/Kairo, for inspection.
                if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
                    for (int w = 0; w < selection.weapons.Length; w++)
                        if (character == 0 || w == 4)
                        {
                            foreach (var item in selection.weapons) item.weapon.SetActive(item == selection.weapons[w]);
                            animator.Play("Base Layer." + Pairs[0] + "_Att", 0, .78f); animator.Update(0f);
                            Capture(actor, animator, selection.weapons[w].weapon.transform, roster.characters[character].id + "-" + w);
                        }
            }
            Check(worstScale < .001f, "Weapon size stays stable through eleven consecutive character changes");
            Check(selection.weapons.Select((w, i) => w.weapon.transform == originals[i]).All(v => v), "No weapon is destroyed with a retired character model");
            Object.DestroyImmediate(actor); Object.DestroyImmediate(enemy);
            results.Add("PASS: " + samples + " animated grip samples; worst handle error " + worstPosition.ToString("F6") +
                "m, rotation error " + worstAngle.ToString("F4") + " degrees, relative scale drift " + worstScale.ToString("F6"));
            Finish(null);
        }
        catch (Exception e) { Finish(e); }
    }

    static void Capture(GameObject actor, Animator animator, Transform weapon, string name)
    {
        var scene = EditorSceneManager.NewPreviewScene();
        var objects = new List<GameObject>();
        var meshes = new List<Mesh>();
        var hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
        HandWeaponGrip.TryFind(weapon, Resources.Load<HandWeaponGripCatalog>(HandWeaponGripCatalog.ResourcePath), out var shape, out var grip);
        Vector3 centre = shape.transform.TransformPoint(grip.handle);
        Vector3 normal = shape.transform.TransformVector(grip.bladeNormal).normalized;
        Vector3 direction = shape.transform.TransformVector(grip.bladeDirection).normalized;
        var body = new Material(Shader.Find("Unlit/Color")) { color = new Color(.32f, .44f, .57f) };
        var blade = new Material(Shader.Find("Unlit/Color")) { color = new Color(1f, .55f, .12f) };
        try
        {
            foreach (var renderer in actor.GetComponentsInChildren<Renderer>())
            {
                if (!renderer.enabled || !renderer.gameObject.activeInHierarchy) continue;
                Mesh mesh;
                if (renderer is SkinnedMeshRenderer skin) { mesh = new Mesh(); skin.BakeMesh(mesh, true); meshes.Add(mesh); }
                else if (renderer.TryGetComponent(out MeshFilter filter)) mesh = filter.sharedMesh;
                else continue;
                if (mesh == null) continue;
                var part = new GameObject("Snapshot", typeof(MeshFilter), typeof(MeshRenderer));
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(part, scene);
                part.transform.SetPositionAndRotation(renderer.transform.position, renderer.transform.rotation);
                part.transform.localScale = renderer.transform.lossyScale;
                part.GetComponent<MeshFilter>().sharedMesh = mesh;
                part.GetComponent<MeshRenderer>().sharedMaterials = Enumerable.Repeat(
                    renderer.transform.IsChildOf(weapon) ? blade : body, mesh.subMeshCount).ToArray();
                objects.Add(part);
            }
            var cameraObject = new GameObject("Snapshot Camera", typeof(Camera));
            objects.Add(cameraObject);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(cameraObject, scene);
            var camera = cameraObject.GetComponent<Camera>();
            camera.scene = scene;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.93f, .95f, .98f);
            camera.orthographic = true; camera.orthographicSize = .42f;
            camera.nearClipPlane = .01f; camera.farClipPlane = 10f;
            camera.transform.position = centre + normal * 1.5f - direction * .2f;
            camera.transform.LookAt(centre, hand.position - animator.GetBoneTransform(HumanBodyBones.RightLowerArm).position);
            var target = RenderTexture.GetTemporary(640, 640, 24);
            camera.targetTexture = target;
            var prior = RenderTexture.active;
            var pipeline = GraphicsSettings.defaultRenderPipeline;
            var quality = QualitySettings.renderPipeline;
            GraphicsSettings.defaultRenderPipeline = null; QualitySettings.renderPipeline = null;
            camera.Render();
            GraphicsSettings.defaultRenderPipeline = pipeline; QualitySettings.renderPipeline = quality;
            RenderTexture.active = target;
            var texture = new Texture2D(640, 640, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, 640, 640), 0, 0); texture.Apply();
            Directory.CreateDirectory("/private/tmp/lt-ahmed-weapon-grip-captures");
            File.WriteAllBytes("/private/tmp/lt-ahmed-weapon-grip-captures/" + name + ".png", texture.EncodeToPNG());
            Object.DestroyImmediate(texture); RenderTexture.active = prior;
            camera.targetTexture = null; RenderTexture.ReleaseTemporary(target);
        }
        finally
        {
            foreach (var item in objects) Object.DestroyImmediate(item);
            foreach (var mesh in meshes) Object.DestroyImmediate(mesh);
            Object.DestroyImmediate(body); Object.DestroyImmediate(blade);
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    static void Finish(Exception error)
    {
        File.WriteAllText("/private/tmp/lt-ahmed-weapon-grip-result.txt", string.Join("\n", results) + "\n" +
            (error == null ? "PASS: hand weapon alignment" : "FAIL: " + error));
        if (error != null) Debug.LogException(error);
        EditorApplication.Exit(error == null ? 0 : 1);
    }
}
