using UnityEngine;

namespace LtAhmed.Missions
{
    // A few hundredths of a unit of movement for the gameplay camera on a moving train. The player can switch it off, and the choice is kept.
    [DefaultExecutionOrder(400)]
    public sealed class TrainSway : MonoBehaviour
    {
        const string Key = "TrainSwayOff";
        [Range(0, .05f)] public float most = .045f;
        public bool Moving { get; set; }
        public static bool On { get => PlayerPrefs.GetInt(Key, 0) == 0; set { PlayerPrefs.SetInt(Key, value ? 0 : 1); PlayerPrefs.Save(); } }
        void LateUpdate()
        {
            var view = Camera.main; if (!Moving || view == null || Time.timeScale <= 0 || !On) return; float t = Time.time;
            view.transform.position += view.transform.up * (Mathf.Sin(t * 6.1f) * .5f + Mathf.Sin(t * 3.7f) * .3f) * most + view.transform.right * Mathf.Sin(t * 2.3f) * .2f * most;
        }
    }
}
