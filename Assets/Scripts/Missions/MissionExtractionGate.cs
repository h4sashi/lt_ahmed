using UnityEngine;
namespace LtAhmed.Missions
{
    [RequireComponent(typeof(Collider))]
    public sealed class MissionExtractionGate : MonoBehaviour
    {
        public MissionFlowController flow;
        public GameObject beacon;
        public Renderer[] markerRenderers=System.Array.Empty<Renderer>();
        public bool Available { get; private set; }
        ArrowTrigger guidance;
        public void SetAvailable(bool value)
        {
            Available = value;
            if (beacon != null) beacon.SetActive(value);
            foreach(var marker in markerRenderers)if(marker!=null)marker.enabled=value;
            if (!value && TryGetGuidance()) guidance.HideGuidance();
        }
        bool TryGetGuidance()
        {
            if (guidance == null) guidance = GetComponent<ArrowTrigger>();
            return guidance != null;
        }
        void LateUpdate()
        {
            bool visible=Available&&flow!=null&&flow.CanAct&&!flow.ExtractionReached;
            foreach(var marker in markerRenderers)if(marker!=null)marker.enabled=visible;
            if (!TryGetGuidance()) return;
            if (Available && flow != null && flow.CanAct && !flow.ExtractionReached)
                guidance.RefreshGuidance();
            else
                guidance.HideGuidance();
        }
        void OnDisable() { if (TryGetGuidance()) guidance.HideGuidance(); }
        public bool Contains(PlayerScript actor)
        {
            var volume = GetComponent<Collider>();
            return isActiveAndEnabled && volume != null && volume.enabled && gameObject.activeInHierarchy && actor != null && actor.gameObject.scene == gameObject.scene &&
                Vector3.Distance(volume.ClosestPoint(actor.transform.position + Vector3.up * .5f), actor.transform.position + Vector3.up * .5f) < .2f;
        }
        void OnTriggerEnter(Collider other) => Enter(other);
        void OnTriggerStay(Collider other) => Enter(other);
        void Enter(Collider other)
        {
            if (!isActiveAndEnabled || !Available || flow == null) return;
            var actor = other.GetComponentInParent<PlayerScript>();
            if (actor != null) flow.TryExtract(this, actor);
        }
    }
}
