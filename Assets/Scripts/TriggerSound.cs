using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TriggerSound : MonoBehaviour
{

    [SerializeField] private AudioSource source = null;

    public float soundRange = 25f;
    [HideInInspector]public float soundRangeValue;

    [SerializeField] private Sound.SoundType soundType = Sound.SoundType.Danger;
    private bool deathSoundEmitted;
    public int EmittedSoundCount { get; private set; }
    public Vector3 LastEmittedPosition { get; private set; }
   
    private void Start() {
        soundRangeValue = soundRange;
    }
  


    private void OnDrawGizmos()
    {
        Gizmos.color = Color.blue;
        //Gizmos.DrawSphere(transform.position, soundRange);
        Gizmos.DrawWireSphere(transform.position, soundRange);
    }

    public void PlaySound()
    {

        var victim = GetComponentInParent<NPCController>();
        bool death = victim != null && victim.isDead;
        if (death ? deathSoundEmitted : source != null && source.isPlaying) return;
        // An AudioSource is optional presentation. It must not swallow the death event.
        // Deduplicate the death independently of audio playback or multiple callers.
        if (death) deathSoundEmitted = true;
        if (source != null && source.isActiveAndEnabled && source.clip != null && !source.isPlaying)
            source.Play();
        LastEmittedPosition = transform.position;
        EmittedSoundCount++;
        var sound = new Sound(LastEmittedPosition, soundRange, soundType, death ? victim.GetInstanceID() : 0);
        Sounds.MakeSound(sound);
    }


    
}
