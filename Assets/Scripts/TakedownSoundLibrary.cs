using System;
using UnityEngine;

// One shared set of takedown sounds for every mission scene, keyed by PairedTakedown.animatorId.
public sealed class TakedownSoundLibrary : ScriptableObject
{
    [Serializable]
    public sealed class Entry
    {
        public string name;
        public int animatorId;
        public AudioClip clip;
        [Tooltip("Point in the attacker animation (0-1) at which the recording starts.")]
        [Range(0f, 1f)] public float startPhase;
    }

    public Entry[] entries = Array.Empty<Entry>();
    static TakedownSoundLibrary loaded;

    // Loading during scene start decodes the recordings before the first attack.
    public static TakedownSoundLibrary Load()
    {
        if (loaded == null) loaded = Resources.Load<TakedownSoundLibrary>("TakedownSounds");
        return loaded;
    }

    public static bool TryGet(int animatorId, out AudioClip clip, out float startPhase)
    {
        clip = null;
        startPhase = 0f;
        TakedownSoundLibrary library = Load();
        if (library == null) return false;
        foreach (Entry entry in library.entries)
        {
            if (entry == null || entry.animatorId != animatorId || entry.clip == null) continue;
            clip = entry.clip;
            startPhase = entry.startPhase;
            return true;
        }
        return false;
    }
}
