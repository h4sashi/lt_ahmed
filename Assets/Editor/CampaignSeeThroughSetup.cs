using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using LtAhmed.Missions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

// See-through scenery for GENESIS and WINDPIPE, and the health bars of LARYNX, MEMO and WINDPIPE placed like GENESIS.
// Commands arrive through Library/CampaignSeeThrough.request.
[InitializeOnLoad]
public static partial class CampaignSeeThroughSetup
{
    const string Request="Library/CampaignSeeThrough.request",Recovery="Library/SeeThroughRecovery",Evidence="Docs/CampaignRedesign/Evidence/see-through";
    static readonly string[] SeeThrough={"GENESIS OF BREATH","WINDPIPE SURREAL"},Bars={"LARYNX LABYRINTH","MEMO MELTDOWN","WINDPIPE SURREAL"};
    static string home;
    static CampaignSeeThroughSetup(){EditorApplication.update+=Poll;}
    static void Poll()
    {
        if(!File.Exists(Request)||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        var compiled=File.GetLastWriteTimeUtc(typeof(CampaignSeeThroughSetup).Assembly.Location);
        if((DateTime.UtcNow-compiled).TotalSeconds<6)return;
        if(Directory.GetFiles("Assets/Editor","CampaignSeeThrough*.cs").Any(p=>File.GetLastWriteTimeUtc(p)>compiled)){AssetDatabase.Refresh();return;}
        if(EditorApplication.isPlayingOrWillChangePlaymode){EditorApplication.isPlaying=false;return;}
        var command=File.ReadAllText(Request).Trim();File.Delete(Request);Directory.CreateDirectory(Evidence);Directory.CreateDirectory(Recovery);
        try{
            for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new InvalidOperationException("The open scene has unsaved changes; not touching it.");
            if(string.IsNullOrEmpty(home))home=SceneManager.GetActiveScene().path;
            File.Delete(Evidence+"/"+command+".error");Dispatch(command);
            if(!command.EndsWith("playtest"))File.WriteAllText(Evidence+"/"+command+".done",DateTime.UtcNow.ToString("O"));
        }catch(Exception e){File.WriteAllText(Evidence+"/"+command+".error",e.ToString());Debug.LogException(e);}
    }
    static void Dispatch(string command)
    {
        if(BasesCommand(command))return;
        if(command.StartsWith("author-"))Author(SeeThrough.Single(s=>Slug(s)==command.Substring(7)));
        else if(command.StartsWith("bar-"))PlaceBar(Bars.Single(s=>Slug(s)==command.Substring(4)));
        else if(command.EndsWith("-playtest"))Begin(SeeThrough.Union(Bars).Single(s=>Slug(s)==command.Substring(0,command.Length-9)),command);
        else throw new ArgumentException(command);
    }
    static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
    static T[] All<T>() where T:Component=>SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>(true)).ToArray();
    static string Hierarchy(Transform t)=>t.parent==null?t.name:Hierarchy(t.parent)+"/"+t.name;
    static void Open(string scene)=>EditorSceneManager.OpenScene("Assets/Scenes/"+scene+".unity");
    static MeshRenderer[] Scenery()=>All<MeshRenderer>().Where(r=>r.enabled&&r.gameObject.activeInHierarchy&&r.GetComponentInParent<Canvas>()==null&&r.GetComponentInParent<Animator>()==null&&r.GetComponentInParent<PlayerScript>()==null&&r.GetComponentInParent<NPCController>()==null&&r.GetComponent<MeshFilter>()!=null&&r.GetComponent<MeshFilter>().sharedMesh!=null&&(Camera.main.cullingMask&(1<<r.gameObject.layer))!=0).ToArray();
    // Every walkable point the player can reach from the start.
    static List<Vector3> Walkable(float step)
    {
        var start=All<PlayerScript>().Single().transform.position;NavMesh.SamplePosition(start,out var from,6,NavMesh.AllAreas);
        var tri=NavMesh.CalculateTriangulation();var b=new Bounds(tri.vertices[0],Vector3.zero);foreach(var v in tri.vertices)b.Encapsulate(v);
        var found=new List<Vector3>();var path=new NavMeshPath();
        for(float x=b.min.x;x<=b.max.x;x+=step)for(float z=b.min.z;z<=b.max.z;z+=step)
            if(NavMesh.SamplePosition(new Vector3(x,from.position.y,z),out var hit,2.5f,NavMesh.AllAreas)&&Mathf.Abs(hit.position.x-x)<.1f&&Mathf.Abs(hit.position.z-z)<.1f&&NavMesh.CalculatePath(from.position,hit.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete)found.Add(hit.position);
        return found;
    }
}
