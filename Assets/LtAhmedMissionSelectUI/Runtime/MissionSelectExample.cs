using UnityEngine;
namespace LtAhmed.MissionSelectUI {
 // Explicitly attach only in an isolated preview scene. No persistence or scene loads.
 public sealed class MissionSelectExample:MonoBehaviour {
  public MissionSelectController controller;public Sprite paperTrail;
  void Start(){controller.SetBalance(445);controller.SetOnline(true);controller.SetMissions(new[]{new MissionSelectData{id="preview-01",levelNumber=1,title="PAPER TRAIL PROTOCOL",objective="Infiltrate the office and retrieve the documents.",thumbnail=paperTrail,access=MissionAccess.Completed},new MissionSelectData{id="preview-02",levelNumber=2,title="MISSION 02",access=MissionAccess.Available},new MissionSelectData{id="preview-03",levelNumber=3,title="MISSION 03",access=MissionAccess.Locked}},"preview-01");controller.DeployRequested+=Preview;controller.BackRequested+=Back;}
  void Preview(string id){Debug.Log("Preview only: "+id);controller.ResetNavigation();}void Back(){controller.ResetNavigation();}void OnDestroy(){if(controller){controller.DeployRequested-=Preview;controller.BackRequested-=Back;}}
 }
}
