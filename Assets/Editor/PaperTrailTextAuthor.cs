using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LtAhmed.Missions;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

public static partial class PaperTrailTextSetup
{
    const string SignGroup="Room signs";
    static readonly Color Cream=new Color(1,.94f,.78f);
    // One word per room, on the wall the gameplay camera looks at. "near" is the preferred place along that wall.
    static readonly (string word,float wall,float from,float to,float near)[] Names={
        ("RECEPTION",20,.6f,23.4f,5),("SECURITY",20,24.6f,47.4f,31),("DISPATCH",20,48.6f,69.4f,60),("STORES",48,48.6f,69.4f,55),
        ("PERSONNEL",56,.6f,17.4f,5),("DIRECTOR",76,.6f,35.4f,8),("MAINTENANCE",76,48.6f,69.4f,60),("ARCHIVE",104,.6f,53.4f,12)};
    static string Plain(string s)=>s.Replace("\r","").Replace("\n"," / ");
    static Bounds Extent(GameObject g){var rs=g.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);return b;}
    static partial void Author(string name)
    {
        Require(name=="author","Unknown command: "+name);EditorSceneManager.OpenScene(ScenePath);var notes=new List<string>();
        var flow=All<MissionFlowController>().Single();var font=flow.stages[0].presentation.objectiveText.font;var world=All<Transform>().Single(t=>t.parent==null&&t.name=="Cold State | Rebuilt Facility");
        var old=world.Find(SignGroup);if(old!=null)Object.DestroyImmediate(old.gameObject);
        // Slips, duplicate notices and their backing boards. What they said is in the evidence cards.
        foreach(var t in world.GetComponentsInChildren<TextMeshPro>(true)){notes.Add("Removed text: "+Plain(t.text));Object.DestroyImmediate(t.gameObject);}
        foreach(var t in world.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("Door plaque / ")||t.name=="Archive aisle identification plate"||t.name=="Registry seal / brass backing").ToArray()){Require(t.childCount==0&&t.GetComponent<Collider>()==null,"Backing is only a picture: "+t.name);notes.Add("Removed board: "+t.name);Object.DestroyImmediate(t.gameObject);}
        var group=new GameObject(SignGroup).transform;group.SetParent(world,false);var dark=AssetDatabase.LoadAssetAtPath<Material>("Assets/CampaignRedesign/PaperTrailProtocol1/FacilityCharcoal.mat");Require(dark!=null,"Board material");
        TextMeshPro Sign(string word,Vector3 at,float yaw,float size,float height,out Renderer board)
        {
            var root=new GameObject("Sign / "+word).transform;root.SetParent(group,false);root.SetPositionAndRotation(at,Quaternion.Euler(0,yaw,0));
            var go=new GameObject("Words",typeof(TextMeshPro));go.transform.SetParent(root,false);go.transform.localPosition=Vector3.back*.08f;var t=go.GetComponent<TextMeshPro>();t.font=font;t.text=word;t.enableAutoSizing=false;t.fontSize=size;t.fontStyle=FontStyles.Bold;t.color=Cream;t.alignment=TextAlignmentOptions.Center;t.enableWordWrapping=false;t.rectTransform.sizeDelta=new Vector2(20,height);t.ForceMeshUpdate();
            float width=t.textBounds.size.x+.7f;t.rectTransform.sizeDelta=new Vector2(width,height);
            var b=GameObject.CreatePrimitive(PrimitiveType.Cube);b.name="Board";Object.DestroyImmediate(b.GetComponent<Collider>());b.transform.SetParent(root,false);b.transform.localScale=new Vector3(width,height,.1f);board=b.GetComponent<Renderer>();board.sharedMaterial=dark;board.shadowCastingMode=ShadowCastingMode.Off;return t;
        }
        var cutaway=new HashSet<Renderer>(All<PaperTrailArchitecturalPresentation>().Single().enclosedVisuals);Physics.SyncTransforms();var things=world.GetComponentsInChildren<Renderer>().Where(r=>r.enabled&&!cutaway.Contains(r)&&!r.name.StartsWith("Partition")&&!r.name.StartsWith("Wall")&&!r.name.StartsWith("Batched")&&!r.name.StartsWith("Dark skirting")&&!r.name.StartsWith("Brass datum")&&!r.transform.IsChildOf(group)&&!(r is ParticleSystemRenderer)).Select(r=>(r.name,r.bounds)).ToArray();
        const float Tall=1.2f,Middle=4.95f;
        foreach(var n in Names)
        {
            var t=Sign(n.word,new Vector3(n.near,Middle,n.wall-.34f),0,11,Tall,out var board);float half=board.transform.localScale.x/2;float best=float.NaN;
            bool Free(float x){
                foreach(float dx in new[]{-half,0,half})foreach(float dy in new[]{-Tall/2+.05f,Tall/2-.05f})if(!Physics.Raycast(new Vector3(x+dx,Middle+dy,n.wall-1.2f),Vector3.forward,out var hit,1.1f,~0,QueryTriggerInteraction.Ignore)||!(hit.collider.name.StartsWith("Partition")||hit.collider.name.StartsWith("Wall")))return false;
                var space=new Bounds(new Vector3(x,Middle,n.wall-.7f),new Vector3(half*2+.2f,Tall+.05f,.9f));return !things.Any(o=>o.bounds.size.y<12&&o.bounds.size.x<30&&o.bounds.Intersects(space));}
            for(float off=0;off<40&&float.IsNaN(best);off+=.25f)foreach(int s in new[]{1,-1}){float x=n.near+off*s;if(x-half<n.from||x+half>n.to)continue;if(Free(x)){best=x;break;}}
            if(float.IsNaN(best)){var here=new Bounds(new Vector3(n.near,Middle,n.wall-.7f),new Vector3(half*2,Tall,.9f));Physics.Raycast(new Vector3(n.near,Middle,n.wall-1.2f),Vector3.forward,out var hit,1.1f);throw new InvalidOperationException("No clear wall for "+n.word+" (half width "+half+"): wall "+(hit.collider!=null?hit.collider.name:"none")+", in the way "+string.Join(", ",things.Where(o=>o.bounds.Intersects(here)).Select(o=>o.name+o.bounds)));}t.transform.parent.position=new Vector3(best,Middle,n.wall-.34f);notes.Add("Sign "+n.word+" at x "+best.ToString("F2")+", z "+n.wall);
        }
        // Front of the building: belongs to the roof the gameplay camera cuts away, so it only shows in the cutscenes.
        var front=Sign("INTELLIGENCE REGISTRY",new Vector3(12,6.1f,-4.45f),0,9.5f,1.15f,out var frontBoard);var roof=All<PaperTrailArchitecturalPresentation>().Single();
        roof.enclosedVisuals=roof.enclosedVisuals.Where(r=>r!=null).Concat(new[]{frontBoard,front.GetComponent<Renderer>()}).ToArray();foreach(var r in new[]{frontBoard,front.GetComponent<Renderer>()})r.enabled=roof.enclosedVisuals[0].enabled;EditorUtility.SetDirty(roof);
        // Orders: one short line each, larger.
        void Order(MissionObjective o,string words){notes.Add("Order: "+Plain(o.Objectives)+" -> "+words);o.Objectives=words;Changed(o);}
        MissionObjective Stage(string id)=>flow.stages.Single(s=>s.objectiveId==id).presentation;
        Order(Stage("archive-index"),"Read the index in the director's office.");Order(Stage("classified-file"),"Take the classified file from the archive.");Order(Stage("d17-memo"),"Optional: read the D-17 memo in maintenance.");Order(Stage("service-route"),"Optional: go in by the east service corridor.");Order(flow.extractionBriefing,"Leave through the east loading bay.");
        foreach(var body in flow.stages.Select(s=>s.presentation.objectiveText).Append(flow.extractionBriefing.objectiveText).Where(b=>b!=null).Distinct()){body.fontSize=24;Changed(body);}
        // Evidence cards: a heading, two short lines, and room for the thumb on both sides.
        var intel=All<EnvironmentalIntel>().Single();intel.holdDuringCutscenes=true;intel.cardSeconds=9;
        string Card(string title,string words)=>"<size=112%><color=#9BCB4C>"+title+"</color></size>\n"+words;
        intel.cues=new[]{
            new EnvironmentalIntel.Cue{objectiveId="archive-index",text=Card("DIRECTOR'S INDEX","The Genesis file is in the archive.\nBuilding cleared 02:10. Transfer signed 02:40.")},
            new EnvironmentalIntel.Cue{objectiveId="classified-file",text=Card("CLASSIFIED FILE: GENESIS","Operative missing. Last contact 03:15.\nThat is an hour after the building was cleared.")},
            new EnvironmentalIntel.Cue{objectiveId="d17-memo",text=Card("D-17 MEMO","Move the archive before the inspection.\nKeep the original clearance stamp.")}};
        var label=(TextMeshProUGUI)intel.label;label.fontSize=32;label.lineSpacing=4;label.enableWordWrapping=true;Changed(label);var panel=(RectTransform)label.transform.parent;panel.anchorMin=new Vector2(.235f,.03f);panel.anchorMax=new Vector2(.665f,.235f);panel.offsetMin=panel.offsetMax=Vector2.zero;Changed(panel);Changed(intel);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());File.WriteAllText(Evidence+"/authoring.txt",string.Join("\n",notes)+"\n");
    }
    static void Changed(Object o){EditorUtility.SetDirty(o);if(PrefabUtility.IsPartOfPrefabInstance(o))PrefabUtility.RecordPrefabInstancePropertyModifications(o);}
}
