using UnityEngine;

    [System.Serializable]
    public class Sound
    {
        public enum SoundType {Default = -1, Interesting, Danger}; 
        
        public Sound(Vector3 _pos, float _range, SoundType _type = SoundType.Default, int subjectInstanceId = 0,
            float? inspectionDuration = null)
        {
            soundType = _type;
            
            pos = _pos;

            range = _range;
            SubjectInstanceId = subjectInstanceId;
            InspectionDuration = inspectionDuration.HasValue ? Mathf.Max(0f, inspectionDuration.Value) : (float?)null;
        }
        
        public readonly SoundType soundType;
        
        public readonly Vector3 pos;
        // Optional identity for a death sound; no Transform is shared or followed.
        public int SubjectInstanceId { get; }
        // When supplied, inspect only this noise position for these seconds, then return to patrol.
        // Other sounds retain the listener's normal inspection route and timing.
        public float? InspectionDuration { get; }

        /// <summary>
        /// This the intensity of the sound.
        /// </summary>
        public readonly float range;
    }

