using UnityEngine;
using UnityEngine.AI;

namespace LtAhmed.Missions
{
    // Keeps a guard's legs in step with the ground while an opening films their patrol. The patrol
    // AI switches straight between standing and walking; this eases the pose and matches its pace.
    [DisallowMultipleComponent, DefaultExecutionOrder(100)]
    public sealed class PatrolStride : MonoBehaviour
    {
        // Ground covered per second by the walk at normal playback, for a guard of gameplay height.
        const float WalkMetresPerSecond = 2.35f;
        const float WalkBlend = .34f, EasePerSecond = 1.3f;
        static readonly int Speed = Animator.StringToHash("Speed");

        Animator animator;
        NavMeshAgent agent;
        float wanted, shown, written, pace, normalPace;
        // Set for a guard who is held where he is: his legs stop as well.
        [System.NonSerialized] public bool still;

        void Awake()
        {
            animator = GetComponent<Animator>();
            agent = GetComponent<NavMeshAgent>();
            if (animator == null || agent == null) { enabled = false; return; }
            wanted = shown = written = animator.GetFloat(Speed);
            pace = normalPace = animator.speed;
        }

        void Update()
        {
            // Any value this did not write is a new order from the patrol AI.
            float current = animator.GetFloat(Speed);
            if (!Mathf.Approximately(current, written)) wanted = current;
            float speed = agent.enabled ? agent.velocity.magnitude : 0f;
            bool walking = wanted > .01f && wanted <= WalkBlend + .01f;
            float target = still ? 0f : walking ? wanted * Mathf.InverseLerp(.1f, 1.4f, speed) : wanted;
            shown = Mathf.MoveTowards(shown, target, EasePerSecond * Time.deltaTime);
            animator.SetFloat(Speed, shown);
            written = animator.GetFloat(Speed);
            float share = Mathf.Clamp01(shown / WalkBlend);
            float matched = walking ? Mathf.Lerp(1f, Mathf.Clamp(speed / WalkMetresPerSecond, .6f, 1.7f), share) : 1f;
            pace = Mathf.MoveTowards(pace, normalPace * matched, 4f * Time.deltaTime);
            animator.speed = pace;
        }

        void OnDisable()
        {
            if (animator == null) return;
            animator.SetFloat(Speed, wanted);
            animator.speed = normalPace;
        }
    }
}
