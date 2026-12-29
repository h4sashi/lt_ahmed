using System.Collections.Generic;
using UnityEngine;

namespace LtAhmed.Missions
{
    // Keeps a replacement cutscene actor's boots on the floor.
    // The boots are measured once, in the neutral pose, and carried by the foot and toe bones afterwards:
    // hair, pouches and coat tails never count, and no mesh is baked while the scene plays.
    public sealed class MissionCinematicGrounding : MonoBehaviour
    {
        // How fast the body may sink back after a step. Between two strides of a run both feet are in the air.
        const float SinkSpeed=1.2f;
        // Knees rest on the floor when kneeling. Share of the standing height from joint to cloth.
        const float KneePad=.045f;
        Animator actor;
        readonly List<Transform> bones=new List<Transform>();
        readonly List<Vector3[]> soles=new List<Vector3[]>();
        Transform[] knees;
        float pad,correction;
        Vector3 last;
        bool placed;

        // Call with the animator in its neutral standing pose.
        public void Initialize(Animator animator,SkinnedMeshRenderer[] renderers)
        {
            actor=animator;placed=false;bones.Clear();soles.Clear();
            var feet=new[]{animator.GetBoneTransform(HumanBodyBones.LeftFoot),animator.GetBoneTransform(HumanBodyBones.RightFoot)};
            var toes=new[]{animator.GetBoneTransform(HumanBodyBones.LeftToes),animator.GetBoneTransform(HumanBodyBones.RightToes)};
            knees=new[]{animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg),animator.GetBoneTransform(HumanBodyBones.RightLowerLeg)};
            if(feet[0]==null||feet[1]==null)return;
            var points=new List<Vector3>[]{new List<Vector3>(),new List<Vector3>(),new List<Vector3>(),new List<Vector3>()};
            float ankle=Mathf.Max(feet[0].position.y,feet[1].position.y)+.04f,bottom=float.PositiveInfinity;
            var baked=new Mesh{hideFlags=HideFlags.HideAndDontSave};var vertices=new List<Vector3>();
            foreach(var skin in renderers)
            {
                if(skin==null||!skin.enabled||!skin.gameObject.activeInHierarchy||skin.sharedMesh==null)continue;
                // Baked in the renderer's own space, scale included, so its full matrix leads back to the world.
                skin.BakeMesh(baked,true);baked.GetVertices(vertices);var matrix=skin.transform.localToWorldMatrix;
                foreach(var vertex in vertices)
                {
                    var world=matrix.MultiplyPoint3x4(vertex);if(world.y>ankle)continue;bottom=Mathf.Min(bottom,world.y);
                    int side=(world-feet[0].position).sqrMagnitude<(world-feet[1].position).sqrMagnitude?0:1;
                    var forward=toes[side]!=null?toes[side].position-feet[side].position:Vector3.zero;forward.y=0;
                    bool toe=toes[side]!=null&&Vector3.Dot(world-toes[side].position,forward)>0;
                    points[side+(toe?2:0)].Add(world);
                }
            }
            if(Application.isPlaying)Destroy(baked);else DestroyImmediate(baked);
            for(int i=0;i<4;i++){var bone=i<2?feet[i]:toes[i-2];if(points[i].Count==0)continue;bones.Add(bone);soles.Add(Outline(points[i],bone));}
            var head=animator.GetBoneTransform(HumanBodyBones.Head);pad=head!=null&&!float.IsInfinity(bottom)?(head.position.y-bottom)*KneePad:0;
        }

        // Only the outermost points can ever be the lowest one.
        static Vector3[] Outline(List<Vector3> points,Transform bone)
        {
            var kept=new HashSet<Vector3>();const int count=96;
            for(int i=0;i<count;i++)
            {
                float y=1-2*(i+.5f)/count,r=Mathf.Sqrt(1-y*y),turn=i*2.399963f;var way=new Vector3(Mathf.Cos(turn)*r,y,Mathf.Sin(turn)*r);
                var best=points[0];float most=Vector3.Dot(best,way);
                foreach(var p in points){float d=Vector3.Dot(p,way);if(d>most){most=d;best=p;}}
                kept.Add(bone.InverseTransformPoint(best));
            }
            var result=new Vector3[kept.Count];kept.CopyTo(result);return result;
        }

        // The actor stands at its staged position; lift or lower it until the lower boot touches the floor.
        public void Ground(float floor)
        {
            if(actor==null||bones.Count==0)return;
            float bottom=float.PositiveInfinity;
            for(int i=0;i<bones.Count;i++){var matrix=bones[i].localToWorldMatrix;foreach(var p in soles[i])bottom=Mathf.Min(bottom,matrix.MultiplyPoint3x4(p).y);}
            foreach(var knee in knees)if(knee!=null)bottom=Mathf.Min(bottom,knee.position.y-pad);
            var t=actor.transform;float wanted=floor-bottom;
            bool jumped=!placed||!Application.isPlaying||(t.position-last).sqrMagnitude>1||Mathf.Abs(wanted-correction)>.6f;
            last=t.position;placed=true;
            correction=jumped||wanted>correction?wanted:Mathf.MoveTowards(correction,wanted,SinkSpeed*Time.deltaTime);
            t.position+=Vector3.up*correction;
        }
    }
}
