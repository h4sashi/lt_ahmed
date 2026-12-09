using UnityEngine;
namespace LtAhmed.Missions
{
    [RequireComponent(typeof(Collider))]
    public sealed class MissionExtractionGate : MonoBehaviour
    {
        public MissionFlowController flow;
        public GameObject beacon;
        public bool Available { get; private set; }
        public void SetAvailable(bool value) { Available = value; if (beacon != null) beacon.SetActive(value); }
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
