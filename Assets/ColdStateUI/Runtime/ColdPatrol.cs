using UnityEngine;

namespace SleepySailor.ColdStateUI
{
    /// <summary>Scenery only: walks a figure between two points and back. No AI and no navigation.</summary>
    public sealed class ColdPatrol : MonoBehaviour
    {
        public Vector3 from, to;
        public float speed = .98f, turnSeconds = 1.1f, offset;
        void Update() => Pose(Time.unscaledTime + offset);
        public void Pose(float time)
        {
            float walk = Mathf.Max(.1f, Vector3.Distance(from, to) / speed), t = Mathf.Repeat(time, (walk + turnSeconds) * 2);
            bool back = t >= walk + turnSeconds; if (back) t -= walk + turnSeconds;
            Vector3 a = back ? to : from, b = back ? from : to;
            transform.localPosition = Vector3.Lerp(a, b, t / walk);
            transform.localRotation = Quaternion.LookRotation(b - a) * Quaternion.Euler(0, Mathf.SmoothStep(0, 180, (t - walk) / turnSeconds), 0);
        }
    }
}
