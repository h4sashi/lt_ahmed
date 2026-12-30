using UnityEngine;

namespace LtAhmed.Missions
{
    // A leaking pipe: it hisses, blows and rests. While it blows nobody sees through it, and everybody can walk through it.
    public sealed class SteamLeak : MonoBehaviour
    {
        public float hiss = 1, blow = 5, rest = 11, offset;
        public ParticleSystem steam; [Tooltip("On the obstacle layer, so only sight is stopped.")] public GameObject block;
        public AudioSource sound; public MissionFlowController flow;
        public bool Blowing { get; private set; }
        public bool Hissing { get; private set; }
        public int Blows { get; private set; }
        float clock;
        void Awake()
        {
            clock = offset; if (block != null) block.SetActive(false); if (sound == null) return;
            const int rate = 22050; var data = new float[rate * 2]; var dice = new System.Random(8); float low = 0; for (int i = 0; i < data.Length; i++) { float d = (float)dice.NextDouble() * 2 - 1; low += (d - low) * .4f; data[i] = (d - low) * .5f; }
            sound.clip = AudioClip.Create("Steam", data.Length, 1, rate, false); sound.clip.SetData(data, 0); sound.loop = true;
        }
        void Update()
        {
            clock = Mathf.Repeat(clock + Time.deltaTime, hiss + blow + rest); Hissing = clock < hiss; bool now = clock >= hiss && clock < hiss + blow;
            if (now != Blowing) { Blowing = now; if (now) Blows++; if (block != null) block.SetActive(now); }
            if (steam != null) { var e = steam.emission; e.rateOverTimeMultiplier = now ? 16 : Hissing ? 3 : 0; }
            if (sound == null) return; bool quiet = flow == null || flow.manager == null || flow.manager.MissionEnded; float want = quiet ? 0 : now ? .5f : Hissing ? .22f : 0;
            sound.volume = Mathf.MoveTowards(sound.volume, want, Time.deltaTime * 1.5f); if (sound.volume > 0 && !sound.isPlaying) sound.Play(); else if (sound.volume <= 0 && sound.isPlaying) sound.Stop();
        }
        void OnDisable() { Blowing = Hissing = false; if (block != null) block.SetActive(false); }
    }
}
