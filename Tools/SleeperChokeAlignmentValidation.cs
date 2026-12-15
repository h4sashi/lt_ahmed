using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Anatomical checks use distances to both arm segments, independently of the
// solver's contact point. Run in the disposable real-animation Unity project.
public static class SleeperChokeAlignmentValidation
{
    const string Output = "/private/tmp/lt-ahmed-choke-alignment.txt";
    static int checks, samples, cases, endingSamples;
    static float worstGap, worstGrip, worstTilt;
    static float worstHeadStep, worstHeadAcceleration;
    static void Check(bool condition, string message) { if (!condition) throw new Exception(message); checks++; }
    static Vector3 Bone(Animator a, HumanBodyBones bone) => a.GetBoneTransform(bone).position;
    static float Foot(Animator a) => Mathf.Min(Bone(a, HumanBodyBones.LeftFoot).y, Bone(a, HumanBodyBones.RightFoot).y);
    static float SegmentDistance(Vector3 point, Vector3 a, Vector3 b)
        => Vector3.Distance(point, a + (b-a) * Mathf.Clamp01(Vector3.Dot(point-a, b-a) / (b-a).sqrMagnitude));
    public static void Run()
    {
        var scene = EditorSceneManager.NewPreviewScene();
        var report = new StringBuilder("Sleeper Choke anatomical alignment validation\n");
        try
        {
            foreach (float playerScale in new[] {1f, 1.8f})
            foreach (float enemyScale in new[] {1f, 1.8f})
            foreach (string name in Directory.GetFiles("Assets/Prefabs/PlayableCharacters", "*.prefab").Select(Path.GetFileNameWithoutExtension).OrderBy(x => x))
            foreach (string enemyName in new[] {"Taliban", "FaceOff", "Bigman"})
            {
                var root = new GameObject("Player"); var enemy = new GameObject("Enemy");
                SceneManager.MoveGameObjectToScene(root, scene); SceneManager.MoveGameObjectToScene(enemy, scene);
                Vector3 origin = new Vector3(3f, .23f, -2f); Quaternion heading = Quaternion.Euler(0, 37, 0);
                root.transform.SetPositionAndRotation(origin, heading); enemy.transform.SetPositionAndRotation(origin, heading);
                root.transform.localScale = Vector3.one * playerScale; enemy.transform.localScale = Vector3.one * enemyScale;
                string label = $"{name}/{enemyName}, roots {playerScale}/{enemyScale}";
                try
                {
                    var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/PlayableCharacters/" + name + ".prefab"), root.transform);
                    var a = model.GetComponentInChildren<Animator>(); a.Rebind(); a.Update(0);
                    CharacterVisualScale.FitStanding(model.transform, a, model.GetComponentsInChildren<Renderer>(), CharacterVisualScale.GameplayHeight, origin.y);
                    a.applyRootMotion = false; a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    float opening = Foot(a);
                    var v = enemy.AddComponent<Animator>(); v.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animation/enemyAnim.controller");
                    Check(enemy.AddComponent<EnemyModelReplacement>().ApplyModel(new EnemyModelCatalog.Entry {id = enemyName,
                        model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/EnemyModels/" + enemyName + ".prefab")}), "Enemy model: " + label);
                    v.applyRootMotion = false; v.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    var pair = new PairedTakedown {animatorId = 7, attackerState = TakedownContact.Pairs[6] + "_Att", victimState = TakedownContact.Pairs[6] + "_Vic"};
                    Check(PairedTakedownAlignment.TryGetOffset(a, v, pair, root.transform, enemy.transform, out var offset), "Missing calibration: " + label);
                    root.transform.position = origin + heading * offset;
                    PairedTakedown.SetAnimatorSelection(a, true, 7); PairedTakedown.SetAnimatorSelection(v, true, 7);
                    a.Play(pair.AttackerStatePath, 0, 0); v.Play(pair.VictimStatePath, 0, 0); a.Update(0); v.Update(0);
                    a.transform.position += Vector3.up * (opening - Foot(a));
                    var solver = root.AddComponent<TakedownContact>(); solver.Begin(a, v, pair);
                    Vector3 rootPosition = root.transform.position;
                    float caseGap = 0, caseGrip = 0;
                    for (int frame = 0; frame <= 100; frame++)
                    {
                        float phase = frame / 100f;
                        solver.RestoreAnimationPose();
                        a.Play(pair.AttackerStatePath, 0, phase); v.Play(pair.VictimStatePath, 0, phase); a.Update(0); v.Update(0);
                        Vector3 leftFoot = Bone(a, HumanBodyBones.LeftFoot), rightFoot = Bone(a, HumanBodyBones.RightFoot);
                        solver.Apply();
                        Check(Vector3.Distance(leftFoot, Bone(a, HumanBodyBones.LeftFoot)) < .003f &&
                            Vector3.Distance(rightFoot, Bone(a, HumanBodyBones.RightFoot)) < .003f, "Foot slide: " + label + " phase " + phase);
                        Check(Vector3.Distance(rootPosition, root.transform.position) < .0001f && enemy.transform.position == origin, "Navigation root moved: " + label);
                        Vector3 wrist = Bone(a, HumanBodyBones.RightHand), support = Bone(a, HumanBodyBones.LeftHand), hips = Bone(a, HumanBodyBones.Hips);
                        solver.Apply();
                        Check(Vector3.Distance(wrist, Bone(a, HumanBodyBones.RightHand)) < .001f &&
                            Vector3.Distance(support, Bone(a, HumanBodyBones.LeftHand)) < .001f &&
                            Vector3.Distance(hips, Bone(a, HumanBodyBones.Hips)) < .001f, "Paused solve accumulates: " + label + " phase " + phase);
                        var window = TakedownContact.ContactWindow(6);
                        if (phase >= window.x && phase <= window.y)
                        {
                            Vector3 neck = Bone(v, HumanBodyBones.Neck), upper = Bone(a, HumanBodyBones.RightUpperArm), elbow = Bone(a, HumanBodyBones.RightLowerArm);
                            float clearance = Vector3.Distance(Bone(v, HumanBodyBones.LeftUpperArm), Bone(v, HumanBodyBones.RightUpperArm)) * .22f;
                            float upperGap = SegmentDistance(neck, upper, elbow), lowerGap = SegmentDistance(neck, elbow, wrist);
                            float error = Mathf.Max(Mathf.Abs(upperGap-clearance), Mathf.Abs(lowerGap-clearance));
                            float grip = Vector3.Distance(support, wrist);
                            float tilt = Mathf.Abs(elbow.y-wrist.y) / Vector3.Distance(elbow, wrist);
                            Check(error < .055f, $"Neck outside arm wrap: {label} phase {phase}, upper/lower {upperGap:F3}/{lowerGap:F3}, clearance {clearance:F3}");
                            Check(grip < .28f, $"Open support grip: {label} phase {phase}, gap {grip:F3}");
                            caseGap = Mathf.Max(caseGap, error); caseGrip = Mathf.Max(caseGrip, grip);
                            worstGap = Mathf.Max(worstGap, error); worstGrip = Mathf.Max(worstGrip, grip); worstTilt = Mathf.Max(worstTilt, tilt);
                        }
                        samples++;
                    }
                    ValidateEnding(a, v, solver, pair, label);
                    solver.End(); cases++;
                    report.AppendLine($"PASS {label}: max arm-clearance error {caseGap:F4} m, support wrist gap {caseGrip:F4} m");
                    File.WriteAllText(Output, report.ToString());
                }
                finally { Object.DestroyImmediate(root); Object.DestroyImmediate(enemy); }
            }
            report.AppendLine($"PASS: {cases} rig/scale combinations, {samples} sampled poses, {checks} checks. Max arm-clearance error {worstGap:F4} m, support wrist gap {worstGrip:F4} m, forearm vertical ratio {worstTilt:F4}.");
            report.AppendLine($"PASS: {endingSamples} dense ending samples; max head-correction step {worstHeadStep:F3} degrees, head second difference {worstHeadAcceleration:F4} m per 0.002 phase step. Head seated through last squeeze, bounded neck rotation, fixed neck/head length, stable pause, complete release.");
            File.WriteAllText(Output, report.ToString());
        }
        catch (Exception e) { File.WriteAllText(Output, report + "FAIL: " + e); throw; }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }

    static void ValidateEnding(Animator a, Animator v, TakedownContact solver, PairedTakedown pair, string label)
    {
        var neck = v.GetBoneTransform(HumanBodyBones.Neck);
        Quaternion previousHeadCorrection = Quaternion.identity;
        Vector3 previousHeadPosition = Vector3.zero, previousHeadStep = Vector3.zero;
        for (int frame = 0; frame <= 190; frame++)
        {
            float phase = .54f + frame * .002f;
            solver.RestoreAnimationPose();
            a.Play(pair.AttackerStatePath, 0, phase); v.Play(pair.VictimStatePath, 0, phase); a.Update(0); v.Update(0);
            Quaternion rawNeck = neck.localRotation;
            Vector3 rawHead = Bone(v, HumanBodyBones.Head), rawWrist = Bone(a, HumanBodyBones.RightHand);
            Vector3 leftFoot = Bone(a, HumanBodyBones.LeftFoot), rightFoot = Bone(a, HumanBodyBones.RightFoot);
            float length = Vector3.Distance(neck.position, rawHead);
            solver.Apply();
            Vector3 head = Bone(v, HumanBodyBones.Head), wrist = Bone(a, HumanBodyBones.RightHand);
            Quaternion correction = Quaternion.Inverse(rawNeck) * neck.localRotation;
            Vector3 wristCorrection = wrist - rawWrist;
            if (label == "Ahmed/Taliban, roots 1/1")
            {
                string curve = "/private/tmp/lt-ahmed-choke-ending-curve.csv";
                if (frame == 0) File.WriteAllText(curve, "phase,rawX,rawY,rawZ,wristX,wristY,wristZ\n");
                File.AppendAllText(curve, $"{phase:F3},{rawWrist.x:F6},{rawWrist.y:F6},{rawWrist.z:F6},{wrist.x:F6},{wrist.y:F6},{wrist.z:F6}\n");
            }
            Check(Quaternion.Angle(Quaternion.identity, correction) <= 30.1f,
                $"Over-rotated neck: {label}, phase {phase:F3}, angle {Quaternion.Angle(Quaternion.identity, correction):F4}, raw {rawNeck}, solved {neck.localRotation}");
            Check(Mathf.Abs(Vector3.Distance(neck.position, head)-length) < .0005f, "Stretched neck: " + label);
            Check(Vector3.Distance(leftFoot, Bone(a, HumanBodyBones.LeftFoot)) < .003f &&
                Vector3.Distance(rightFoot, Bone(a, HumanBodyBones.RightFoot)) < .003f, "Ending foot slide: " + label);
            if (phase >= .74f && phase <= .80f)
            {
                Vector3 chest = (Bone(a, HumanBodyBones.RightUpperArm) + Bone(a, HumanBodyBones.LeftUpperArm)) * .5f;
                Vector3 inward = Vector3.ProjectOnPlane(chest-neck.position, a.transform.up).normalized;
                float rawAlignment = Vector3.Dot((rawHead-neck.position).normalized, inward);
                float seatedAlignment = Vector3.Dot((head-neck.position).normalized, inward);
                Check(seatedAlignment > Mathf.Min(.8f, rawAlignment+.1f),
                    $"Head outside final cradle: {label}, phase {phase:F3}, raw/seated alignment {rawAlignment:F2}/{seatedAlignment:F2}");
            }
            if (frame > 0)
            {
                float headStep = Quaternion.Angle(previousHeadCorrection, correction);
                Check(headStep < 4f, $"Head correction snaps: {label}, phase {phase:F3}, step {headStep:F3}");
                Vector3 movement = head-previousHeadPosition;
                if (frame > 1)
                {
                    float acceleration = (movement-previousHeadStep).magnitude;
                    Check(acceleration < .025f, $"Head release has a motion discontinuity: {label}, phase {phase:F3}, second difference {acceleration:F4}");
                    worstHeadAcceleration = Mathf.Max(worstHeadAcceleration, acceleration);
                }
                previousHeadStep = movement;
                worstHeadStep = Mathf.Max(worstHeadStep, headStep);
            }
            if (phase >= .86f)
                Check(Quaternion.Angle(Quaternion.identity, correction) < .01f,
                    "Ending retains pose correction after release: " + label);
            Quaternion frozenNeck = neck.localRotation;
            solver.Apply();
            Check(Quaternion.Angle(frozenNeck, neck.localRotation) < .01f && Vector3.Distance(head, Bone(v, HumanBodyBones.Head)) < .001f,
                "Paused head seating accumulates: " + label);
            previousHeadCorrection = correction; previousHeadPosition = head; endingSamples++;
        }
    }
}
