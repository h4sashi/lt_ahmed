using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

// Rebuilds the exported AORTIC ARSENAL colliders without running level scripts.
public static class AorticCameraValidation
{
    [Serializable] public class Snapshot
    {
        public List<Shape> colliders;
        public List<Actor> actors;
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
    [Serializable] public class Actor
    {
        public string name;
        public Vector3 position, scale;
        public Quaternion rotation;
        public bool player;
        public float baseOffset;
    }

    static readonly string[] pairs = {
        "Paired_Knife_Stealth_GrabFlipStab", "Paired_H2H_Stealth_GrabFlipHeadStomp",
        "Paired_H2H_Stealth_ReverseDDT", "Paired_Knife_Stealth_SpinStab", "Paired_H2H_Stealth_NeckBreak",
        "Paired_H2H_Stealth_KarateChopKO", "Paired_H2H_Stealth_SleeperChoke", "Paired_Knife_Stealth_ClavicleStabDown"
    };
    static readonly MethodInfo updateShot = typeof(TakedownCamera).GetMethod("UpdateShot", BindingFlags.Instance | BindingFlags.NonPublic);
    static Snapshot snapshot;
    static bool ready;
    static string error;
    static readonly HashSet<Collider> physicalColliders = new HashSet<Collider>();

    public static void Run()
    {
        Application.logMessageReceived += (message, stack, type) => {
            if (type == LogType.Exception || type == LogType.Error) error = message + "\n" + stack;
        };
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        snapshot = JsonUtility.FromJson<Snapshot>(File.ReadAllText("Assets/Fixtures/AorticArsenal.json"));
        foreach (Shape shape in snapshot.colliders) CreateShape(shape);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void CreateShape(Shape shape)
    {
        var go = new GameObject(shape.name);
        go.layer = shape.layer;
        go.transform.SetPositionAndRotation(shape.position, shape.rotation);
        go.transform.localScale = shape.scale;
        if (shape.eventVolume) go.AddComponent<TriggerEvent>();
        if (shape.eventVolume && shape.visibleGeometry) go.AddComponent<MeshRenderer>();
        switch (shape.kind)
        {
            case "BoxCollider":
                var box = go.AddComponent<BoxCollider>(); box.center = shape.center; box.size = shape.size; break;
            case "CapsuleCollider":
                var capsule = go.AddComponent<CapsuleCollider>(); capsule.center = shape.center;
                capsule.radius = shape.radius; capsule.height = shape.height; capsule.direction = shape.direction; break;
            case "SphereCollider":
                var sphere = go.AddComponent<SphereCollider>(); sphere.center = shape.center; sphere.radius = shape.radius; break;
            case "MeshCollider":
                Mesh mesh = null;
                if (shape.mesh == "Library/unity default resources")
                {
                    var primitive = GameObject.CreatePrimitive(PrimitiveType.Plane);
                    mesh = primitive.GetComponent<MeshFilter>().sharedMesh;
                    Object.DestroyImmediate(primitive);
                }
                else
                    mesh = AssetDatabase.LoadAllAssetsAtPath(shape.mesh).OfType<Mesh>().FirstOrDefault(candidate => {
                        AssetDatabase.TryGetGUIDAndLocalFileIdentifier(candidate, out string guid, out long id);
                        return id == shape.meshId;
                    });
                if (mesh == null) throw new Exception("Missing source collision mesh: " + shape.mesh + " / " + shape.meshId);
                var collider = go.AddComponent<MeshCollider>(); collider.sharedMesh = mesh; collider.convex = shape.convex; break;
        }
        if (!shape.eventVolume || shape.visibleGeometry) physicalColliders.Add(go.GetComponent<Collider>());
    }

    static Animator CreateActor(string role)
    {
        var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/PolygonMilitary/Models/Characters.fbx"));
        go.name = role;
        var animator = go.GetComponent<Animator>() ?? go.AddComponent<Animator>();
        animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animation/" + role + "Anim.controller");
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        animator.applyRootMotion = false;
        animator.speed = 0;
        return animator;
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying || EditorApplication.isCompiling || ready) return;
        ready = true;
        try
        {
            if (error != null) throw new Exception(error);
            Physics.SyncTransforms();
            var navigation = AssetDatabase.LoadAssetAtPath<NavMeshData>("Assets/Scenes/AORTIC ARSENAL/NavMesh-Environment.asset");
            if (navigation != null) NavMesh.AddNavMeshData(navigation, new Vector3(60.3f, -0.7f, -90.5f), Quaternion.identity);
            var output = new GameObject("Main Camera").AddComponent<Camera>(); output.tag = "MainCamera"; output.aspect = 16f / 9f;
            var brain = output.gameObject.AddComponent<CinemachineBrain>();
            var gameplay = new GameObject("Gameplay Camera").AddComponent<CinemachineVirtualCamera>(); gameplay.Priority = 10;
            Animator attacker = CreateActor("player"), victim = CreateActor("enemy");
            var shot = attacker.gameObject.AddComponent<TakedownCamera>();
            var player = snapshot.actors.Single(actor => actor.player);
            attacker.transform.localScale = player.scale;
            attacker.gameObject.SetActive(false); victim.gameObject.SetActive(false);
            var attackerAgent = attacker.gameObject.AddComponent<NavMeshAgent>();
            var victimAgent = victim.gameObject.AddComponent<NavMeshAgent>();
            attackerAgent.baseOffset = player.baseOffset;
            attacker.transform.position = victim.transform.position = snapshot.actors.First(actor => !actor.player).position;
            attacker.gameObject.SetActive(true); victim.gameObject.SetActive(true);
            int attempts = 0, entered = 0, active = 0, overheadShots = 0;
            var rows = new List<string> { "actor,x,z,pair,opening,midpoint,finish,pitch,overhead" };
            foreach (Actor actor in snapshot.actors.Where(actor => !actor.player))
            {
                Vector3 standingPosition = actor.position;
                if (navigation != null && NavMesh.SamplePosition(actor.position, out var navHit, 3f, NavMesh.AllAreas))
                {
                    standingPosition = navHit.position;
                    Debug.Log("AORTIC NAV " + actor.name + " from=" + actor.position + " to=" + standingPosition);
                }
                victim.transform.localScale = actor.scale;
                if (!victimAgent.Warp(standingPosition)) throw new Exception("Victim failed to reach the real NavMesh");
                victim.transform.rotation = actor.rotation;
                Vector3 attackerPosition = standingPosition - actor.rotation * Vector3.forward * 0.7f;
                if (NavMesh.SamplePosition(attackerPosition, out var attackerHit, 2f, NavMesh.AllAreas)) attackerPosition = attackerHit.position;
                if (!attackerAgent.Warp(attackerPosition)) throw new Exception("Attacker failed to reach the real NavMesh");
                attacker.transform.rotation = actor.rotation;
                gameplay.transform.position = actor.position + new Vector3(0, 16, -12);
                gameplay.transform.LookAt(actor.position); brain.ManualUpdate();
                for (int pair = 0; pair < pairs.Length; pair++)
                {
                    shot.End();
                    PairedTakedown.SetAnimatorSelection(attacker, true, pair + 1);
                    PairedTakedown.SetAnimatorSelection(victim, true, pair + 1);
                    attacker.Play("Base Layer." + pairs[pair] + "_Att", 0, 0); attacker.Update(0);
                    victim.Play("Base Layer." + pairs[pair] + "_Vic", 0, 0); victim.Update(0);
                    Physics.SyncTransforms();
                    shot.Begin(attacker, victim, pair == 1 ? TakedownCameraAngle.Elevated : TakedownCameraAngle.Standard);
                    bool opening = shot.IsActive, middle = false, finish = false;
                    bool usedOverhead = shot.IsOverheadFallback;
                    if (opening) entered++;
                    float pitch = shot.VirtualCamera != null ? shot.VirtualCamera.transform.eulerAngles.x : -1;
                    foreach (float progress in new[] { 0.5f, 0.9f })
                    {
                        if (!shot.IsActive) break;
                        attacker.Play("Base Layer." + pairs[pair] + "_Att", 0, progress); attacker.Update(0);
                        victim.Play("Base Layer." + pairs[pair] + "_Vic", 0, progress); victim.Update(0);
                        updateShot.Invoke(shot, new object[] { true });
                        usedOverhead |= shot.IsOverheadFallback;
                        if (!shot.IsActive)
                        {
                            Debug.Log("AORTIC LOST " + actor.name + " " + pairs[pair] + " progress=" + progress +
                                "; attacker root=" + attacker.transform.position + "; victim root=" + victim.transform.position);
                            foreach (var animator in new[] { attacker, victim })
                            foreach (var bone in new[] { HumanBodyBones.Head, HumanBodyBones.Hips, HumanBodyBones.LeftHand,
                                HumanBodyBones.RightHand, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot })
                            {
                                Vector3 target = animator.GetBoneTransform(bone).position;
                                Vector3 delta = target - shot.VirtualCamera.transform.position;
                                foreach (var hit in Physics.RaycastAll(shot.VirtualCamera.transform.position, delta.normalized, delta.magnitude - 0.04f, ~0, QueryTriggerInteraction.Ignore))
                                    if (!hit.collider.TryGetComponent<TriggerEvent>(out _))
                                        Debug.Log("AORTIC BLOCKED " + animator.name + " " + bone + "=" + target.ToString("F3") +
                                            " by=" + hit.collider.name + " hit=" + hit.point.ToString("F3") + " normal=" + hit.normal);
                            }
                        }
                        if (progress < 0.6f) middle = shot.IsActive; else finish = shot.IsActive;
                        if (shot.IsActive && Physics.OverlapSphere(shot.VirtualCamera.transform.position, 0.17f, ~0,
                            QueryTriggerInteraction.Ignore).Any(collider => physicalColliders.Contains(collider)))
                            throw new Exception("The cinematic entered real scene geometry: " + actor.name + " " + pairs[pair]);
                    }
                    attempts++;
                    if (opening && middle && finish) active++;
                    if (usedOverhead) overheadShots++;
                    rows.Add(actor.name + "," + actor.position.x + "," + actor.position.z + "," + pairs[pair] + "," + opening + "," + middle + "," + finish + "," + pitch + "," + usedOverhead);
                }
            }
            // Exercise scene teardown while the last shot still owns its actor
            // references. A destroyed victim must not break safe camera release.
            Object.DestroyImmediate(victim.gameObject);
            shot.End();
            if (shot.IsActive) throw new Exception("The cinematic stayed active after removing its victim");
            if (error != null) throw new Exception(error);
            File.WriteAllLines("/private/tmp/lt-ahmed-aortic-camera-cases.csv", rows);
            File.WriteAllText("/private/tmp/lt-ahmed-aortic-camera-result.txt", entered + "/" + attempts +
                " cinematic entries; " + active + "/" + attempts + " retained through sampled poses; " + overheadShots +
                " overhead fallbacks; active camera poses clear of real geometry\n");
            if (entered != attempts) throw new Exception("Some source-scene takedowns failed to enter their cinematic: " + entered + "/" + attempts);
            Debug.Log("AORTIC CAMERA RESULT: " + entered + "/" + attempts + " entries; " + active + "/" + attempts +
                " retained; overhead=" + overheadShots);
            EditorApplication.Exit(0);
        }
        catch (Exception exception)
        {
            File.WriteAllText("/private/tmp/lt-ahmed-aortic-camera-result.txt", exception.ToString());
            Debug.LogException(exception); EditorApplication.Exit(1);
        }
    }
}
