using System.Collections.Generic;
using UnityEngine;

namespace LtAhmed.Missions
{
    // The storm over ALVEOLI ABYSS: drops that land where the ground really is, rings on the puddles, far lightning and one warm light that jumps to the nearest lamp.
    [DisallowMultipleComponent]
    public sealed class PitStorm : MonoBehaviour
    {
        public AlveoliPit pit; [Tooltip("Instead of the pit, for the fuel plant.")] public VisionsSite site;
        MissionFlowController Flow => site != null ? site.flow : pit != null ? pit.flow : null;
        Vector3 Eye => site != null ? site.Eye : pit.Eye;
        bool Dry => site != null ? site.Dry : pit.Dry;
        [Header("Water on the ground")]
        [Tooltip("The rings and the little crowns a drop makes. Both are fed from here and never emit by themselves.")]
        public ParticleSystem rings, crowns;
        [Tooltip("Drops that land in view, per second.")]
        public float drops = 540f;
        [Tooltip("Half the width and depth of the wet patch round whoever is watched.")]
        public Vector2 reach = new Vector2(19, 14);
        [Tooltip("x, z, half width and half depth of each puddle.")]
        public Vector4[] puddles = System.Array.Empty<Vector4>();
        public float puddleRings = 34f;
        [Tooltip("Dry rooms.")]
        public Bounds[] shelters = System.Array.Empty<Bounds>();

        [Header("Light")]
        public Light sky; public Light lamp; public Vector3[] lamps = System.Array.Empty<Vector3>();
        public float lampPower = 26f, lampReach = 11f;
        [Tooltip("Seconds between two flashes. The flash is far away and soft: it swells and fades, it does not flicker.")]
        public Vector2 pause = new Vector2(17, 34); public float flash = 1.1f;
        public int Landed { get; private set; }
        public int Flashes { get; private set; }

        readonly HashSet<Collider> unseen = new HashSet<Collider>();
        AudioSource sound; AudioClip thunder; float calm, next = 8f, bolt = -1, thunderAt = -1, due, ripple;

        void Awake()
        {
            if (sky != null) calm = sky.intensity;
            foreach (var c in FindObjectsByType<Collider>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (c.name.StartsWith("Sight") || c.name.StartsWith("Camera volume")) unseen.Add(c);
            const int rate = 22050; var dice = new System.Random(5); var data = new float[rate * 5]; float low = 0, deep = 0;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)rate, d = (float)dice.NextDouble() * 2 - 1; low += (d - low) * .035f; deep += (low - deep) * .06f;
                float roll = .55f + .45f * Mathf.Sin(t * 5.3f + Mathf.Sin(t * 2.1f) * 2), env = Mathf.Clamp01(t / .25f) * Mathf.Exp(-t * .75f) * Mathf.Clamp01(5 - t);
                data[i] = Mathf.Clamp((deep * 7 + low * 1.1f) * roll * env, -1, 1);
            }
            thunder = AudioClip.Create("Far thunder", data.Length, 1, rate, false); thunder.SetData(data, 0);
            sound = gameObject.AddComponent<AudioSource>(); sound.playOnAwake = false;
        }
        void OnDisable() { if (sky != null) sky.intensity = calm; }

        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0 || Flow == null || Flow.manager == null) return;
            Sky(dt); Lamp(dt); if (Dry) return;
            due = Mathf.Min(due + drops * dt, 40); ripple = Mathf.Min(ripple + puddleRings * dt, 6);
            var at = Eye;
            for (; due >= 1; due--) Land(at + new Vector3(Random.Range(-reach.x, reach.x), 0, Random.Range(-reach.y, reach.y) + 4), false);
            for (; ripple >= 1; ripple--)
            {
                if (puddles.Length == 0) break; var p = puddles[Random.Range(0, puddles.Length)]; if (Mathf.Abs(p.x - at.x) > reach.x + 4 || Mathf.Abs(p.y - at.z - 4) > reach.y + 4) continue;
                var q = Random.insideUnitCircle * .8f; Land(new Vector3(p.x + q.x * p.z, at.y, p.y + q.y * p.w), true);
            }
        }
        void Land(Vector3 at, bool puddle)
        {
            foreach (var s in shelters) if (at.x > s.min.x && at.x < s.max.x && at.z > s.min.z && at.z < s.max.z) return;
            if (!Physics.Raycast(new Vector3(at.x, at.y + 14, at.z), Vector3.down, out var hit, 32, 1, QueryTriggerInteraction.Ignore) || hit.normal.y < .8f || unseen.Contains(hit.collider)) return;
            Landed++; var p = new ParticleSystem.EmitParams { position = hit.point + Vector3.up * .11f };
            p.startSize = puddle ? Random.Range(1.1f, 1.9f) : Random.Range(.42f, .82f); p.startLifetime = puddle ? Random.Range(.8f, 1.2f) : Random.Range(.28f, .45f); rings.Emit(p, 1);
            p.startSize = puddle ? Random.Range(.5f, .7f) : Random.Range(.38f, .68f); p.startLifetime = Random.Range(.16f, .26f); crowns.Emit(p, 1);
        }
        void Sky(float dt)
        {
            if (sky == null) return; next -= dt;
            if (next <= 0 && !Dry) { next = Random.Range(pause.x, pause.y); bolt = 0; thunderAt = Random.Range(1.3f, 2.6f); Flashes++; }
            float add = 0; if (bolt >= 0) { bolt += dt; add = flash * Mathf.Clamp01(bolt / .12f) * Mathf.Exp(-Mathf.Max(0, bolt - .12f) * 3.4f); if (bolt > 2.4f) bolt = -1; }
            sky.intensity = calm + add;
            if (thunderAt > 0) { thunderAt -= dt; if (thunderAt <= 0) sound.PlayOneShot(thunder, .5f); }
        }
        void Lamp(float dt)
        {
            if (lamp == null || lamps.Length == 0) return; var at = Eye; float best = float.MaxValue; int near = 0;
            for (int i = 0; i < lamps.Length; i++) { float d = (lamps[i].x - at.x) * (lamps[i].x - at.x) + (lamps[i].z - at.z) * (lamps[i].z - at.z); if (d < best) { best = d; near = i; } }
            // It moves only while it is dark, so the change is never seen.
            bool here = (lamp.transform.position - lamps[near]).sqrMagnitude < .01f; float want = here && !Dry ? lampPower * Mathf.Clamp01((lampReach - Mathf.Sqrt(best)) / 3.5f) : 0;
            lamp.intensity = Mathf.MoveTowards(lamp.intensity, want, lampPower * 3 * dt); if (!here && lamp.intensity <= .01f) lamp.transform.position = lamps[near];
        }
    }
}
