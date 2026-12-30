using System;
using UnityEngine;

namespace LtAhmed.Missions
{
    // What moves around the opening fight: birds that take off, dry bushes in the wind, a truck on its way to the gate, flags and flames.
    // It lies under the staged fighters, so it is gone when they are. Only a look: nothing here can be touched.
    public sealed class FightScenery : MonoBehaviour
    {
        [Serializable] public sealed class Bird { public Transform body, left, right; [Tooltip("Zero: sits on the ground until somebody comes near. Otherwise it circles this far out.")] public float circle; [NonSerialized] public float up = -1; [NonSerialized] public Vector3 from; }
        [Serializable] public sealed class Roller { public Transform ball; public float speed = 4, size = .6f; }
        public OpeningFight fight; public Bird[] birds = Array.Empty<Bird>(); public Roller[] rollers = Array.Empty<Roller>(); public Transform[] flags = Array.Empty<Transform>(), flames = Array.Empty<Transform>();
        [Tooltip("Drives along this line, slows down and stops at its end.")] public Transform truck; public Vector3 truckFrom, truckTo; public float truckSpeed = 9;
        [Tooltip("Birds take off when the player is this near.")] public float shy = 11;
        float time, gone; Quaternion[] hang; Vector3[] tall;

        void OnEnable()
        {
            time = gone = 0; foreach (var b in birds) { b.from = b.body.position; b.up = -1; } hang ??= Array.ConvertAll(flags, f => f.localRotation); tall ??= Array.ConvertAll(flames, f => f.localScale); if (truck != null) Drive(0);
        }
        void Update()
        {
            float step = Mathf.Min(Time.deltaTime, .05f) * (fight != null ? fight.Pace : 1); time += step; var hero = fight != null ? fight.Hero : null;
            for (int i = 0; i < birds.Length; i++) Fly(birds[i], i, step, hero != null ? hero.transform.position : Vector3.one * 999);
            for (int i = 0; i < rollers.Length; i++)
            {
                // The wind comes from the west, in gusts. They hop a little and turn as fast as they roll.
                var r = rollers[i]; float gust = .65f + .35f * Mathf.Sin(time * 1.3f + i * 2.1f), way = r.speed * gust * step; var p = r.ball.position; p.x += way; p.z += Mathf.Sin(time * .7f + i) * .5f * step; p.y = r.size * (.92f + .5f * Mathf.Abs(Mathf.Sin(time * 2.4f + i * 1.7f)) * gust); r.ball.position = p; r.ball.Rotate(0, 0, -way / r.size * Mathf.Rad2Deg, Space.World);
            }
            for (int i = 0; i < flags.Length; i++) flags[i].localRotation = hang[i] * Quaternion.Euler(0, 11 * Mathf.Sin(time * 3.1f + i) + 5 * Mathf.Sin(time * 7.3f + i * 2), 0);
            for (int i = 0; i < flames.Length; i++) { float k = Mathf.PerlinNoise(time * 5, i * 9.7f); flames[i].localScale = Vector3.Scale(tall[i], new Vector3(.85f + .3f * k, .7f + .6f * k, 1)); if (Camera.main != null) { var d = flames[i].position - Camera.main.transform.position; d.y = 0; if (d.sqrMagnitude > .01f) flames[i].rotation = Quaternion.LookRotation(d); } }
            if (truck != null) Drive(step);
        }
        void Drive(float step)
        {
            float whole = Vector3.Distance(truckFrom, truckTo), left = whole - gone; gone = Mathf.Min(whole, gone + Mathf.Min(truckSpeed, left * .7f) * step); var at = Vector3.Lerp(truckFrom, truckTo, gone / whole); at.y += .025f * Mathf.Sin(time * 13) * Mathf.Clamp01(left * .2f); truck.SetPositionAndRotation(at, Quaternion.LookRotation(truckTo - truckFrom));
        }
        void Fly(Bird b, int i, float step, Vector3 player)
        {
            float beat;
            if (b.circle > 0)
            {
                float a = time * .45f + i * 2.4f, h = 1.2f * Mathf.Sin(time * .6f + i); b.body.SetPositionAndRotation(b.from + new Vector3(Mathf.Cos(a) * b.circle, h, Mathf.Sin(a) * b.circle), Quaternion.Euler(0, -a * Mathf.Rad2Deg, 18)); beat = 12 + 16 * Mathf.Max(0, Mathf.Sin(time * .8f + i)) * Mathf.Sin(time * 9 + i); // mostly gliding
            }
            else
            {
                if (b.up < 0) { var d = player - b.from; d.y = 0; if (d.magnitude < shy + i % 4) b.up = 0; b.body.localRotation = Quaternion.Euler(24 * Mathf.Max(0, Mathf.Sin(time * 5 + i * 1.9f)), i * 73, 0); beat = -62; }
                else
                {
                    b.up += step; float t = b.up, side = b.from.x < player.x ? -1 : 1; var way = new Vector3(side * (.7f + i % 3 * .25f), 0, 1 - i % 5 * .25f).normalized; var at = b.from + way * (1.6f * t * t + 2.4f * t) + Vector3.up * (4.2f * t * Mathf.Clamp01(.5f + t)); b.body.SetPositionAndRotation(at, Quaternion.LookRotation(way) * Quaternion.Euler(-22, 0, 0)); beat = 52 * Mathf.Sin(t * 34 + i);
                }
            }
            b.left.localRotation = Quaternion.Euler(0, 0, -beat); b.right.localRotation = Quaternion.Euler(0, 0, beat);
        }
    }
}
