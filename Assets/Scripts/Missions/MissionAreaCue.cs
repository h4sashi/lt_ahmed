using UnityEngine;

namespace LtAhmed.Missions
{
    // Opt-in scene presentation. Objective state and guard perception remain authoritative.
    public sealed class MissionAreaCue : MonoBehaviour
    {
        public MissionFlowController flow;
        public Transform anchor;
        public string[] objectiveIds = System.Array.Empty<string>();
        public bool extractionCue;
        public GameObject visualRoot;
        public Renderer[] accents = System.Array.Empty<Renderer>();
        public Light localLight;
        public Transform overheadBeacon;
        public Color color = new Color(.22f, .9f, 1f);
        [Min(.5f)] public float pulsePeriod = 2.2f;
        public bool Visible { get; private set; }
        MaterialPropertyBlock properties;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        void Awake() => Present(false);
        public bool ShouldShow()
        {
            if (flow == null || anchor == null || !anchor.gameObject.activeInHierarchy || !flow.CanAct || flow.ExtractionReached) return false;
            if (extractionCue) return flow.extraction != null && flow.extraction.Available;
            foreach (var stage in flow.stages)
            {
                if (flow.State(stage.objectiveId) != ObjectiveState.Active || System.Array.IndexOf(objectiveIds, stage.objectiveId) < 0) continue;
                if (Near(stage.destination)) return true;
                if (stage.alternativeDestinations != null)
                    foreach (var alternative in stage.alternativeDestinations) if (Near(alternative)) return true;
            }
            return false;
        }
        bool Near(Transform target) => target != null && target.gameObject.activeInHierarchy && (target.position - anchor.position).sqrMagnitude < .25f;
        void LateUpdate()
        {
            if (anchor != null) transform.position = anchor.position;
            Present(ShouldShow());
            if (!Visible) return;
            if (overheadBeacon != null && Camera.main != null) overheadBeacon.rotation = Quaternion.LookRotation(Camera.main.transform.position - overheadBeacon.position, Vector3.up);
            float pulse = .5f + .5f * Mathf.Sin(Time.time * Mathf.PI * 2 / Mathf.Max(.5f, pulsePeriod));
            if (properties == null) properties = new MaterialPropertyBlock();
            properties.SetColor(BaseColor, color * Mathf.Lerp(1.1f, 2.1f, pulse));
            foreach (var accent in accents) if (accent != null) accent.SetPropertyBlock(properties);
            if (localLight != null) localLight.intensity = Mathf.Lerp(5f, 9f, pulse);
        }
        void Present(bool visible)
        {
            Visible = visible;
            if (visualRoot != null && visualRoot.activeSelf != visible) visualRoot.SetActive(visible);
        }
        void OnDisable() => Present(false);
    }
}
