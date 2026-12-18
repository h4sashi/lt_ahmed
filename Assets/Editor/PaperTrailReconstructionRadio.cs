using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using LtAhmed.Missions;

public static partial class PaperTrailReconstruction
{
    static void CalmCommanderGestures()
    {
        Open();const string phase="commander-gestures";Directory.CreateDirectory(Evidence+"/"+phase);
        var cine=All<MissionCinematicController>().Single();var action=All<MissionCinematicWorldAction>().Single();
        cine.stagedActors.SetActive(true);cine.opening.RebuildGraph();action.restrainedCommanderGestures=false;
        var actor=action.openingActor;
        var bones=new[]{HumanBodyBones.RightUpperArm,HumanBodyBones.RightLowerArm,HumanBodyBones.RightHand,HumanBodyBones.LeftUpperArm,HumanBodyBones.LeftLowerArm,HumanBodyBones.LeftHand}.Select(actor.GetBoneTransform).ToArray();
        Require(bones.All(b=>b!=null),"Both verified humanoid arm chains are required.");
        var pose=new Quaternion[6];
        // Free hand: relaxed idle. Radio hand: the existing clip's quiet communication pose.
        cine.opening.time=21.8;cine.opening.Evaluate();cine.EvaluateStaging();action.Evaluate();for(int i=0;i<3;i++)pose[i]=bones[i].localRotation;
        cine.opening.time=23;cine.opening.Evaluate();cine.EvaluateStaging();action.Evaluate();for(int i=3;i<6;i++)pose[i]=bones[i].localRotation;
        action.commanderArmPose=pose;
        var csv=new StringBuilder("phase,time,rightArmDegrees,leftArmDegrees,rightHandY,leftHandY,headY,rootY\n");
        var travel=new float[2,2];var head=new float[361];var root=new float[361];
        for(int pass=0;pass<2;pass++){
            action.restrainedCommanderGestures=pass==1;var previous=new Quaternion[6];
            for(int frame=0;frame<=360;frame++){
                float t=21.5f+frame/60f;cine.opening.time=t;cine.opening.Evaluate();cine.EvaluateStaging();action.Evaluate();
                float right=0,left=0;
                for(int i=0;i<6;i++){float angle=frame==0?0:Quaternion.Angle(previous[i],bones[i].localRotation);if(i<3)right+=angle;else left+=angle;previous[i]=bones[i].localRotation;}
                if(t>22.67f&&t<25.58f){travel[pass,0]+=right;travel[pass,1]+=left;}
                float h=actor.GetBoneTransform(HumanBodyBones.Head).position.y,y=actor.transform.position.y;
                if(pass==0){head[frame]=h;root[frame]=y;}else Require(Mathf.Abs(head[frame]-h)<.0001f&&Mathf.Abs(root[frame]-y)<.0001f,"Arm rig must preserve head and root staging.");
                csv.AppendLine((pass==0?"before":"after")+","+t+","+right+","+left+","+bones[2].position.y+","+bones[5].position.y+","+h+","+y);
            }
            All<PaperTrailArchitecturalPresentation>().Single().SetEnclosed(true);
            foreach(float t in new[]{21.8f,22.5f,23f,23.5f,24f,24.5f,25f,25.8f,26.4f}){
                cine.opening.time=t;cine.opening.Evaluate();cine.EvaluateStaging();action.Evaluate();
                ArtCinematicCapture(phase+"/"+(pass==0?"before-":"after-")+t.ToString("F1",System.Globalization.CultureInfo.InvariantCulture),cine.shots[3]);
            }
        }
        Require(travel[1,0]<travel[0,0]*.3f&&travel[1,1]<travel[0,1]*.5f,"Radio arm travel must be substantially calmer.");
        File.WriteAllText(Evidence+"/"+phase+"/motion.csv",csv.ToString());
        File.WriteAllText(Evidence+"/"+phase+"/validation.txt","PASS: 361 paired native 60 Hz Timeline samples; head and root staging unchanged.\nPASS: Free-hand arm-chain angular travel "+travel[0,0]+" -> "+travel[1,0]+" degrees; radio-hand arm-chain travel "+travel[0,1]+" -> "+travel[1,1]+" degrees during the fully blended conversation.\nSmooth blend in 21.95–22.65 and release 25.6–26.4. Original communication clip and dialogue timings retained.\nNative close-up before/after captures included; final in-game visual review remains.\n");
        cine.opening.time=0;cine.opening.Evaluate();cine.EvaluateStaging();cine.opening.Stop();cine.stagedActors.SetActive(false);Save();Open();
    }
    static void InspectCommanderGestures()
    {
        Open();var cine=All<MissionCinematicController>().Single();cine.stagedActors.SetActive(true);cine.opening.RebuildGraph();
        All<PaperTrailArchitecturalPresentation>().Single().SetEnclosed(true);
        var action=All<MissionCinematicWorldAction>().Single();
        Directory.CreateDirectory(Evidence+"/commander-gestures");
        foreach(float t in new[]{21.8f,22.5f,23f,23.5f,24f,24.5f,25f,25.8f,26.4f}){
            cine.opening.time=t;cine.opening.Evaluate();cine.EvaluateStaging();action.Evaluate();
            ArtCinematicCapture("commander-gestures/before-"+t.ToString("F1",System.Globalization.CultureInfo.InvariantCulture),cine.shots[3]);
        }
        cine.opening.Stop();Open();
    }
}
