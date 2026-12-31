using System;
using System.Collections.Generic;
using System.Linq;
using SleepySailor.ColdStateUI;
using TMPro;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.EventSystems;
using UnityEngine.Playables;
using UnityEngine.UI;

namespace LtAhmed.Missions
{
    // A short hand to hand fight before the opening cutscene. The chosen character meets three guards, one after another:
    // the next one is still running in while the last one goes down. They hit back and have to be wrestled off.
    // It begins with a run: the player and the first guard charge at each other.
    // Three moments ask for the button. Too late, or let go too early, and the guard strikes back: the player goes down and the mission has failed.
    // The guards here are staged. They are no patrol, count for nothing and are gone when the opening starts.
    public sealed class OpeningFight : MonoBehaviour
    {
        public enum Kind { Strike, Struck, Grapple }
        [Serializable] public sealed class Beat
        {
            public string name;
            [Tooltip("Strike: the player's move. Struck: the guard's. Grapple: both hold on; the button must be held.")]
            public Kind kind;
            public int guard;
            [Tooltip("What the player does, and what the guard does.")]
            public AnimationClip mine, theirs;
            [Tooltip("Without it the move runs through without a pause.")]
            public bool button;
            [Tooltip("Flows out of the move before it, with the same guard and without a cut: the bodies blend over and the camera travels along.")]
            public bool joined;
            [Tooltip("Points in the move (0-1): where it starts, where the button opens, the blow, the guard on the floor, the end.")]
            public float from, open, hit, land, to;
            [Tooltip("The way the player faces.")]
            public float yaw;
            [Tooltip("The guard stands this far ahead; behind: with the back to the player.")]
            public float distance = 2.45f;
            public bool behind;
            [Tooltip("Strike: the button must be held until the ring is full. The blow gathers as long as it is held.")]
            public bool pressure;
            [Tooltip("Struck: the player covers up. Both fists stay in front of the face, and the blows land on the forearms.")]
            public bool blocks;
            [Tooltip("Joined: the two keep facing each other, even if the last move left the guard turned aside.")]
            public bool squared;
            public bool Held => kind == Kind.Grapple || pressure;
            public float speed = 1.15f, window = .6f;
            [Tooltip("Camera: degrees round the pair from the player's own heading, metres away, height, field of view.")]
            public float round = 90, away = 6.4f, high = 1.5f, view = 42;
            public SecondaryTakedowns.SoundCue[] sounds = Array.Empty<SecondaryTakedowns.SoundCue>();
            [Tooltip("Points in the move at which a blow lands before the main one.")]
            public float[] blows = Array.Empty<float>();
            [Tooltip("Struck: the way each of those blows drives the player's head. 1 is to the player's right, -1 to the left. The guard strikes with his right fist.")]
            public float[] drives = Array.Empty<float>();
            [Tooltip("Height of the guard over the floor through the move (0-1), measured on his own body when the level was built.")]
            public AnimationCurve guardHeight = new AnimationCurve();
            // The chance is over a moment before the blow would land, so that a missed one never looks like a hit.
            public float Late => button ? Mathf.Lerp(open, hit, kind == Kind.Grapple ? .85f : .7f) : hit;
            public float Before => (open - from) * mine.length / speed;
            public float Middle => button ? window + (hit - Late) * mine.length / (speed * 1.6f) : (hit - open) * mine.length / speed;
            public float After => (to - hit) * mine.length / speed;
        }
        [Serializable] public sealed class Fighter
        {
            public Animator animator;
            [Tooltip("Metres a second at which the running clip does not slide, and how far away this guard starts.")]
            public float pace = 7, far;
        }
        public Beat[] beats = Array.Empty<Beat>();
        [Tooltip("What each guard does to a player who missed the button. One for each guard, in the same order.")]
        public Beat[] lost = Array.Empty<Beat>();
        [Header("The run before the first blow")]
        [Tooltip("Seconds both of them run. Zero: the fight begins at once.")]
        public float runUp = 0;
        [Tooltip("Speed of the running clip for a body of scale one, in metres a second.")]
        public float runPace = 1;
        [Tooltip("Optional: this label tells what the button wants while they run.")]
        public TMP_Text words;
        [TextArea] public string hint = "";
        public Fighter[] guards = Array.Empty<Fighter>();
        public AnimationClip run;
        public GameObject stage;
        [Tooltip("Where the player stands first, on the floor.")]
        public Vector3 at;
        [Tooltip("Seconds the button must be held to break a grapple.")]
        public float hold = .6f;
        [Tooltip("Gameplay markers that must not glow behind the fight.")]
        public Renderer[] hidden = Array.Empty<Renderer>();
        /// <summary>One move is flowing into the next.</summary>
        public bool Joining => Running && join > 0;
        public bool Running { get; private set; }
        /// <summary>They are still running at each other.</summary>
        public bool Rushing => Running && rush > 0;
        /// <summary>Share of the run that is over.</summary>
        public float Rushed => runUp <= 0 ? 1 : 1 - Mathf.Clamp01(rush / runUp);
        /// <summary>A button was missed. The guard strikes back, and the fight ends with the player on the ground.</summary>
        public bool Losing { get; private set; }
        /// <summary>The player lies there and the picture stays.</summary>
        public bool Lost { get; private set; }
        public bool Open => Running && !Rushing && state == State.Window && moves[Index].button;
        public bool Holding { get; set; }
        public int Index { get; private set; }
        public int Hits { get; private set; }
        public float Phase { get; private set; }
        public float Seconds { get; private set; }
        /// <summary>The longest it can take from the first blow on, with every button pressed at the last moment.</summary>
        public float Longest => beats.Sum(b => b.Before + b.Middle + b.After);
        public Animator Hero => hero;
        /// <summary>Below one the fight runs in slow motion, to look at it frame by frame.</summary>
        public float Pace { get; set; } = 1;

        enum State { Approach, Window, Strike, After }
        sealed class Place { public Vector3 hero, guard; public float yaw, turn; public Vector3 middle; }
        // One actor with every clip it needs. Only one of them plays at a time; a cut hides the change, or a joined move blends over it.
        sealed class Body { public Animator a; public AnimationMixerPlayable mix; public Dictionary<int, AnimationClipPlayable> clips = new Dictionary<int, AnimationClipPlayable>(); public BodyOutline outline; public int plays = -1; public float away, aside; public Transform[] bones; public Vector3 hips; public Quaternion[] pose; }
        const int Run = 99;
        State state;
        Animator hero;
        Body me;
        Body[] them;
        GameObject visual;
        PlayableGraph graph;
        Place[] places;
        Action done;
        Action<string> failed;
        Beat[] moves;
        int missed;
        float[] closer = Array.Empty<float>();
        float rush, heroPace, stride, span = Join;
        bool frozen;
        AudioClip step;
        Camera view;
        FightButton button;
        AudioSource sound;
        TakedownContact arms;
        TakedownVfxRig rig;
        int nextCue, nextBlow, waited, smooth;
        bool pressed, landed;
        float last, held, owed, knock, usualView, wide, join, travel, fighting, halt;
        const float Join = .34f, Travel = .7f;
        Vector3 viewAt, viewFrom;
        Vector3 aim;
        bool[] shown;

        /// <summary>False when it cannot be shown; the opening then starts at once.</summary>
        public bool Begin(PlayerScript player, Action whenDone, Action<string> whenLost)
        {
            var entry = player != null ? player.GetComponent<CharacterActivator>()?.ActiveCharacter : null; view = Camera.main;
            if (entry?.model == null || view == null || beats.Length == 0 || lost.Length != guards.Length || beats.Concat(lost).Any(b => b.mine == null || b.theirs == null) || guards.Any(g => g.animator == null)) return false;
            stage.SetActive(true); visual = Instantiate(entry.model, stage.transform); visual.name = entry.displayName + " / opening fight"; visual.SetActive(true);
            hero = visual.GetComponentInChildren<Animator>(true);
            if (hero == null || !hero.isHuman) { stage.SetActive(false); Destroy(visual); return false; }
            foreach (var part in visual.GetComponentsInChildren<Collider>(true)) part.enabled = false;
            moves = beats.Concat(lost).ToArray(); Losing = Lost = frozen = false; failed = whenLost; graph = PlayableGraph.Create("Opening fight"); graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            me = Ready(hero, visual.transform, moves.Select((b, i) => (i, b.mine)).Append((Run, run)), true); heroPace = runPace * hero.humanScale * hero.transform.lossyScale.y;
            them = guards.Select((g, k) => Ready(g.animator, g.animator.transform, moves.Select((b, i) => (i, b.theirs)).Where(c => moves[c.i].guard == k).Append((Run, run)), false)).ToArray();
            graph.Play(); Plan(); for (int k = 0; k < them.Length; k++) them[k].away = guards[k].far;
            var settings = SecondaryTakedowns.Load(); if (settings != null && settings.vfxRig != null) { rig = Instantiate(settings.vfxRig, stage.transform); rig.slowLook.weight = 0; rig.slowLook.enabled = false; foreach (var trail in rig.trails) trail.emitting = false; }
            arms = visual.AddComponent<TakedownContact>(); sound = gameObject.AddComponent<AudioSource>(); sound.playOnAwake = false; sound.spatialBlend = 0; SixPathStudios.SettingsUI.SettingsPreferences.RouteNewEffect(sound);
            button = FightButton.Create(guards.Length); done = whenDone; usualView = view.fieldOfView; shown = hidden.Select(r => r != null && r.enabled).ToArray(); foreach (var r in hidden) if (r != null) r.enabled = false;
            Landings.Clear(); halt = 0; Seconds = owed = 0; Hits = 0; waited = smooth = 0; last = Time.realtimeSinceStartup; Running = true; Enter(0); rush = runUp; if (rush > 0) { step = Footstep(); foreach (var b in them.Skip(1)) Seen(b, false); if (words != null) words.text = hint; Rush(0); } else if (words != null && hint.Length > 0) words.text = hint; return true;
        }
        Body Ready(Animator actor, Transform root, IEnumerable<(int, AnimationClip)> clips, bool fit)
        {
            actor.runtimeAnimatorController = null; actor.applyRootMotion = false; actor.fireEvents = false; actor.cullingMode = AnimatorCullingMode.AlwaysAnimate; actor.enabled = true; actor.Rebind();
            var skins = root.GetComponentsInChildren<SkinnedMeshRenderer>(true); foreach (var skin in skins) skin.updateWhenOffscreen = true;
            if (fit) CharacterVisualScale.FitStanding(root, actor, root.GetComponentsInChildren<Renderer>(true), CharacterVisualScale.GameplayHeight, at.y);
            EnemyModelReplacement.SetNeutralPose(actor);
            var body = new Body { a = actor, outline = new BodyOutline(actor, skins), mix = AnimationMixerPlayable.Create(graph, 0), bones = Enumerable.Range(0, (int)HumanBodyBones.LastBone).Select(q => actor.GetBoneTransform((HumanBodyBones)q)).Where(t => t != null).ToArray() }; body.pose = new Quaternion[body.bones.Length];
            foreach (var hair in root.GetComponentsInChildren<LtAhmed.SecondaryMotion.SpringBoneRig>(true)) { hair.motionRoot = actor.transform; hair.Rebuild(); }
            AnimationPlayableOutput.Create(graph, actor.name, actor).SetSourcePlayable(body.mix);
            foreach (var (key, clip) in clips) { var p = AnimationClipPlayable.Create(graph, clip); p.SetApplyFootIK(false); p.SetApplyPlayableIK(false); body.clips[key] = p; body.mix.AddInput(p, 0, 0); }
            return body;
        }
        static void Play(Body b, int key, float seconds)
        {
            if (b.plays != key) { int n = 0; foreach (var k in b.clips.Keys) b.mix.SetInputWeight(n++, k == key ? 1 : 0); b.plays = key; }
            b.clips[key].SetTime(seconds);
        }
        static void Seen(Body b, bool on) { foreach (var r in b.a.GetComponentsInChildren<Renderer>(true)) r.enabled = on; }
        void Pair(int i, float phase) { var b = moves[i]; phase = Mathf.Min(phase, .999f); Play(me, i, phase * b.mine.length); Play(them[b.guard], i, phase * b.theirs.length); }
        void Put(int i) { var p = places[i]; me.a.transform.SetPositionAndRotation(p.hero, Quaternion.Euler(0, p.yaw, 0)); them[moves[i].guard].a.transform.SetPositionAndRotation(p.guard, Quaternion.Euler(0, p.turn, 0)); }

        // The moves carry the bodies away from where they stood. Each next one begins where the last one ends.
        void Plan()
        {
            places = new Place[moves.Length]; var stand = at;
            for (int i = 0; i < beats.Length; i++)
            {
                var b = beats[i]; var other = them[b.guard]; var p = places[i] = new Place { hero = stand, guard = stand + Ahead(b.yaw) * b.distance, yaw = b.yaw, turn = b.yaw + (b.behind ? 0 : 180) };
                if (b.joined)
                {
                    // The guard is where the last move left him, turned as it left him.
                    Put(i - 1); Pair(i - 1, beats[i - 1].to); graph.Evaluate(0); Vector3 was = Hips(other.a); float way = Heading(other.a);
                    Put(i); Pair(i, b.from); graph.Evaluate(0); float more = b.squared ? 0 : Mathf.DeltaAngle(Heading(other.a), way); p.yaw += more; p.turn += more; p.guard = stand + Ahead(p.yaw + (b.distance < 0 ? 180 : 0)) * Mathf.Abs(b.distance);
                    Put(i); graph.Evaluate(0); var shift = was - Hips(other.a); shift.y = 0; p.hero += shift; p.guard += shift;
                    // Fitted at the middle of the hold, on these two bodies: his neck in the bend of the player's arm.
                    if (b.kind == Kind.Grapple) { Put(i); Pair(i, (b.open + b.hit) * .5f); graph.Evaluate(0); shift = other.a.GetBoneTransform(HumanBodyBones.Neck).position - TakedownContact.ChokeNeckPoint(me.a, TakedownContact.ChokeClearance(other.a)); shift.y = 0; p.hero += shift; }
                }
                Put(i); Pair(i, 0); graph.Evaluate(0); p.hero.y += at.y + Skin - me.outline.Lowest(); Put(i);
                // How much nearer his steps must bring him for each punch, so that this arm reaches this jaw.
                if (b.drives.Length > 0) closer = b.blows.Select((blow, k) => { Pair(i, blow); graph.Evaluate(0); float metre = Reach(me.a) / .52f; var ahead = Ahead(Heading(me.a)); shield = b.blocks ? Cover : 0; return Mathf.Clamp(Vector3.Distance(Jaw(metre, ahead, Vector3.Cross(Vector3.up, ahead) * -b.drives[k]), other.a.GetBoneTransform(HumanBodyBones.RightUpperArm).position) - .10f * metre - Reach(other.a) * .88f, 0, .7f); }).ToArray();
                var sum = Vector3.zero; for (int k = 0; k < 5; k++) { Pair(i, Mathf.Lerp(b.from, b.land, k / 4f)); graph.Evaluate(0); sum += Hips(me.a) + Hips(other.a); }
                p.middle = sum / 10; Pair(i, b.to); graph.Evaluate(0); stand = Hips(me.a); stand.y = at.y;
            }
        }
        // Boots rest just above the painted ground.
        public const float Skin = .015f;
        static Vector3 Ahead(float yaw) => Quaternion.Euler(0, yaw, 0) * Vector3.forward;
        static Vector3 Hips(Animator a) => a.GetBoneTransform(HumanBodyBones.Hips).position;
        static float Heading(Animator a) { var q = a.GetBoneTransform(HumanBodyBones.RightUpperLeg).position - a.GetBoneTransform(HumanBodyBones.LeftUpperLeg).position; var f = Vector3.Cross(q, Vector3.up); return Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg; }
        int First(int guard) => Array.FindIndex(beats, b => b.guard == guard);
        int Last(int guard) => Array.FindLastIndex(beats, b => b.guard == guard);

        void Enter(int i)
        {
            var b = moves[i]; Index = i; span = Join; state = State.Approach; Phase = b.from; pressed = landed = false; held = 0; nextCue = nextBlow = 0; arms.End(); if (b.kind == Kind.Grapple) arms.BeginStagedChoke(me.a, them[b.guard].a); join = b.joined ? Join : 0; if (b.joined) { viewFrom = viewAt; travel = 0; } else { wide = 0; travel = Travel; }
            while (nextCue < b.sounds.Length && b.sounds[nextCue].phase < Phase) nextCue++;
            Put(i); button.Wait(b.kind == Kind.Grapple, b.pressure);
            if (!b.joined) foreach (var hair in visual.GetComponentsInChildren<LtAhmed.SecondaryMotion.SpringBoneRig>(true)) hair.Rebuild();
        }
        // Both run at each other, and meet where the first move begins. Three pictures: his face, over his shoulder, from the side.
        void Rush(float step)
        {
            rush = Mathf.Max(0, rush - step); var p = places[0]; var b = beats[0]; float gone = runUp - rush; Charge(gone, rush, 0);
            int foot = Mathf.FloorToInt((float)me.clips[Run].GetTime() / run.length * 2); if (foot != (int)stride) { stride = foot; sound.PlayOneShot(this.step, .5f); Dust(new Vector3(Hips(me.a).x, at.y, Hips(me.a).z), 3, .7f, .5f); }
            var ahead = Ahead(b.yaw); var side = Ahead(b.yaw + 90); Vector3 mine = Hips(me.a), his = Hips(them[b.guard].a); float t = gone / runUp, bob = Mathf.Sin(gone / run.length * Mathf.PI * 4) * .035f; mine.y = his.y = at.y + 1;
            Vector3 from, to, over = Vector3.zero; float open;
            if (t < .40f) { float k = t / .40f; from = mine + ahead * Mathf.Lerp(5.2f, 3.9f, k) + side * Mathf.Lerp(1.5f, .9f, k) + Vector3.up * (.05f + bob); to = mine + Vector3.up * .45f; open = 46; }
            else if (t < .72f) { float k = Mathf.InverseLerp(.40f, .72f, t); from = mine - ahead * Mathf.Lerp(4.4f, 3.6f, k) + side * 1.5f + Vector3.up * (1.5f + bob); to = Vector3.Lerp(mine + ahead * 6, his, .6f) + Vector3.up * .5f; open = 44; }
            else { float k = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.72f, 1, t)); from = p.middle + Ahead(b.yaw + b.round) * Mathf.Lerp(b.away * 1.65f, b.away, k); from.y = at.y + Mathf.Lerp(1.1f, b.high, k); to = Vector3.Lerp(mine, (mine + his) * .5f, k); to.y = at.y + 1.1f; open = Mathf.Lerp(60, 54, k); float half = Mathf.Tan(open * .5f * Mathf.Deg2Rad) * Vector3.Distance(to, from) * k; over = Quaternion.Euler(0, b.yaw + b.round + 180, 0) * new Vector3(half * view.aspect * .17f, -half * .12f, 0); }
            view.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to + over - from)); view.fieldOfView = open;
            if (rush > 0) return;
            // From here the first move takes over: the run dies away under it, and the camera travels on.
            viewAt = viewFrom = from; travel = 0; aim = to; wide = open; join = span = Join; foreach (var other in them.Skip(1)) Seen(other, true);
        }
        // After so many seconds of running, with so many left; then slower and slower into the first move.
        void Charge(float gone, float left, float after)
        {
            var p = places[0]; var him = them[beats[0].guard]; var ahead = Ahead(beats[0].yaw); float slow = after - after * after / (2 * Join), rest = Join * .5f - slow, his = guards[beats[0].guard].pace;
            Play(me, Run, (gone + slow) % run.length); Play(him, Run, (gone + slow + run.length * .37f) % run.length);
            me.a.transform.SetPositionAndRotation(new Vector3(p.hero.x, at.y, p.hero.z) - ahead * (heroPace * (left + rest)), Quaternion.Euler(0, beats[0].yaw, 0)); him.a.transform.SetPositionAndRotation(new Vector3(p.guard.x, at.y, p.guard.z) + ahead * (his * (left + rest)), Quaternion.Euler(0, beats[0].yaw + 180, 0));
            graph.Evaluate(0); Rest(me, at.y); Rest(him, at.y);
        }
        static AudioClip Footstep()
        {
            const int rate = 22050; var data = new float[rate / 8]; var dice = new System.Random(5); float low = 0; for (int i = 0; i < data.Length; i++) { float t = i / (float)rate; low += ((float)dice.NextDouble() * 2 - 1 - low) * .16f; data[i] = Mathf.Clamp((low * 1.6f + Mathf.Sin(2 * Mathf.PI * 62 * t) * .5f) * Mathf.Exp(-t * 34) * Mathf.Clamp01(t * 400), -1, 1); }
            var clip = AudioClip.Create("Running step", data.Length, 1, rate, false); clip.SetData(data, 0); return clip;
        }
        // The button was missed. The guard uses the opening: the same kick the player knows, the other way round.
        void Lose()
        {
            missed = Index; var was = beats[Index]; var him = them[was.guard]; int i = beats.Length + was.guard; var b = moves[i]; Keep(me); Keep(him); Vector3 mine = Hips(me.a), way = Hips(him.a) - mine; way.y = 0; float yaw = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
            // The camera stays on its side of the two.
            b.yaw = was.yaw; b.round = was.round; b.away = was.away * 1.1f; b.high = was.high; b.view = was.view; Losing = true; mine.y = at.y; var p = places[i] = new Place { hero = mine, guard = mine + Ahead(yaw) * b.distance, yaw = yaw, turn = yaw + 180 };
            Put(i); Pair(i, b.from); graph.Evaluate(0); var shift = mine - Hips(me.a); shift.y = 0; p.hero += shift; p.guard += shift; Put(i); Pair(i, 0); graph.Evaluate(0); p.hero.y += at.y + Skin - me.outline.Lowest();
            var sum = Vector3.zero; for (int k = 0; k < 5; k++) { Pair(i, Mathf.Lerp(b.from, b.land, k / 4f)); Put(i); graph.Evaluate(0); sum += Hips(me.a) + Hips(him.a); } p.middle = sum / 10;
            Enter(i); frozen = true; join = span = was.kind == Kind.Grapple ? .46f : .30f; button.Missed(was.kind == Kind.Grapple);
        }
        // The last move runs on, slower and slower, under the first moments of the new one.
        void Before(float step)
        {
            join = Mathf.Max(0, join - step); if (frozen) return;
            if (Index == 0) { Charge(runUp, 0, Join - join); Keep(me); Keep(them[beats[0].guard]); return; }
            int i = Index - 1; var b = beats[i]; var him = them[b.guard]; float t = Join - join, phase = Mathf.Min(.999f, b.to + (t - t * t / (2 * Join)) * b.speed / b.mine.length);
            Put(i); Pair(i, phase); graph.Evaluate(0); Rest(me, places[i].hero.y); if (b.blocks) Block(1); var p = him.a.transform.position; p.y = at.y + b.guardHeight.Evaluate(phase); him.a.transform.position = p; Keep(me); Keep(him);
        }
        // Held by the neck he kicks and claws until the air runs out. Head and trunk stay in the player's arms.
        void Kick(Body b)
        {
            float t = Seconds * 15, w = fighting * (1 - .45f * Mathf.InverseLerp(moves[Index].open, moves[Index].hit, Phase)); var side = Quaternion.Euler(0, Heading(b.a), 0) * Vector3.right;
            void Turn(HumanBodyBones bone, float degrees) { var q = b.a.GetBoneTransform(bone); if (q != null) q.rotation = Quaternion.AngleAxis(degrees * w, side) * q.rotation; }
            float left = Mathf.Sin(t), right = Mathf.Sin(t + 2.6f);
            Turn(HumanBodyBones.LeftUpperLeg, -22 + 15 * left); Turn(HumanBodyBones.LeftLowerLeg, 6 + 16 * Mathf.Sin(t - .9f)); Turn(HumanBodyBones.RightUpperLeg, -22 + 15 * right); Turn(HumanBodyBones.RightLowerLeg, 6 + 16 * Mathf.Sin(t + 1.7f));
            Turn(HumanBodyBones.LeftLowerArm, 9 * Mathf.Sin(t * .83f)); Turn(HumanBodyBones.RightLowerArm, 9 * Mathf.Sin(t * .83f + 1.4f));
            float under = at.y + Skin - b.outline.Lowest(); if (under > 0) b.a.transform.position += Vector3.up * under;
        }
        // Punches on two bodies of any size: the fist meets the jaw, the head goes with it, and the player's guard comes up and is broken.
        void Box(Beat b)
        {
            Transform Mine(HumanBodyBones q) => me.a.GetBoneTransform(q); var him = them[b.guard].a; var head = Mine(HumanBodyBones.Head); if (head == null) return;
            shield = b.blocks ? Cover : 0; float metre = Reach(me.a) / .52f, clip = b.mine.length / b.speed; var ahead = Ahead(Heading(me.a)); var right = Vector3.Cross(Vector3.up, ahead);
            float near = 0; for (int i = 0; i < closer.Length; i++) near = Mathf.Lerp(near, closer[i], Mathf.SmoothStep(0, 1, Mathf.InverseLerp(i == 0 ? .05f : b.blows[i - 1] + .03f, b.blows[i] - .01f, Phase))); him.transform.position -= Ahead(places[Index].yaw) * near;
            // The guard comes up during the last strides, opens at the first blow and is gone after the second.
            float up = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(b.blocks ? 0 : .02f, b.blows[0] - .07f, Phase)); if (!b.blocks) for (int i = 0; i < b.blows.Length; i++) up *= 1 - (i == 0 ? .55f : 1) * Mathf.SmoothStep(0, 1, (Phase - b.blows[i]) * clip / .16f);
            foreach (var blow in b.blows.Select((at, i) => (after: (Phase - at) * clip, drive: b.drives[i])).Where(q => q.after > 0))
            {
                float snap = blow.after < .05f ? blow.after / .05f : Mathf.Exp((.05f - blow.after) * 7); if (b.blocks) snap *= .4f; void Turn(HumanBodyBones bone, float yaw, float tilt) { var t = Mine(bone); if (t != null) t.rotation = Quaternion.AngleAxis(yaw * snap * blow.drive, Vector3.up) * Quaternion.AngleAxis(-tilt * snap * blow.drive, ahead) * t.rotation; }
                Turn(HumanBodyBones.Spine, 7, 4); Turn(HumanBodyBones.Chest, 7, 5); Turn(HumanBodyBones.Neck, 10, 7); Turn(HumanBodyBones.Head, 16, 9);
            }
            if (b.blocks) Block(up);
            else if (up > 0) foreach (int side in new[] { -1, 1 })
            {
                var goal = head.position + ahead * (.27f * metre) + right * (side * .12f * metre) - Vector3.up * ((side < 0 ? .20f : .26f) * metre);
                Bend(me.a, side < 0, goal, up, -Vector3.up + right * (side * .35f)); Fist(me.a, side < 0, up);
            }
            Fist(him, true, 1); Fist(him, false, 1);
            for (int i = 0; i < b.blows.Length; i++)
            {
                float t = (Phase - b.blows[i]) * clip, w = t < 0 ? Mathf.SmoothStep(0, 1, 1 + (t + .02f) / .12f) : Mathf.SmoothStep(0, 1, 1 - (t - .025f) / .10f); if (w <= 0) continue;
                var jaw = Jaw(metre, ahead, right * -b.drives[i]); var shoulder = him.GetBoneTransform(HumanBodyBones.RightUpperArm).position;
                Bend(him, false, jaw + (shoulder - jaw).normalized * (.10f * metre), w, -Vector3.up - Ahead(Heading(him)) * .3f);
            }
        }
        const float Cover = .2f; float shield;
        // Both fists before the face, elbows in: a boxer's cover. It gives a little under each blow.
        void Block(float up)
        {
            var head = me.a.GetBoneTransform(HumanBodyBones.Head); if (head == null || up <= 0) return; float metre = Reach(me.a) / .52f; var ahead = Ahead(Heading(me.a)); var right = Vector3.Cross(Vector3.up, ahead);
            foreach (int side in new[] { -1, 1 }) { var goal = head.position + ahead * (.27f * metre) + right * (side * .10f * metre) + Vector3.up * ((side < 0 ? .06f : .01f) * metre); Bend(me.a, side < 0, goal, up, -Vector3.up + right * (side * .15f)); Fist(me.a, side < 0, up); }
        }
        Vector3 Jaw(float metre, Vector3 ahead, Vector3 side) => me.a.GetBoneTransform(HumanBodyBones.Head).position + Vector3.up * (.03f * metre) + ahead * ((.08f + shield) * metre) + side * (.06f * metre);
        /// <summary>How far the guard's knuckles are from the player's jaw right now, in metres for a man of normal height.</summary>
        public float Miss { get { var b = moves[Index]; if (b.drives.Length == 0) return 0; float metre = Reach(me.a) / .52f; var ahead = Ahead(Heading(me.a)); int i = nextBlow < b.blows.Length ? nextBlow : b.blows.Length - 1; if (i > 0 && Phase - b.blows[i - 1] < b.blows[i] - Phase) i--; var jaw = Jaw(metre, ahead, Vector3.Cross(Vector3.up, ahead) * -b.drives[i]); return Mathf.Abs(Vector3.Distance(jaw, them[b.guard].a.GetBoneTransform(HumanBodyBones.RightHand).position) / metre - .10f); } }
        // Closes a hand: every finger joint turns towards the palm.
        static void Fist(Animator a, bool left, float weight)
        {
            int first = (int)(left ? HumanBodyBones.LeftIndexProximal : HumanBodyBones.RightIndexProximal); var hand = a.GetBoneTransform(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand); var index = a.GetBoneTransform((HumanBodyBones)first); var little = a.GetBoneTransform((HumanBodyBones)(first + 9)); if (hand == null || index == null || little == null) return;
            var palm = Vector3.Cross(index.position - hand.position, little.position - hand.position).normalized * (left ? 1 : -1);
            for (int finger = 0; finger < 4; finger++)
            {
                var root = a.GetBoneTransform((HumanBodyBones)(first + finger * 3)); var next = a.GetBoneTransform((HumanBodyBones)(first + finger * 3 + 1)); if (root == null || next == null) continue; var axis = Vector3.Cross(next.position - root.position, palm).normalized; if (axis.sqrMagnitude < .5f) continue;
                // Fingers that are already bent need less.
                float bent = Mathf.Max(0, Vector3.SignedAngle(Vector3.ProjectOnPlane(next.position - root.position, palm), next.position - root.position, axis)), more = Mathf.Max(0, 70 - bent) * weight; root.rotation = Quaternion.AngleAxis(more, axis) * root.rotation;
                for (int joint = 1; joint < 3; joint++) { var t = a.GetBoneTransform((HumanBodyBones)(first + finger * 3 + joint)); if (t != null) t.rotation = Quaternion.AngleAxis(Mathf.Max(20, more) * weight, axis) * t.rotation; }
            }
        }
        /// <summary>That distance for each punch, in the frame in which it landed.</summary>
        public List<float> Landings { get; } = new List<float>();
        static float Reach(Animator a) { Vector3 P(HumanBodyBones q) => a.GetBoneTransform(q).position; return Vector3.Distance(P(HumanBodyBones.RightUpperArm), P(HumanBodyBones.RightLowerArm)) + Vector3.Distance(P(HumanBodyBones.RightLowerArm), P(HumanBodyBones.RightHand)); }
        // Upper arm and forearm reach for a point; the elbow keeps to the side it is on, drawn towards the hint. The hand keeps its angle to the forearm.
        static void Bend(Animator a, bool left, Vector3 goal, float weight, Vector3 hint)
        {
            var upper = a.GetBoneTransform(left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm); var lower = a.GetBoneTransform(left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm); var hand = a.GetBoneTransform(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand); if (upper == null || lower == null || hand == null) return;
            goal = Vector3.Lerp(hand.position, goal, weight); float l1 = Vector3.Distance(upper.position, lower.position), l2 = Vector3.Distance(lower.position, hand.position); var way = goal - upper.position; float d = Mathf.Clamp(way.magnitude, Mathf.Abs(l1 - l2) + .01f, (l1 + l2) * .985f); way.Normalize(); goal = upper.position + way * d;
            var out_ = Vector3.ProjectOnPlane(lower.position - upper.position, way).normalized; out_ = Vector3.ProjectOnPlane(Vector3.Lerp(out_, hint.normalized, weight * .6f), way).normalized; float along = (l1 * l1 - l2 * l2 + d * d) / (2 * d); var elbow = upper.position + way * along + out_ * Mathf.Sqrt(Mathf.Max(0, l1 * l1 - along * along));
            upper.rotation = Quaternion.FromToRotation(lower.position - upper.position, elbow - upper.position) * upper.rotation; lower.rotation = Quaternion.FromToRotation(hand.position - lower.position, goal - lower.position) * lower.rotation;
        }
        static void Keep(Body b) { b.hips = Hips(b.a); for (int k = 0; k < b.bones.Length; k++) b.pose[k] = k == 0 ? b.bones[0].rotation : b.bones[k].localRotation; }
        void Blend(Body b)
        {
            float w = Mathf.SmoothStep(0, 1, 1 - join / span); var hips = b.bones[0]; hips.SetPositionAndRotation(Vector3.Lerp(b.hips, hips.position, w), Quaternion.Slerp(b.pose[0], hips.rotation, w));
            for (int k = 1; k < b.bones.Length; k++) b.bones[k].localRotation = Quaternion.Slerp(b.pose[k], b.bones[k].localRotation, w);
            float under = at.y + Skin - b.outline.Lowest(); if (under > 0) hips.position += Vector3.up * under;
        }

        public void Press() { if (!Running || Rushing || Losing || pressed || !beats[Index].button || state > State.Window || beats[Index].Held || state == State.Approach && !Soon) return; pressed = true; }
        // A thumb that comes a moment early still counts.
        bool Soon => (beats[Index].open - Phase) * beats[Index].mine.length / beats[Index].speed < .15f;

        // After Update, so the bodies and the camera are placed in the same frame.
        void LateUpdate()
        {
            if (!Running) return;
            if (Input.GetKeyDown(KeyCode.Space) || button.Taken()) { Press(); if (Open && moves[Index].Held) held += .12f; }
            // A stalled frame must not skip a move, and still the fight may not last longer: what was lost is made up in the quiet parts.
            // Drawing a new level for the first time can take seconds. Nothing moves until the picture runs smoothly.
            // While the Unity Recorder is on, every saved frame is one fixed step of film, however long it took to draw.
            float now = Time.realtimeSinceStartup, real = TakedownClock.IsRecording ? TakedownClock.DeltaTime : now - last; last = now; if (waited < 90 && smooth < 3) { waited++; smooth = waited > 1 && real < .12f ? smooth + 1 : 0; real = 0; } real = Mathf.Min(real, Pace < 1 ? .1f : real) * Pace; float step = Mathf.Min(real, .1f); if (rush > 0) { Rush(step); return; } owed = Mathf.Min(owed + real - step, 2); if (owed > 0 && state != State.Window && join <= 0 && !(Index + 1 < beats.Length && beats[Index + 1].joined)) { float extra = Mathf.Min(owed, step * .6f); owed -= extra; step += extra; }
            Seconds += real; var b = moves[Index]; float left = step; if (halt > 0) { float part = Mathf.Min(halt, step); halt -= part; left -= part * .85f; } /* a fist that lands stops for an instant */ if (Index == 1 && words != null && words.text == hint) words.text = "";
            if (state == State.Window && b.Held) { bool on = Holding || button.Down || Input.GetKey(KeyCode.Space); held = Mathf.Max(0, held + (on ? step : -step * .8f)); if (held >= hold) pressed = true; }
            for (int turns = 0; left > 0 && turns < 6; turns++)
            {
                float goal = state == State.Approach ? b.open : state == State.After ? b.to : state == State.Window ? b.Late : b.hit, normal = b.speed / b.mine.length;
                if (state == State.Window && pressed) { state = State.Strike; continue; }
                float rate = state == State.Window && b.button ? (b.Late - b.open) / b.window : state == State.Strike ? normal * 1.6f : normal;
                float need = Mathf.Max(0, goal - Phase) / rate;
                // The picture in which a fist lands is always shown, however long the frames are.
                if (b.drives.Length > 0 && nextBlow < b.blows.Length && Phase < b.blows[nextBlow] && Phase + rate * left >= b.blows[nextBlow] && goal >= b.blows[nextBlow]) { Phase = b.blows[nextBlow]; break; }
                if (need > left) { Phase += rate * left; break; }
                Phase = goal; left -= need;
                if (state == State.Approach) { state = State.Window; if (b.button) button.Offer(); }
                else if (state == State.After) { if (Losing) { Fell(); return; } if (Index + 1 < beats.Length) { Enter(Index + 1); b = beats[Index]; if (b.joined) join = Join + step - left; /* only what is left of this frame belongs to the blend */ } else { Close(true); return; } }
                else if (state == State.Window && b.button) { Lose(); b = moves[Index]; }
                else { state = State.After; Struck(); }
            }
            bool blend = join > 0; if (blend) Before(step);
            Put(Index); Pair(Index, Phase); Others(step); graph.Evaluate(0); if (Losing) Fall(); else Rest(me, places[Index].hero.y); for (int k = 0; k < them.Length; k++) Settle(k);
            fighting = Mathf.MoveTowards(fighting, b.kind == Kind.Grapple && (state == State.Window || state == State.Strike) ? 1 : 0, step * 5); if (fighting > 0) Kick(them[b.guard]);
            if (blend) { Blend(me); Blend(them[b.guard]); if (join <= 0) frozen = false; }
            if (b.drives.Length > 0) Box(b);
            // Close the arms round his real neck, whatever the proportions of the two bodies.
            if (b.kind == Kind.Grapple) arms.ApplyStaged(Phase);
            while (nextCue < b.sounds.Length && Phase >= b.sounds[nextCue].phase) { var c = b.sounds[nextCue++]; if (c.clip != null) sound.PlayOneShot(c.clip, c.volume); }
            while (nextBlow < b.blows.Length && Phase >= b.blows[nextBlow]) { if (b.drives.Length > 0) Landings.Add(Miss); nextBlow++; knock = Mathf.Max(knock, .6f); if (b.drives.Length > 0) halt = .06f; var head = (b.kind == Kind.Struck ? me.a : them[b.guard].a).GetBoneTransform(HumanBodyBones.Head); Dust(head.position, 5, 1, .4f); }
            if (state == State.Window && b.Held) knock = Mathf.Max(knock, .32f);
            if (!landed && b.kind != Kind.Struck && Phase >= b.land) { landed = true; Dust(Hips(them[b.guard].a), 16, 2.6f, 1.1f); knock = Mathf.Max(knock, .7f); }
            if (Losing && !landed && Phase >= b.land) { landed = true; Dust(Hips(me.a), 16, 2.6f, 1.1f); knock = 1; }
            bool open = Open; button.Show(!open ? 0 : b.Held ? Mathf.Clamp01(held / hold) : 1 - Mathf.InverseLerp(b.open, b.Late, Phase), open, b.button && state != State.After, step);
            if (rig != null) { rig.slowLook.weight = Mathf.MoveTowards(rig.slowLook.weight, open && b.kind == Kind.Strike ? 1 : 0, step / .12f); rig.slowLook.enabled = rig.slowLook.weight > 0; }
            Look(step);
        }
        void Struck()
        {
            var b = moves[Index]; if (b.button && pressed) { Hits++; knock = 1; button.Landed(b.guard); } else knock = Mathf.Max(knock, b.button ? .25f : .6f);
            var chest = them[b.guard].a.GetBoneTransform(HumanBodyBones.Chest); if (chest != null && b.kind == Kind.Strike && !(b.pressure && b.blows.Length > 0)) Dust(chest.position, pressed ? 9 : 5, 1.1f, .55f);
        }
        // Whoever is not in this move: still running in, or already down.
        void Others(float step)
        {
            for (int k = 0; k < them.Length; k++)
            {
                if (moves[Index].guard == k) continue; var body = them[k]; int first = First(k);
                if (first > (Losing ? missed : Index))
                {
                    // Arrives the moment his turn comes. The legs run exactly as fast as he moves.
                    var p = places[first]; // Once the player is down there is nothing left to run for.
                    float speed = Losing ? Mathf.Clamp((body.away - 2.6f) * 2, 0, guards[k].pace) : Mathf.Clamp(body.away / Mathf.Max(.05f, Remaining(first)), .8f, guards[k].pace * 1.25f); body.away = Mathf.Max(.6f, body.away - speed * step); float dodge = Losing ? Mathf.Min(4.2f * step, 2.6f - body.aside) : 0; body.aside += dodge; // past the falling player, on the side away from the camera
                    var way = Ahead(beats[first].yaw); body.a.transform.SetPositionAndRotation(new Vector3(p.guard.x, at.y, p.guard.z) + way * body.away - Ahead(beats[Mathf.Min(missed, beats.Length - 1)].yaw + beats[Mathf.Min(missed, beats.Length - 1)].round) * body.aside, Quaternion.Euler(0, beats[first].yaw + 180, 0));
                    double t = body.plays == Run ? body.clips[Run].GetTime() : k * .21; Play(body, Run, (float)((t + step * speed / guards[k].pace) % run.length));
                }
                else { int i = Last(k); var clip = beats[i].theirs; Put(body, i); Play(body, i, Mathf.Min(clip.length * .999f, (float)body.clips[i].GetTime() + step)); }
            }
        }
        void Put(Body body, int i) => body.a.transform.SetPositionAndRotation(places[i].guard, Quaternion.Euler(0, places[i].turn, 0));
        float Remaining(int until)
        {
            var b = beats[Index]; float t = state == State.Approach ? (b.open - Phase) * b.mine.length / b.speed + b.Middle + b.After : state == State.After ? (b.to - Phase) * b.mine.length / b.speed : Mathf.InverseLerp(b.hit, b.open, Phase) * b.Middle + b.After;
            for (int i = Index + 1; i < until; i++) t += beats[i].Before + beats[i].Middle + beats[i].After; return t;
        }
        // Nothing of a body, standing or lying, may be under the ground.
        void Rest(Body b, float stand) { var p = b.a.transform.position; p.y = stand; b.a.transform.position = p; float under = at.y + Skin - b.outline.Lowest(); if (under > 0) b.a.transform.position = p + Vector3.up * under; }
        // Whoever is thrown down lies on the ground, whatever body it is.
        void Fall()
        {
            var t = me.a.transform; var p = t.position; p.y = places[Index].hero.y; t.position = p; float touch = p.y + at.y + Skin - me.outline.Lowest(), lies = Mathf.InverseLerp(1.0f, .6f, Hips(me.a).y + touch - p.y - at.y); p.y = Mathf.Lerp(Mathf.Max(p.y, touch), touch, lies); t.position = p;
        }
        void Settle(int k)
        {
            var b = them[k]; if (b.plays == Run) { Rest(b, at.y); return; }
            var move = moves[b.plays]; float phase = b.plays == Index ? Phase : (float)b.clips[b.plays].GetTime() / move.theirs.length; var p = b.a.transform.position; p.y = at.y + move.guardHeight.Evaluate(phase); b.a.transform.position = p;
        }
        void Dust(Vector3 where, int count, float speed, float size)
        {
            if (rig == null) return; bool low = where.y - at.y < 1.1f; if (low) where.y = at.y + .06f;
            for (int i = 0; i < count; i++)
            {
                var way = Quaternion.Euler(0, i * 360f / count + UnityEngine.Random.value * 20, 0) * Vector3.forward;
                (low ? rig.floorDust : rig.dust).Emit(new ParticleSystem.EmitParams { position = where + way * .3f, velocity = way * speed * UnityEngine.Random.Range(.6f, 1f) + Vector3.up * (low ? .1f : .4f), startSize = size * UnityEngine.Random.Range(.8f, 1.2f), startLifetime = UnityEngine.Random.Range(.6f, 1f), startColor = new Color(.62f, .45f, .32f, .6f), rotation = UnityEngine.Random.value * 360 }, 1);
            }
        }
        static readonly HumanBodyBones[] Ends = { HumanBodyBones.Head, HumanBodyBones.Hips, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot, HumanBodyBones.LeftHand, HumanBodyBones.RightHand };
        void Look(float step)
        {
            var b = moves[Index]; var p = places[Index]; knock = Mathf.MoveTowards(knock, 0, step * 3.4f);
            float near = 1 - .10f * Mathf.InverseLerp(b.from, b.to, Phase); var from = p.middle + Ahead(b.yaw + b.round) * b.away * near; from.y = at.y + b.high;
            if (travel < Travel) { travel = Mathf.Min(Travel, travel + step); from = Vector3.Lerp(viewFrom, from, Mathf.SmoothStep(0, 1, travel / Travel)); } viewAt = from;
            var shake = new Vector3(Mathf.Sin(Seconds * 71), Mathf.Sin(Seconds * 93 + 1), 0) * (knock * knock * .11f);
            // Both bodies stay in the picture, left of the button and between the two dark bars.
            Vector3 least = Vector3.one * 999, most = -least; var square = Quaternion.Euler(0, b.yaw + b.round + 180, 0); var back = Quaternion.Inverse(square);
            foreach (var a in new[] { me.a, them[b.guard].a }) foreach (var bone in Ends) { var q = back * (a.GetBoneTransform(bone).position - from); least = Vector3.Min(least, q); most = Vector3.Max(most, q); }
            var centre = square * ((least + most) * .5f) + from; float far = Mathf.Max(2, least.z), need = Mathf.Max((most.y - least.y) * .5f + .35f, 0) / .66f; need = Mathf.Max(need, ((most.x - least.x) * .5f + .45f) / (view.aspect * .66f));
            float fov = Mathf.Clamp(2 * Mathf.Atan(need / far) * Mathf.Rad2Deg, b.view, 66); if (wide <= 0) { wide = fov; aim = centre; } float follow = 1 - Mathf.Exp(-16 * step); wide = Mathf.Lerp(wide, fov, follow); aim = Vector3.Lerp(aim, centre, follow);
            float half = Mathf.Tan(wide * .5f * Mathf.Deg2Rad) * Vector3.Distance(aim, from); var turn = Quaternion.LookRotation(aim + square * new Vector3(half * view.aspect * .17f, -half * .12f, 0) - from);
            view.transform.SetPositionAndRotation(from + turn * shake, turn); view.fieldOfView = wide - (Open ? 2 * Mathf.InverseLerp(b.open, b.hit, Phase) : 0);
        }

        // The bodies and the camera stay as they are, behind the screen that says the mission has failed.
        void Fell()
        {
            Running = false; Lost = true; if (graph.IsValid()) graph.Destroy(); if (button != null) Destroy(button.gameObject); if (rig != null) { rig.slowLook.weight = 0; rig.slowLook.enabled = false; } if (words != null) words.text = "";
            done = null; var tell = failed; failed = null; tell?.Invoke(beats[missed].kind == Kind.Grapple ? "You let go of the guard. Keep HOLD pressed until the ring is full." : beats[missed].pressure ? "You let go of the strike. Keep STRIKE pressed until the ring is full." : "You missed the strike. Press STRIKE before the ring runs out.");
        }
        public void Cancel() { if (Running) Close(false); }
        void Close(bool finished)
        {
            Running = false; for (int i = 0; i < hidden.Length; i++) if (hidden[i] != null) hidden[i].enabled = shown[i]; if (graph.IsValid()) graph.Destroy(); if (button != null) Destroy(button.gameObject); if (rig != null) Destroy(rig.gameObject); if (sound != null) Destroy(sound); if (visual != null) Destroy(visual);
            if (stage != null) stage.SetActive(false); if (view != null) view.fieldOfView = usualView; if (words != null && words.text == hint) words.text = ""; var next = done; done = null; failed = null; if (finished) next?.Invoke();
        }
        void OnDisable() => Cancel();
    }

    // The outer points of a body, carried by its bones. Tells how low it really reaches, boots and clothes included.
    public sealed class BodyOutline
    {
        static readonly HumanBodyBones[] Bones = { HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot, HumanBodyBones.LeftToes, HumanBodyBones.RightToes, HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg, HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.Head, HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm, HumanBodyBones.LeftHand, HumanBodyBones.RightHand };
        readonly List<(Transform bone, Vector3[] points)> parts = new List<(Transform, Vector3[])>();
        // Call with the body in its neutral standing pose.
        public BodyOutline(Animator a, SkinnedMeshRenderer[] skins)
        {
            var bones = Bones.Select(a.GetBoneTransform).Where(t => t != null).Distinct().ToArray(); var ends = bones.Select(b => { var next = bones.Where(c => c != b && c.IsChildOf(b)).OrderBy(c => (c.position - b.position).sqrMagnitude).FirstOrDefault(); return next != null && !(b == bones.FirstOrDefault(x => x == a.GetBoneTransform(HumanBodyBones.Head))) ? next.position : b.position; }).ToArray();
            var at = bones.Select(b => b.position).ToArray(); var groups = bones.Select(_ => new List<Vector3>()).ToArray(); var mesh = new Mesh { hideFlags = HideFlags.HideAndDontSave }; var v = new List<Vector3>(); float reach = CharacterVisualScale.GameplayHeight * .22f;
            foreach (var skin in skins)
            {
                if (skin == null || !skin.enabled || !skin.gameObject.activeInHierarchy || skin.sharedMesh == null) continue; skin.BakeMesh(mesh, true); mesh.GetVertices(v); var m = skin.transform.localToWorldMatrix;
                foreach (var local in v)
                {
                    var p = m.MultiplyPoint3x4(local); int best = -1; float least = reach * reach;
                    for (int i = 0; i < bones.Length; i++) { var d = ends[i] - at[i]; float k = d.sqrMagnitude < .0001f ? 0 : Mathf.Clamp01(Vector3.Dot(p - at[i], d) / d.sqrMagnitude), far = (p - at[i] - d * k).sqrMagnitude; if (far < least) { least = far; best = i; } }
                    if (best >= 0) groups[best].Add(p);
                }
            }
            UnityEngine.Object.Destroy(mesh);
            for (int i = 0; i < bones.Length; i++)
            {
                if (groups[i].Count == 0) continue; var kept = new HashSet<Vector3>(); const int count = 120;
                for (int k = 0; k < count; k++) { float y = 1 - 2 * (k + .5f) / count, r = Mathf.Sqrt(1 - y * y), turn = k * 2.399963f; var way = new Vector3(Mathf.Cos(turn) * r, y, Mathf.Sin(turn) * r); var best = groups[i][0]; float most = Vector3.Dot(best, way); foreach (var p in groups[i]) { float d = Vector3.Dot(p, way); if (d > most) { most = d; best = p; } } kept.Add(bones[i].InverseTransformPoint(best)); }
                parts.Add((bones[i], kept.ToArray()));
            }
        }
        public float Lowest() { float low = float.MaxValue; foreach (var (bone, points) in parts) { var m = bone.localToWorldMatrix; foreach (var p in points) low = Mathf.Min(low, m.MultiplyPoint3x4(p).y); } return low; }
    }

    // The button of the opening fight: under the right thumb, with a ring that runs out and one mark for each guard.
    public sealed class FightButton : MonoBehaviour
    {
        sealed class Pad : MonoBehaviour, IPointerDownHandler, IPointerUpHandler { public bool taken; readonly HashSet<int> on = new HashSet<int>(); public bool Down => on.Count > 0; public void OnPointerDown(PointerEventData data) { taken = true; on.Add(data.pointerId); } public void OnPointerUp(PointerEventData data) => on.Remove(data.pointerId); void OnApplicationFocus(bool focus) { if (!focus) on.Clear(); } }
        Pad pad; ColdShape ring, plate, flash; ColdShape[] marks; TMP_Text word, under; bool fills; RectTransform button; CanvasGroup group; bool offered; float shine;
        public RectTransform Button => button;
        public bool Offered => offered;
        public bool Down => pad.Down;
        public bool Taken() { bool t = pad.taken; pad.taken = false; return t; }
        public static FightButton Create(int count)
        {
            var root = new GameObject("Opening fight / strike button", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 101; var scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = ColdTheme.Reference; scaler.matchWidthOrHeight = 1;
            var b = root.AddComponent<FightButton>(); b.Build(count); return b;
        }
        void Build(int count)
        {
            flash = ColdUI.Shape(Fill("Flash", transform, Vector2.zero, Vector2.one), ColdShape.Kind.Box, 0, Color.clear); flash.raycastTarget = false;
            // The whole lower right of the screen takes the press; nobody should have to aim.
            var area = Fill("Press area", transform, new Vector2(.45f, 0), new Vector2(1, .78f)); ColdUI.Shape(area, ColdShape.Kind.Box, 0, new Color(0, 0, 0, .004f)).raycastTarget = true; pad = area.gameObject.AddComponent<Pad>();
            Rect safe = Screen.safeArea; var inside = Fill("Safe area", transform, new Vector2(safe.xMin / Mathf.Max(1, Screen.width), safe.yMin / Mathf.Max(1, Screen.height)), new Vector2(safe.xMax / Mathf.Max(1, Screen.width), safe.yMax / Mathf.Max(1, Screen.height)));
            button = Box("Strike", inside, new Vector2(-270, 290), Vector2.one * 172); button.anchorMin = button.anchorMax = new Vector2(1, 0); group = button.gameObject.AddComponent<CanvasGroup>(); group.blocksRaycasts = false; group.alpha = 0;
            plate = ColdUI.Shape(button, ColdShape.Kind.Circle, 0, Dark(.94f)); var track = ColdTheme.Text; track.a = .16f; Ring("Track", 206, track); ring = Ring("Time left", 206, ColdTheme.Yellow);
            word = ColdUI.Text(button, "Word", "STRIKE", 0, 0, 164, 56, 42, 800, ColdTheme.Text, true, TextAlignmentOptions.Midline); Middle(word.rectTransform, Vector2.zero);
            under = ColdUI.Text(button, "Under", "", 0, 0, 164, 34, 26, 700, ColdTheme.Text, true, TextAlignmentOptions.Midline); Middle(under.rectTransform, new Vector2(0, -26));
            marks = new ColdShape[count]; for (int i = 0; i < count; i++) marks[i] = ColdUI.Shape(Box("Guard " + (i + 1), button, new Vector2((i - (count - 1) * .5f) * 36, 134), Vector2.one * 19), ColdShape.Kind.Circle, 0, track);
        }
        static Color Dark(float a) { var c = ColdTheme.Ink; c.a = a; return c; }
        ColdShape Ring(string name, float size, Color color) => ColdUI.Shape(Box(name, button, Vector2.zero, Vector2.one * size), ColdShape.Kind.Ring, 11, color);
        static RectTransform Fill(string name, Transform parent, Vector2 min, Vector2 max) { var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(parent, false); r.anchorMin = min; r.anchorMax = max; r.offsetMin = r.offsetMax = Vector2.zero; return r; }
        static RectTransform Box(string name, Transform parent, Vector2 at, Vector2 size) { var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(parent, false); Middle(r, at); r.sizeDelta = size; return r; }
        static void Middle(RectTransform r, Vector2 at) { r.anchorMin = r.anchorMax = r.pivot = Vector2.one * .5f; r.anchoredPosition = at; }
        public void Wait(bool hold, bool pressure = false) { word.text = hold ? "HOLD" : "STRIKE"; fills = hold || pressure; under.text = pressure ? "HOLD" : ""; Middle(word.rectTransform, new Vector2(0, pressure ? 12 : 0)); offered = false; plate.color = Dark(.94f); word.color = ColdTheme.Text; pad.taken = false; }
        public void Offer() { offered = true; button.localScale = Vector3.one * 1.18f; }
        public void Landed(int index) { marks[index].color = ColdTheme.Yellow; plate.color = ColdTheme.Yellow; word.color = ColdTheme.Ink; button.localScale = Vector3.one * .9f; shine = 1; offered = false; }
        public void Missed(bool hold) { word.text = hold ? "HOLD" : "STRIKE"; offered = false; plate.color = Dark(.94f); word.color = ColdTheme.Alert; ring.Amount = 0; }
        public void Show(float amount, bool open, bool ready, float step)
        {
            if (!open) offered = false; ring.Amount = amount; ring.color = fills ? ColdTheme.Yellow : Color.Lerp(ColdTheme.Alert, ColdTheme.Yellow, Mathf.Clamp01(amount * 2)); shine = Mathf.MoveTowards(shine, 0, step * 5);
            group.alpha = Mathf.MoveTowards(group.alpha, offered || shine > 0 ? 1 : ready ? .4f : 0, step * 9); button.localScale = Vector3.Lerp(button.localScale, Vector3.one, 1 - Mathf.Exp(-12 * step)); flash.color = new Color(1, .93f, .8f, shine * .16f);
        }
    }
}
