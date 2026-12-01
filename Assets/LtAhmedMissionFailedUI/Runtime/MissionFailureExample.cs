using UnityEngine;
namespace LtAhmed.MissionFailedUI {
    // Optional test component. Do not attach to production player logic.
    public sealed class MissionFailureExample : MonoBehaviour {
        public MissionFailedController view;
        public Sprite preview;
        [ContextMenu("Preview terminal failure")]
        public void Preview() {
            if (!Application.isPlaying || !view) return;
            view.Show(new MissionFailedController.FailureData { missionName="PAPER TRAIL PROTOCOL", thumbnail=preview,
                reason="Operation compromised. Objective was not completed.", report=new[]{"Detected by hostile forces","Objective incomplete","Extraction aborted"} });
        }
    }
}
