using System;
using UnityEngine;
namespace LtAhmed.Missions
{
    // Only the relocation type used by the pilot; effects remain scene-local and deterministic.
    public sealed class MissionComplication : MonoBehaviour
    {
        public string afterStageId, supersededStageId, replacementStageId;
        public GameObject[] disableObjects = Array.Empty<GameObject>();
        public GameObject[] enableObjects = Array.Empty<GameObject>();
        public bool Applied { get; private set; }
        internal void RestoreApplied()
        {
            Applied = true;
            foreach (var go in disableObjects) if (go != null) go.SetActive(false);
            foreach (var go in enableObjects) if (go != null) go.SetActive(true);
        }
        public bool TryApply(MissionFlowController flow, string completedStage)
        {
            if (Applied || !isActiveAndEnabled || flow == null || flow.gameObject.scene != gameObject.scene || !flow.CanAct || completedStage != afterStageId ||
                flow.State(completedStage) != ObjectiveState.Satisfied) return false;
            foreach (var go in disableObjects) if (go == null || go.scene != gameObject.scene) return false;
            foreach (var go in enableObjects) if (go == null || go.scene != gameObject.scene) return false;
            if (!flow.Supersede(this, supersededStageId, replacementStageId)) return false;
            Applied = true;
            foreach (var go in disableObjects) go.SetActive(false);
            foreach (var go in enableObjects) go.SetActive(true);
            return true;
        }
    }
}
