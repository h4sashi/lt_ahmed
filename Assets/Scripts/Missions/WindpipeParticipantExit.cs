using UnityEngine;

namespace LtAhmed.Missions
{
    // Owns world movement once the conversation ends. Animation supplies only an in-place gait.
    // No coroutine or animation event can restart this one-shot journey.
    public sealed class WindpipeParticipantExit
    {
        readonly MissionCinematicController.StagedActor stage;
        readonly Vector3 start, destination;
        readonly Quaternion initialRotation, heading;
        readonly float startTime, duration;
        float elapsed;
        public bool Arrived { get; private set; }

        public WindpipeParticipantExit(MissionCinematicController.StagedActor actor, float departureTime)
        {
            stage=actor;
            start=new Vector3(actor.start.x,actor.animator.transform.position.y,actor.start.z);
            destination=new Vector3(actor.end.x,start.y,actor.end.z);
            initialRotation=actor.animator.transform.rotation;
            heading=Quaternion.LookRotation(destination-start,Vector3.up);
            startTime=departureTime;
            duration=Mathf.Max(.1f,actor.moveEnd-departureTime);
            actor.externalMovement=true;
            actor.animator.applyRootMotion=false;
        }

        public void Tick(float sequenceTime)
        {
            if(Arrived)return;
            // Monotonic progress also prevents a Timeline wrap or repeated evaluation rewinding the actors.
            elapsed=Mathf.Max(elapsed,sequenceTime-startTime);
            float progress=Mathf.Clamp01(elapsed/duration);
            // Ease acceleration/deceleration without repeated root offsets or support-foot snapping.
            float distance=progress*progress*(3-2*progress);
            stage.animator.transform.SetPositionAndRotation(Vector3.Lerp(start,destination,distance),
                Quaternion.Slerp(initialRotation,heading,Mathf.SmoothStep(0,1,elapsed/.55f)));
            if(progress>=1)Complete();
        }

        public void Complete()
        {
            if(Arrived)return;
            stage.animator.transform.SetPositionAndRotation(destination,heading);
            Arrived=true;
            stage.animator.gameObject.SetActive(false);
        }
    }
}
