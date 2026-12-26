using System;
using System.Collections.Generic;
using UnityEngine;

namespace SleepySailor.ColdStateUI
{
    /// <summary>Keeps the campfire group alive: one person talks, the others look at them, nod, shake their heads or
    /// shift about, and then somebody else speaks. Scenery only.</summary>
    public sealed class ColdGathering : MonoBehaviour
    {
        [Serializable] public sealed class Person { public Animator body; public bool seated; }
        public List<Person> people = new List<Person>();
        const float Blend = .45f, Turn = 2.6f, Share = .7f, Widest = 62;
        sealed class Mind { public Animator body; public bool seated; public Transform root, neck, head; public float next; public Vector3 gaze; public int watching = -1; }
        readonly List<Mind> minds = new List<Mind>();
        int speaker = -1; float topic; System.Random dice;
        public int Speaker => speaker;

        void Start()
        {
            dice = new System.Random();
            foreach (var person in people)
            {
                if (person.body == null || !person.body.isHuman) continue;
                var mind = new Mind { body = person.body, seated = person.seated, root = person.body.transform, neck = person.body.GetBoneTransform(HumanBodyBones.Neck), head = person.body.GetBoneTransform(HumanBodyBones.Head) };
                mind.gaze = mind.root.forward; mind.next = Time.unscaledTime + Range(1, 7); minds.Add(mind);
            }
            topic = Time.unscaledTime + .4f;
        }
        float Range(float least, float most) => Mathf.Lerp(least, most, (float)dice.NextDouble());

        void Update()
        {
            if (minds.Count < 2) return; float now = Time.unscaledTime;
            if (now >= topic)
            {
                if (speaker >= 0) Play(minds[speaker], "Rest");
                int before = speaker; do speaker = dice.Next(minds.Count); while (speaker == before);
                Play(minds[speaker], "Talk"); minds[speaker].next = now + 99; if (before >= 0) minds[before].next = now + Range(2, 5);
                for (int i = 0; i < minds.Count; i++) minds[i].watching = i == speaker || dice.Next(5) == 0 ? Other(i) : speaker;
                topic = now + Range(5, 9);
            }
            for (int i = 0; i < minds.Count; i++)
            {
                var mind = minds[i]; if (i == speaker || now < mind.next) continue;
                string[] ways = mind.seated ? new[] { "Nod", "Nod", "Shake" } : new[] { "Nod", "Listen", "Look", "Shift", "Shake" };
                Play(mind, ways[dice.Next(ways.Length)]); mind.next = now + Range(5, 11);
            }
        }
        int Other(int self) { int pick; do pick = dice.Next(minds.Count); while (pick == self); return pick; }

        // Heads move on their own layer. A seated person talks with the arms and head; a standing one with the whole body.
        static void Play(Mind mind, string what)
        {
            if (what == "Nod" || what == "Shake") { mind.body.CrossFadeInFixedTime(what, Blend * .6f, mind.body.GetLayerIndex("Head")); return; }
            mind.body.CrossFadeInFixedTime(what, Blend, mind.seated ? mind.body.GetLayerIndex("Arms") : 0);
        }

        void LateUpdate()
        {
            float step = 1 - Mathf.Exp(-Turn * Time.unscaledDeltaTime);
            foreach (var mind in minds)
            {
                if (mind.head == null) continue; Vector3 ahead = mind.root.forward, want = ahead;
                if (mind.watching >= 0 && minds[mind.watching].head != null) want = (minds[mind.watching].head.position - mind.head.position).normalized;
                want = Vector3.RotateTowards(ahead, want, Widest * Mathf.Deg2Rad, 0); mind.gaze = Vector3.Slerp(mind.gaze, want, step);
                // Added on top of the animation, so a nod is still a nod.
                var turn = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(ahead, mind.gaze), Share);
                if (mind.neck != null) { mind.neck.rotation = Quaternion.Slerp(Quaternion.identity, turn, .4f) * mind.neck.rotation; mind.head.rotation = Quaternion.Slerp(Quaternion.identity, turn, .6f) * mind.head.rotation; }
                else mind.head.rotation = turn * mind.head.rotation;
            }
        }
    }
}
