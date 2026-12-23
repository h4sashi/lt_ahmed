using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using LtAhmed.Missions;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

public static partial class CampaignSeeThroughSetup
{
    const string Folder="Assets/CampaignRedesign/SeeThrough",RootName="See-through scenery",WallShade="Cut edge";
    const float CutHeight=.8f;
    sealed class View{public Vector3 from,feet;}
    static List<View> Views(float step)
    {
        var views=new List<View>();foreach(var p in Walkable(step)){foreach(float pitch in new[]{35f,50f})for(int yaw=0;yaw<360;yaw+=45)views.Add(new View{feet=p,from=p+Vector3.up*1.5f+Quaternion.Euler(pitch,yaw,0)*Vector3.back*15});}
        return views;
    }
    // Objects never dropped: ground, distant backdrop, objective glows, anything that moves.
    static bool Fixed(MeshRenderer r){var s=r.bounds.size;return !(s.x>45||s.z>45||s.y>45)&&r.GetComponentInParent<MissionAreaCue>()==null&&r.GetComponentInParent<Rigidbody>()==null&&r.GetComponentInParent<BodyHidingSpot>()==null&&!Hierarchy(r.transform).Contains("Area cues")&&r.GetComponent<TMP_Text>()==null&&r.GetComponentInParent<MissionCinematicController>()==null&&!Hierarchy(r.transform).Contains("Batched native art");}
    static Transform Whole(MeshRenderer r)
    {
        var root=PrefabUtility.GetOutermostPrefabInstanceRoot(r.gameObject);if(root==null)return r.GetComponentInParent<LODGroup>()!=null?r.GetComponentInParent<LODGroup>().transform:r.transform;
        var rs=root.GetComponentsInChildren<MeshRenderer>();var b=rs[0].bounds;foreach(var x in rs)b.Encapsulate(x.bounds);return b.size.x>45||b.size.z>45?r.transform:root.transform;
    }
    // Exact mesh tests in a temporary physics scene, so ruins with holes and tree crowns count as they look.
    static Dictionary<MeshRenderer,int> Blockers(MeshRenderer[] scenery,List<View> views,Func<View,MeshRenderer,bool> ignore,out int blocked)
    {
        var scene=EditorSceneManager.NewPreviewScene();var physics=scene.GetPhysicsScene();var owner=new Dictionary<Collider,MeshRenderer>();var counts=new Dictionary<MeshRenderer,int>();blocked=0;bool back=Physics.queriesHitBackfaces;
        try{
            foreach(var r in scenery){var go=new GameObject();SceneManager.MoveGameObjectToScene(go,scene);var m=r.transform.localToWorldMatrix;go.transform.SetPositionAndRotation(r.transform.position,r.transform.rotation);go.transform.localScale=r.transform.lossyScale;var c=go.AddComponent<MeshCollider>();c.sharedMesh=r.GetComponent<MeshFilter>().sharedMesh;owner[c]=r;}
            Physics.queriesHitBackfaces=true;var hits=new RaycastHit[64];
            foreach(var v in views){var to=v.feet+Vector3.up*1.9f;var d=v.from-to;int n=physics.Raycast(to,d.normalized,hits,d.magnitude,~0,QueryTriggerInteraction.Ignore);bool any=false;foreach(var r in hits.Take(n).Select(h=>owner[h.collider]).Distinct()){if(ignore!=null&&ignore(v,r))continue;any=true;counts[r]=counts.TryGetValue(r,out int k)?k+1:1;}if(any)blocked++;}
        }finally{Physics.queriesHitBackfaces=back;EditorSceneManager.ClosePreviewScene(scene);}
        return counts;
    }
    static void Author(string scene)
    {
        Open(scene);var log=new StringBuilder(scene+"\n");var solids=ColliderState();
        foreach(var old in All<Transform>().Where(t=>t!=null&&t.name==RootName&&t.parent==null).ToArray())Object.DestroyImmediate(old.gameObject);
        var flow=All<MissionFlowController>().Single();var enclosed=new HashSet<Renderer>(All<PaperTrailArchitecturalPresentation>().SelectMany(p=>p.enclosedVisuals));
        var scenery=Scenery().Where(r=>!enclosed.Contains(r)).ToArray();var views=Views(2.5f);
        var found=Blockers(scenery.Where(Fixed).ToArray(),views,null,out int before);
        // Anything that hides the player's head from at least two places, unless it is low cover.
        var groups=found.Where(f=>f.Value>1).Select(f=>Whole(f.Key)).Distinct().ToArray();
        groups=groups.Where(g=>!groups.Any(o=>o!=g&&g.IsChildOf(o))).ToArray();
        // Matching wall pieces belong to the same structure even when no sampled view crossed them.
        var paths=new HashSet<string>(groups.Where(g=>Thin(g)).Select(g=>Hierarchy(g)));
        groups=groups.Concat(scenery.Where(r=>Fixed(r)&&Whole(r)==r.transform||PrefabUtility.IsOutermostPrefabInstanceRoot(r.gameObject)).Select(r=>r.transform).Where(t=>paths.Contains(Hierarchy(t)))).Distinct().ToArray();
        var root=new GameObject(RootName).transform;var cut=root.gameObject.AddComponent<MissionOccluders>();cut.flow=flow;cut.player=flow.player.transform;
        Directory.CreateDirectory(Folder);AssetDatabase.Refresh();var store=Folder+"/"+scene+".asset";AssetDatabase.DeleteAsset(store);var library=new Mesh{name=scene+" outlines"};AssetDatabase.CreateAsset(library,store);
        var meshes=new Dictionary<string,Mesh>();var both=new Dictionary<Material,Material>();var used=new HashSet<Renderer>(groups.SelectMany(g=>g.GetComponentsInChildren<Renderer>()));
        var entries=new List<MissionOccluders.Entry>();var wide=new List<(MissionOccluders.Entry entry,Bounds bounds)>();
        foreach(var g in groups){
            var rs=g.GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled&&r.GetComponent<MeshFilter>()!=null&&r.GetComponent<MeshFilter>().sharedMesh!=null).ToArray();if(rs.Length==0)continue;
            var space=new GameObject(g.name).transform;space.SetParent(root,false);var c=rs[0].bounds;foreach(var r in rs)c.Encapsulate(r.bounds);var facing=g.right;facing.y=0;float yaw=facing.sqrMagnitude>.01f?Quaternion.LookRotation(facing).eulerAngles.y:0;
            space.SetPositionAndRotation(new Vector3(c.center.x,FloorNear(c),c.center.z),Quaternion.Euler(0,yaw,0));
            var b=Local(space,rs);bool wall=Mathf.Min(b.size.x,b.size.z)<1.2f&&b.size.y>1.2f;var volume=b;
            // Open a wall a little wider than the player, so the gap reads as one opening.
            if(Mathf.Min(b.size.x,b.size.z)<1.2f){if(b.size.x>b.size.z)volume.size+=new Vector3(3,0,0);else volume.size+=new Vector3(0,0,3);}
            // Thin overhead beams are easy to miss between two sight lines.
            if(b.size.y<1)volume.size+=new Vector3(b.size.x<b.size.z?1:0,1.4f,b.size.x<b.size.z?0:1);
            var lods=g.GetComponentInChildren<LODGroup>();var shown=lods!=null&&lods.GetLODs().Length>0?rs.Where(r=>lods.GetLODs()[0].renderers.Contains(r)||!lods.GetLODs().Any(l=>l.renderers.Contains(r))).ToArray():rs;
            var outline=Outline(space,shown,b,wall,meshes,both,library,scene);
            var e=new MissionOccluders.Entry{space=space,volume=volume,shell=rs,outline=outline};entries.Add(e);if(Mathf.Min(b.size.x,b.size.z)<1.2f)wide.Add((e,b));
            log.AppendLine("ENTRY "+Hierarchy(g)+" "+c.center.ToString("F1")+" "+b.size.ToString("F1")+" views "+rs.Sum(r=>found.TryGetValue(r,out int n)?n:0)+(outline==null?" no outline":""));
        }
        // Signs, lamps, pictures and trim fixed to a wall go with it instead of hanging in the air.
        int attached=0;foreach(var r in All<MeshRenderer>().Where(r=>r.enabled&&r.gameObject.activeInHierarchy&&!used.Contains(r)&&!enclosed.Contains(r)&&r.GetComponentInParent<Canvas>()==null&&r.GetComponentInParent<MissionAreaCue>()==null&&r.GetComponentInParent<Animator>()==null&&r.GetComponentInParent<PlayerScript>()==null&&r.GetComponentInParent<NPCController>()==null&&r.bounds.size.magnitude>.01f&&r.bounds.size.magnitude<9&&!Hierarchy(r.transform).Contains("Area cues"))){
            MissionOccluders.Entry best=null;float near=.75f;foreach(var (e,b) in wide){var p=e.space.InverseTransformPoint(r.bounds.center);if(e.space.InverseTransformPoint(r.bounds.min).y<CutHeight-.1f)continue;var q=b.ClosestPoint(p);float d=Vector3.Distance(p,q);if(d<near){near=d;best=e;}}
            if(best==null)continue;
            // A sign across two wall pieces goes when either piece opens.
            var reach=r.bounds;reach.Expand(.5f);var walls=wide.Where(w=>w.entry==best||w.entry.shell.Length>0&&w.bounds.size.y>1.2f&&reach.Intersects(w.entry.shell[0].bounds)).Select(w=>w.entry).Distinct().ToArray();
            if(walls.Length>1){var span=best.volume;foreach(var w in walls)for(int i=0;i<8;i++)span.Encapsulate(best.space.InverseTransformPoint(w.space.TransformPoint(w.volume.center+Vector3.Scale(w.volume.extents,new Vector3((i&1)*2-1,(i&2)-1,(i&4)/2-1)))));entries.Add(new MissionOccluders.Entry{space=best.space,volume=span,shell=new Renderer[]{r}});used.Add(r);attached++;continue;}
            {best.shell=best.shell.Append(r).ToArray();used.Add(r);attached++;log.AppendLine("  WITH "+best.space.name+" "+best.space.position.ToString("F0")+" ← "+r.name);}
        }
        cut.entries=entries.ToArray();
        foreach(var m in both.Values)EditorUtility.SetDirty(m);
        var owners=new Dictionary<Renderer,MissionOccluders.Entry>();foreach(var e in entries)foreach(var r in e.shell)owners[r]=e;
        bool Opens(View v,MeshRenderer r)=>owners.TryGetValue(r,out var e)&&(MissionOccluders.Blocks(e,v.from,v.feet+Vector3.up*.8f)||MissionOccluders.Blocks(e,v.from,v.feet+Vector3.up*2.6f));
        var left=Blockers(scenery.Where(r=>!(r.bounds.size.x>45&&r.bounds.size.z>45)).ToArray(),views,Opens,out int after);
        // The low outlines themselves must not hide the player either.
        var bases=new Dictionary<MeshRenderer,MissionOccluders.Entry>();foreach(var e in entries)if(e.outline!=null)foreach(var r in e.outline.GetComponentsInChildren<MeshRenderer>(true))bases[r]=e;
        var low=Blockers(bases.Keys.ToArray(),views,(v,r)=>!(MissionOccluders.Blocks(bases[r],v.from,v.feet+Vector3.up*.8f)||MissionOccluders.Blocks(bases[r],v.from,v.feet+Vector3.up*2.6f)),out int covered);
        foreach(var l in low.OrderByDescending(l=>l.Value).Take(20))log.AppendLine("OUTLINE HIDES "+l.Value+" "+bases[l.Key].space.name+" "+bases[l.Key].space.position);
        log.Insert(0,"Views hidden by an outline: "+covered+"\n");
        log.Insert(0,"SUMMARY views "+views.Count+", hidden before "+before+" ("+(100f*before/views.Count).ToString("F1")+"%), hidden after "+after+" ("+(100f*after/views.Count).ToString("F1")+"%), objects "+entries.Count+", wall fittings "+attached+", outline triangles "+meshes.Values.Where(m=>m!=null).Sum(m=>m.triangles.Length/3)+"\n");
        foreach(var l in left.OrderByDescending(l=>l.Value).Take(60))log.AppendLine("LEFT "+l.Value+" "+Hierarchy(l.Key.transform)+" "+l.Key.bounds.center.ToString("F1")+" "+l.Key.bounds.size.ToString("F1"));
        // The spots where each kind of object hides the player, for the play test.
        var spots=new List<string>();foreach(var kind in entries.Where(e=>e.shell.Any(r=>found.ContainsKey((MeshRenderer)r))).OrderByDescending(e=>e.shell.Sum(r=>found.TryGetValue((MeshRenderer)r,out int n)?n:0)).GroupBy(e=>e.space.name).Take(9)){
            var e=kind.First();var inside=e.space.TransformPoint(e.volume.center);bool Firm(View x)=>new[]{-.35f,0,.35f}.All(h=>MissionOccluders.Blocks(e,x.from,x.feet+Vector3.up*(.8f+h))||MissionOccluders.Blocks(e,x.from,x.feet+Vector3.up*(2.6f+h)));var v=views.Where(Firm).OrderBy(x=>Mathf.Abs(Vector2.Distance(new Vector2(x.feet.x,x.feet.z),new Vector2(inside.x,inside.z))-3)).FirstOrDefault();if(v!=null)spots.Add(string.Join(";",new[]{v.feet.x,v.feet.y,v.feet.z,v.from.x,v.from.y,v.from.z}.Select(f=>f.ToString("R",System.Globalization.CultureInfo.InvariantCulture)))+";"+entries.IndexOf(e)+";"+kind.Key);}
        File.WriteAllLines(Recovery+"/spots-"+Slug(scene)+".txt",spots);
        Require(ColliderState()==solids,"Colliders unchanged");
        EditorUtility.SetDirty(cut);EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
        File.WriteAllText(Evidence+"/authoring-"+Slug(scene)+".txt",log.ToString());
    }
    static string Slug(string s)=>s.ToLowerInvariant().Replace(' ','-');
    static string ColliderState()=>string.Join("|",All<Collider>().Select(c=>c.GetInstanceID()+":"+c.enabled+c.bounds).OrderBy(s=>s)).GetHashCode().ToString();
    static bool Thin(Transform g){var rs=g.GetComponentsInChildren<MeshRenderer>();if(rs.Length==0)return false;var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);return Mathf.Min(b.size.x,b.size.z)<1.2f&&b.size.y>2.5f;}
    static float FloorNear(Bounds b){var p=new Vector3(b.center.x,Mathf.Max(0,b.min.y),b.center.z);return NavMesh.SamplePosition(p,out var hit,Mathf.Max(b.extents.x,b.extents.z)+5,NavMesh.AllAreas)&&hit.position.y<p.y+1.3f?hit.position.y:p.y;}
    static Bounds Local(Transform space,MeshRenderer[] rs)
    {
        bool any=false;var b=new Bounds();foreach(var r in rs){var m=space.worldToLocalMatrix*r.transform.localToWorldMatrix;foreach(var v in r.GetComponent<MeshFilter>().sharedMesh.vertices){var p=m.MultiplyPoint3x4(v);if(!any){b=new Bounds(p,Vector3.zero);any=true;}else b.Encapsulate(p);}}return b;
    }
    static GameObject Outline(Transform space,MeshRenderer[] rs,Bounds b,bool wall,Dictionary<string,Mesh> meshes,Dictionary<Material,Material> both,Mesh library,string scene)
    {
        if(b.min.y>CutHeight-.15f)return null;
        var low=new GameObject("Low outline while the camera looks through");low.transform.SetParent(space,false);bool any=false;
        foreach(var r in rs){
            var mesh=r.GetComponent<MeshFilter>().sharedMesh;var m=space.worldToLocalMatrix*r.transform.localToWorldMatrix;
            var key=mesh.GetInstanceID()+":"+string.Join(",",Enumerable.Range(0,16).Select(i=>m[i].ToString("F2")));
            if(!meshes.TryGetValue(key,out var cut)){cut=Slice(mesh,m,CutHeight);if(cut!=null){cut.name=mesh.name+" below "+CutHeight;AssetDatabase.AddObjectToAsset(cut,library);}meshes[key]=cut;}
            if(cut==null)continue;any=true;
            var go=new GameObject("Base",typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(low.transform,false);go.GetComponent<MeshFilter>().sharedMesh=cut;var o=go.GetComponent<MeshRenderer>();o.shadowCastingMode=ShadowCastingMode.Off;
            o.sharedMaterials=r.sharedMaterials.Select(x=>x==null?null:BothSides(x,both)).ToArray();
            if(wall&&rs.Length==1){var cap=GameObject.CreatePrimitive(PrimitiveType.Cube);Object.DestroyImmediate(cap.GetComponent<Collider>());cap.name="Cut edge";cap.transform.SetParent(low.transform,false);cap.transform.localPosition=new Vector3(b.center.x,CutHeight,b.center.z);cap.transform.localScale=new Vector3(b.size.x,.05f,b.size.z);var cr=cap.GetComponent<MeshRenderer>();cr.shadowCastingMode=ShadowCastingMode.Off;cr.sharedMaterial=Edge(both);}
        }
        if(!any){Object.DestroyImmediate(low);return null;}
        low.SetActive(false);return low;
    }
    static Material Edge(Dictionary<Material,Material> both)
    {
        var path=Folder+"/"+WallShade+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m!=null)return m;m=new Material(Shader.Find("Universal Render Pipeline/Lit")){color=new Color(.2f,.21f,.21f)};m.SetFloat("_Smoothness",0);AssetDatabase.CreateAsset(m,path);return m;
    }
    static Material BothSides(Material source,Dictionary<Material,Material> both)
    {
        if(both.TryGetValue(source,out var m))return m;if(!source.HasProperty("_Cull")||source.GetFloat("_Cull")==0)return both[source]=source;
        Directory.CreateDirectory(Folder+"/Materials");var path=Folder+"/Materials/"+string.Concat(source.name.Split(Path.GetInvalidFileNameChars()))+" "+AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(source)).PadRight(6).Substring(0,6)+".mat";
        m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(source);AssetDatabase.CreateAsset(m,path);}m.SetFloat("_Cull",0);m.doubleSidedGI=true;return both[source]=m;
    }
    // Keep the part of a model below a height, cutting triangles that cross it.
    static Mesh Slice(Mesh source,Matrix4x4 toSpace,float height)
    {
        var v=source.vertices;var n=source.normals;var uv=source.uv;var col=source.colors32;bool hasN=n.Length==v.Length,hasUv=uv.Length==v.Length,hasC=col.Length==v.Length;var P=new List<Vector3>();var N=new List<Vector3>();var U=new List<Vector2>();var C=new List<Color32>();var normal=toSpace.inverse.transpose;bool flip=toSpace.determinant<0;var world=v.Select(p=>toSpace.MultiplyPoint3x4(p)).ToArray();
        int Add(int a,int b,float t){P.Add(Vector3.Lerp(world[a],world[b],t));N.Add(hasN?normal.MultiplyVector(Vector3.Lerp(n[a],n[b],t)).normalized:Vector3.up);U.Add(hasUv?Vector2.Lerp(uv[a],uv[b],t):Vector2.zero);C.Add(hasC?Color32.Lerp(col[a],col[b],t):new Color32(255,255,255,255));return P.Count-1;}
        var same=new Dictionary<int,int>();int Keep(int a){if(!same.TryGetValue(a,out int i)){i=Add(a,a,0);same[a]=i;}return i;}
        var subs=new List<List<int>>();for(int s=0;s<source.subMeshCount;s++){var t=source.GetTriangles(s);var o=new List<int>();
            for(int i=0;i<t.Length;i+=3){var poly=new List<int>();for(int k=0;k<3;k++){int a=t[i+k],b=t[i+(k+1)%3];bool ia=world[a].y<=height,ib=world[b].y<=height;if(ia)poly.Add(Keep(a));if(ia!=ib)poly.Add(Add(a,b,(height-world[a].y)/(world[b].y-world[a].y)));}
                for(int k=1;k+1<poly.Count;k++){o.Add(poly[0]);o.Add(poly[flip?k+1:k]);o.Add(poly[flip?k:k+1]);}}subs.Add(o);}
        if(subs.All(s=>s.Count==0))return null;var m=new Mesh();if(P.Count>65000)m.indexFormat=IndexFormat.UInt32;m.SetVertices(P);m.SetNormals(N);m.SetUVs(0,U);if(hasC)m.SetColors(C);m.subMeshCount=subs.Count;for(int s=0;s<subs.Count;s++)m.SetTriangles(subs[s],s);m.RecalculateBounds();m.UploadMeshData(false);return m;
    }
    // GENESIS OF BREATH's health bar: centred on its canvas, just over the head. Later missions kept an old
    // offset inside the canvas, which floated the bar far from the player.
    static void PlaceBar(string scene)
    {
        Open(scene);var player=All<PlayerScript>().Single();var health=player.GetComponent<PlayerHealth>();var world=health.GetComponentsInChildren<Minimalist.Bar.UI.BarCanvasBhv>(true).Single();
        var canvas=world.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=Camera.main;canvas.enabled=true;world.gameObject.SetActive(true);
        world.transform.position=player.transform.position+Vector3.up*(CharacterVisualScale.GameplayHeight+.45f);world.transform.rotation=Camera.main.transform.rotation;
        var bar=(RectTransform)world.GetComponentInChildren<Minimalist.Bar.UI.BarBhv>(true).transform;bar.gameObject.SetActive(true);bar.anchoredPosition3D=Vector3.zero;
        foreach(var o in new Object[]{canvas,world.gameObject,world.transform,bar})PrefabUtility.RecordPrefabInstancePropertyModifications(o);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
    }
}
