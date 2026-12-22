using System.Linq;
using LtAhmed.Missions;
using UnityEditor;
using UnityEngine;

public static partial class WindpipeReconstruction
{
    static void BuildCourierBook()
    {
        Open();
        var local=All<WindpipeExchange>().Single();
        // Preserve the user's three uniform participant-container scale adjustments.
        foreach(var sequence in local.flow.interludes.Concat(new[]{local.reportSequence}))
            sequence.actors.transform.localScale=Vector3.one*1.95f;
        ConfigureCourierBook(local);
        Save();Validate();
    }
    static void ConfigureCourierBook(WindpipeExchange local)
    {
        var book=local.stagedManifest;
        var sequence=local.identificationSequence;
        bool active=sequence.actors.activeSelf;sequence.actors.SetActive(true);
        sequence.director.time=6;sequence.director.Evaluate();
        MissionCinematicController.EvaluateStaging(sequence.director,sequence.actorStaging,sequence.shotStaging);
        var actor=sequence.actorStaging[0].animator;
        var hand=actor.GetBoneTransform(HumanBodyBones.RightHand);
        var middle=actor.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
        var bounds=new Bounds();bool first=true;
        foreach(var mesh in book.GetComponentsInChildren<MeshFilter>()){
            var b=mesh.sharedMesh.bounds;
            for(int i=0;i<8;i++){
                var corner=b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1));
                var point=book.InverseTransformPoint(mesh.transform.TransformPoint(corner));
                if(first){bounds=new Bounds(point,Vector3.zero);first=false;}else bounds.Encapsulate(point);
            }
        }
        Require(!first,"Courier book has native mesh bounds");
        // Open book spans about three and a half palm lengths; preserve its proportions.
        float width=Mathf.Max(bounds.size.x*Mathf.Abs(book.lossyScale.x),bounds.size.z*Mathf.Abs(book.lossyScale.z));
        float targetWidth=Vector3.Distance(hand.position,middle.position)*3.5f;
        book.localScale*=targetWidth/width;
        local.bookRestScale=Vector3.Scale(local.droppedManifest.transform.lossyScale,
            new Vector3(1/book.parent.lossyScale.x,1/book.parent.lossyScale.y,1/book.parent.lossyScale.z));
        local.bookGrip=bounds.center+new Vector3(0,-bounds.extents.y,-bounds.extents.z*.55f);
        var rotation=Quaternion.LookRotation(actor.transform.forward,Vector3.up);
        local.bookRotationInHand=Quaternion.Inverse(hand.rotation)*rotation;
        book.rotation=rotation;
        book.position+=Vector3.Lerp(hand.position,middle.position,.55f)-book.TransformPoint(local.bookGrip);
        System.IO.File.WriteAllText(Evidence+"/courier-book-authoring.txt","Participant container scale: 1.95\nOpen book width: "+targetWidth+"m\nPalm/grip error: "+Vector3.Distance(Vector3.Lerp(hand.position,middle.position,.55f),book.TransformPoint(local.bookGrip))+"m\n");
        sequence.director.Stop();sequence.actors.SetActive(active);
    }
}
