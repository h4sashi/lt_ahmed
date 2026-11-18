using UnityEngine;

    [System.Serializable]
    public class Sound
    {
        public enum SoundType {Default = -1, Interesting, Danger}; 
        
        public Sound(Vector3 _pos, float _range, SoundType _type = SoundType.Default, int subjectInstanceId = 0)
        {
            soundType = _type;
            
            pos = _pos;

            range = _range;
            SubjectInstanceId = subjectInstanceId;
        }
        
        public readonly SoundType soundType;
        
        public readonly Vector3 pos;
        // Optional identity for a death sound; no Transform is shared or followed.
        public int SubjectInstanceId { get; }

        /// <summary>
        /// This the intensity of the sound.
        /// </summary>
        public readonly float range;
    }

