using System.Collections.Generic;
using SleepySailor.ColdStateUI;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace SixPathStudios.TakedownsUI
{
    /// <summary>Plays a takedown's paired clips in the container lane. No gameplay controllers or animation events run.</summary>
    public sealed class TakedownShopPreview : MonoBehaviour
    {
        static readonly Vector3 Eye = new Vector3(0, 1.6f, 7.2f), Target = new Vector3(0, .98f, 0);
        const float FieldOfView = 24, StartBack = .45f, LastPose = .9f;
        public GameObject attackerPrefab, victimPrefab;
        [Min(.5f)] public float standingHeight = ColdLane.OperativeHeight;
        public bool loopPreview = true;
        ColdLane lane;
        Transform pair, attackerRoot, victimRoot;
        Animator attacker, victim;
        PlayableGraph graph;
        AnimationClipPlayable attackerMotion, victimMotion;
        TakedownShopMove move;
        bool ready;
        float seconds, loopAt = -1;
        public bool Playing { get; private set; }
        /// <summary>1 is full speed. The shop's Slow button uses .3.</summary>
        public float Speed { get; set; } = 1;
        public float Progress => !ready ? 0 : seconds / Duration;
        float Duration => Mathf.Max(.01f, move.attackerClip.length);
        public bool Available => attackerPrefab != null && victimPrefab != null;
        public Camera PreviewCamera => lane != null && lane.Stage != null ? lane.Stage.View : null;
        public Vector3 GroundAnchor => pair != null ? pair.parent.position : Vector3.zero;
        public void Initialize(ColdLane target) => lane = target;

        public void Show(TakedownShopMove selected)
        {
            if (!Available || lane == null || selected == null || selected.attackerClip == null || selected.victimClip == null) return;
            Drop(); lane.Empty(); var stage = lane.Open(); stage.SetShot(Eye, Target, FieldOfView, stage.centre); stage.Subject.localRotation = Quaternion.identity;
            move = selected;
            pair = new GameObject("Takedown Pair").transform; pair.SetParent(stage.Subject, false);
            attackerRoot = Instantiate(attackerPrefab, pair).transform; victimRoot = Instantiate(victimPrefab, pair).transform;
            attacker = attackerRoot.GetComponentInChildren<Animator>(); victim = victimRoot.GetComponentInChildren<Animator>();
            stage.Adopt(pair.gameObject);
            foreach (var root in new[] { attackerRoot, victimRoot }) root.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            foreach (var actor in new[] { attacker, victim })
            {
                actor.runtimeAnimatorController = null; actor.applyRootMotion = false; actor.cullingMode = AnimatorCullingMode.AlwaysAnimate; actor.fireEvents = false; actor.Rebind();
                var root = actor == attacker ? attackerRoot : victimRoot;
                CharacterVisualScale.FitStanding(root, actor, root.GetComponentsInChildren<Renderer>(), standingHeight, stage.transform.position.y);
            }
            // One graph owns both clocks, so the two bodies can never drift apart.
            graph = PlayableGraph.Create("Takedown preview"); graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            attackerMotion = Connect(attacker, move.attackerClip); victimMotion = Connect(victim, move.victimClip);
            victimMotion.SetSpeed(move.victimClip.length / Duration); graph.Play(); SampleAt(0);
            Ground(attackerRoot, attacker); Ground(victimRoot, victim);
            var names = new PairedTakedown { attackerState = move.attackerState, victimState = move.victimState };
            var offset = new Vector3(0, 0, -.7f);
            if (PairedTakedownAlignment.TryGetOffset(attacker, victim, names, attackerRoot, victimRoot, out var calibrated)) offset = calibrated;
            attackerRoot.localPosition += new Vector3(offset.x, 0, offset.z);
            Aim(); ready = true; Playing = true; seconds = 0; loopAt = -1; SampleAt(0);
        }

        // Turns the pair so the move travels across the picture, never toward the camera, and keeps all of it in view.
        void Aim()
        {
            const int samples = 12; const float room = 1.2f; var points = new List<Vector3>(); pair.localRotation = Quaternion.identity; pair.localPosition = Vector3.zero;
            for (int i = 0; i <= samples; i++)
            {
                SampleAt(i / (float)samples);
                foreach (var actor in new[] { attacker, victim }) foreach (var bone in Ends) points.Add(pair.parent.InverseTransformPoint(actor.GetBoneTransform(bone).position));
            }
            var middle = Vector3.zero; foreach (var point in points) middle += point / points.Count;
            float xx = 0, zz = 0, xz = 0; foreach (var point in points) { var off = point - middle; xx += off.x * off.x; zz += off.z * off.z; xz += off.x * off.z; }
            // Either end of that line may face left. Keep the side that shows the move best.
            float turn = .5f * Mathf.Atan2(2 * xz, xx - zz) * Mathf.Rad2Deg, wanted = -SideOn(move.animatorId); if (Mathf.Abs(Mathf.DeltaAngle(turn, wanted)) > 90) turn += 180;
            // A long move is seen at an angle, falling away from the camera, before the shot gets any wider.
            float half = 0; var across = Quaternion.Euler(0, turn, 0); foreach (var point in points) half = Mathf.Max(half, Mathf.Abs((across * (point - middle)).x));
            float slant = Mathf.Min(40, Mathf.Acos(Mathf.Min(1, room / Mathf.Max(.01f, half))) * Mathf.Rad2Deg); var fall = points[points.Count - 1] - middle;
            turn += (Quaternion.Euler(0, turn + slant, 0) * fall).z < (Quaternion.Euler(0, turn - slant, 0) * fall).z ? slant : -slant;
            pair.localRotation = Quaternion.Euler(0, turn, 0);
            Vector3 low = Vector3.one * 99, high = Vector3.one * -99; foreach (var point in points) { var at = pair.localRotation * point; low = Vector3.Min(low, at); high = Vector3.Max(high, at); }
            pair.localPosition = new Vector3(-(low.x + high.x) * .5f, 0, -(low.z + high.z) * .5f - StartBack);
            float wide = Mathf.Max(1, (high.x - low.x) * .5f / room); lane.Settle(Vector2.one * ((high.x - low.x) * .5f + .3f)); lane.Stage.SetShot(Eye, Target, FieldOfView * wide, lane.Stage.centre);
        }
        static readonly HumanBodyBones[] Ends = { HumanBodyBones.Hips, HumanBodyBones.Head, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot };
        static float SideOn(int id) => id == 1 ? 85 : id == 2 ? 80 : id == 3 ? 95 : id == 4 ? 75 : id == 5 ? 95 : id == 6 ? 100 : id == 7 ? 105 : 85;

        AnimationClipPlayable Connect(Animator actor, AnimationClip clip)
        {
            var playable = AnimationClipPlayable.Create(graph, clip); playable.SetApplyFootIK(false); playable.SetApplyPlayableIK(false);
            AnimationPlayableOutput.Create(graph, actor.name, actor).SetSourcePlayable(playable); return playable;
        }
        void Ground(Transform root, Animator actor)
        {
            Vector3 left = actor.GetBoneTransform(HumanBodyBones.LeftFoot).position, right = actor.GetBoneTransform(HumanBodyBones.RightFoot).position;
            var toe = actor.GetBoneTransform(HumanBodyBones.LeftToes);
            float sole = toe != null ? Vector3.Distance(left, toe.position) * .3f : standingHeight * .03f;
            root.position += Vector3.up * (lane.Stage.transform.position.y + sole - Mathf.Min(left.y, right.y));
        }

        void LateUpdate()
        {
            if (!ready) return;
            if (!Playing) { if (loopAt >= 0 && Time.unscaledTime >= loopAt) Replay(); return; }
            // A stalled frame must not skip the move, so one frame never plays more than a tenth of a second.
            float step = Mathf.Min(Mathf.Min(Time.unscaledDeltaTime, .1f) * Speed, Duration - seconds);
            seconds += step;
            // Advance both clips exactly once, even while the menu pauses time.
            graph.Evaluate(Mathf.Min(step, Mathf.Max(0, Duration - .0001f - (seconds - step))));
            if (seconds >= Duration) { Playing = false; loopAt = loopPreview ? Time.unscaledTime + LastPose : -1; }
        }
        void SampleAt(float phase)
        {
            phase = Mathf.Clamp(phase, 0, .9999f);
            attackerMotion.SetTime(phase * move.attackerClip.length); victimMotion.SetTime(phase * move.victimClip.length); graph.Evaluate(0);
        }
        public void Toggle() { if (!ready) return; loopAt = -1; if (Progress >= 1) Replay(); else Playing = !Playing; }
        public void Replay() { if (!ready) return; seconds = 0; loopAt = -1; Playing = true; SampleAt(0); }
        /// <summary>Jumps to a moment and waits there.</summary>
        public void Seek(float normalizedTime) { if (!ready) return; loopAt = -1; Playing = false; seconds = Mathf.Clamp01(normalizedTime) * Duration; SampleAt(Progress); }

        void Drop()
        {
            Playing = ready = false; loopAt = -1; seconds = 0;
            if (graph.IsValid()) graph.Destroy();
            if (pair != null) { pair.gameObject.SetActive(false); Destroy(pair.gameObject); }
            pair = null; move = null;
        }
        /// <summary>Stops the move and leaves the lane open for something else.</summary>
        public void Stop() => Drop();
        public void Clear() { Drop(); if (lane != null) lane.Clear(); }
        void OnDisable() => Clear();
    }
}
