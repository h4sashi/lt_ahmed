using UnityEngine;
using System.Collections.Generic;

    public static class Sounds 
    {
        /// <summary>
        /// 
        /// </summary>
        public static void MakeSound(Sound sound) 
        {
            if (sound == null || sound.range <= 0f) return;
            // Hearing includes trigger/child hitboxes and is independent of camera raycast layers.
            Collider[] col = Physics.OverlapSphere(sound.pos, sound.range, Physics.AllLayers, QueryTriggerInteraction.Collide);
            var notified = new HashSet<IHear>();

            for (int i = 0; i < col.Length; i++)
            {
                IHear hearer = col[i].GetComponentInParent<IHear>();
                if (hearer != null && notified.Add(hearer))
                    hearer.RespondToSound(sound);
            }
        }
    }
