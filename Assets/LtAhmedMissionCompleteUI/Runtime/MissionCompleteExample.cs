using UnityEngine;
namespace LtAhmed.MissionCompleteUI {
 public sealed class MissionCompleteExample : MonoBehaviour {
  public MissionCompleteController view; public Sprite thumbnail;
  [ContextMenu("Show illustrative result (Play Mode)")] public void Preview(){if(!Application.isPlaying||!view)return;view.Show(new MissionCompleteController.Result{attemptId="preview-only",missionName="PAPER TRAIL PROTOCOL",objective="Infiltrate the office and retrieve the documents.",thumbnail=thumbnail,eliminations=7,detections=0,elapsedSeconds=384,hasNextMission=true,rewardState=MissionCompleteController.RewardState.Confirmed,coins=250,xp=1200});}
 }
}
