using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TriggerSound : MonoBehaviour
{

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
        // Only tells guards within earshot. The audible part is the takedown's own
        // recording, played by PlayerScript. Each death is reported once.
        if (death && deathSoundEmitted) return;
        if (death) deathSoundEmitted = true;
        LastEmittedPosition = transform.position;
        EmittedSoundCount++;
        var sound = new Sound(LastEmittedPosition, soundRange, soundType, death ? victim.GetInstanceID() : 0);
        Sounds.MakeSound(sound);
    }


    
}
