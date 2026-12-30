using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using LtAhmed.Missions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

// Nothing may vanish without a trace. Everything the camera looks through keeps its own lower part, closed on top;
// what hangs in the air keeps marked corners on the ground unless something below it still shows where it was.
// Also: tight volumes for turned models, and an entry for large objects that hid the player and had none.
public static partial class CampaignSeeThroughSetup
{
    public const string BasesRoot="See-through bases";
    static readonly string[] Based={"GENESIS OF BREATH","WINDPIPE SURREAL","LARYNX LABYRINTH","MEMO MELTDOWN","SINUS SECRETS","Voicebox Vale","VOCAL CORD VORTEX","SILENT WHIRLWIND","ARCANE BREEZE","KEYBOARD KAMIKAZE 1","ALVEOLI ABYSS","VISIONS & VAPOUR","VEILED SURGE"};
    static readonly System.Text.RegularExpressions.Regex Plant=new System.Text.RegularExpressions.Regex("bush|fern|plant|grass|flower",System.Text.RegularExpressions.RegexOptions.IgnoreCase),
        // Thin or natural things, or parts of a building whose walls have bases: a stump, a stub or a neighbour is enough.
        Slim=new System.Text.RegularExpressions.Regex("tree|palm|baobab|rock|cliff|pole|lamp|light|wall|window|ceiling|beam|frame|door|fence|gate|roof|post|pipe",System.Text.RegularExpressions.RegexOptions.IgnoreCase),
        Wing=new System.Text.RegularExpressions.Regex("wing",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    static bool BasesCommand(string command)
    {
        if(!command.StartsWith("bases-"))return false;var rest=command.Substring(6);string verb=rest.Substring(0,rest.IndexOf('-'));var scene=Based.Single(s=>Slug(s)==rest.Substring(verb.Length+1));
        if(verb=="audit"){Open(scene);Report(scene,"audit",null);}
        else if(verb=="add"){Open(scene);var keep=Recovery+"/"+scene+" before bases.unity";if(!File.Exists(keep))File.Copy("Assets/Scenes/"+scene+".unity",keep);var solids=ColliderState();AddBases(scene);Require(ColliderState()==solids,"Colliders unchanged");EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());AssetDatabase.SaveAssets();}
        else if(verb=="look"){Open(scene);Look(scene);EditorSceneManager.OpenScene("Assets/Scenes/"+scene+".unity");}
        else if(verb=="play")Begin(scene,command);
        else throw new ArgumentException(command);return true;
    }
    static MissionOccluders Cut()=>All<MissionOccluders>().Single(c=>c.entries.Length>0);
    static List<View> Seen(float step)
    {
        var orbit=All<PlayerCameraOrbit>().First();var so=new SerializedObject(orbit);float far=so.FindProperty("distance").floatValue,pitch=so.FindProperty("initialPitch").floatValue;var views=new List<View>();
        foreach(var p in Walkable(step))foreach(float t in new[]{pitch-15,pitch})for(int yaw=0;yaw<360;yaw+=45)views.Add(new View{feet=p,from=p+Vector3.up*1.5f+Quaternion.Euler(t,yaw,0)*Vector3.back*far});return views;
    }
    static float StepFor(){var tri=NavMesh.CalculateTriangulation();var b=new Bounds(tri.vertices[0],Vector3.zero);foreach(var v in tri.vertices)b.Encapsulate(v);return Mathf.Clamp(Mathf.Sqrt(b.size.x*b.size.z/900),2,6);}
    static bool Opened(MissionOccluders.Entry e,View v)=>MissionOccluders.Blocks(e,v.from,v.feet+Vector3.up*.8f)||MissionOccluders.Blocks(e,v.from,v.feet+Vector3.up*2.6f);
    static Dictionary<Renderer,MissionOccluders.Entry> Owners(IEnumerable<MissionOccluders.Entry> entries){var o=new Dictionary<Renderer,MissionOccluders.Entry>();foreach(var e in entries)foreach(var r in e.shell)if(r!=null)o[r]=e;return o;}
    static Dictionary<MeshRenderer,int> Left(MissionOccluders cut,List<View> views,out int hidden){var owners=Owners(cut.entries);return Blockers(Scenery().Where(Fixed).ToArray(),views,(v,r)=>owners.TryGetValue(r,out var e)&&Opened(e,v),out hidden);}
    static MeshRenderer[] Drawn(MissionOccluders.Entry e)
    {
        var rs=e.shell.OfType<MeshRenderer>().Where(r=>r!=null&&r.GetComponent<MeshFilter>()!=null&&r.GetComponent<MeshFilter>().sharedMesh!=null).ToArray();
        return rs.Where(r=>{var g=r.GetComponentInParent<LODGroup>(true);if(g==null)return true;var l=g.GetLODs();return l.Length==0||l[0].renderers.Contains(r)||!l.Any(q=>q.renderers.Contains(r));}).ToArray();
    }
    static Bounds Box(IEnumerable<Renderer> rs){var a=rs.ToArray();var b=a[0].bounds;foreach(var r in a)b.Encapsulate(r.bounds);return b;}
    // Something that stays visible on the ground inside this footprint, once the entry has opened.
    static bool Supported(MissionOccluders cut,MissionOccluders.Entry self,Bounds b,float floor,MeshRenderer[] scenery,Dictionary<Renderer,MissionOccluders.Entry> owners)
    {
        var zone=new Bounds(new Vector3(b.center.x,floor+.5f,b.center.z),new Vector3(b.size.x+.5f,1,b.size.z+.5f));
        if(cut.entries.Any(e=>e!=self&&e.outline!=null&&e.outline.GetComponentsInChildren<MeshRenderer>(true).Any(r=>World(r).Intersects(zone))))return true;
        return scenery.Any(r=>!owners.ContainsKey(r)&&r.bounds.size.y>.5f&&r.bounds.size.x<45&&r.bounds.size.z<45&&r.bounds.Intersects(zone));
    }
    // Bounds of a renderer that may be inactive.
    static Bounds World(MeshRenderer r){var m=r.GetComponent<MeshFilter>().sharedMesh.bounds;var b=new Bounds(r.transform.TransformPoint(m.center),Vector3.zero);for(int i=0;i<8;i++)b.Encapsulate(r.transform.TransformPoint(m.center+Vector3.Scale(m.extents,new Vector3((i&1)*2-1,(i&2)-1,(i&4)/2-1))));return b;}
    public static void AddBases(string scene)
    {
        var cut=Cut();var log=new StringBuilder();Physics.SyncTransforms();foreach(var old in All<Transform>().Where(t=>t!=null&&(t.name==BasesRoot&&t.parent==null||t.name==Marks)).ToArray())if(old!=null)Object.DestroyImmediate(old.gameObject);
        var root=new GameObject(BasesRoot).transform;Directory.CreateDirectory(Folder);AssetDatabase.Refresh();var store=Folder+"/"+scene+" bases.asset";AssetDatabase.DeleteAsset(store);var library=new Mesh{name=scene+" bases"};AssetDatabase.CreateAsset(library,store);
        var meshes=new Dictionary<string,Mesh>();var both=new Dictionary<Material,Material>();var entries=cut.entries.Where(e=>e.space!=null||e.shell.Any(r=>r!=null)).ToList();
        // Entries made by an earlier run lost their place with the old bases: put it back first.
        foreach(var e in entries.Where(e=>e.space==null).ToArray()){var rs=Drawn(e);if(rs.Length==0){entries.Remove(e);continue;}e.space=Space(root,Whole(rs[0]),rs);e.volume=Local(e.space,rs);}cut.entries=entries.ToArray();
        // Large objects that still hid the player: they get an entry like the others.
        var views=Seen(StepFor());var left=Left(cut,views,out int before);var owned=Owners(entries);int added=0;
        foreach(var g in left.Where(l=>l.Value>=Mathf.Max(5,views.Count/4000)).Select(l=>Whole(l.Key)).Distinct().ToArray())
        {
            var rs=g.GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled&&!owned.ContainsKey(r)&&Fixed(r)).ToArray();if(rs.Length==0)continue;var b=Box(rs);if(b.size.y<2.4f&&b.min.y<1.5f||Plant.IsMatch(g.name)||Mathf.Max(b.size.x,b.size.z)>25||Hierarchy(g).ToLowerInvariant() is var full&&(g.name.ToLowerInvariant().Contains("rock")||g.name.ToLowerInvariant().Contains("cliff")||full.Contains("cliff faces")))continue; // merged groves, cliffs and wrecks of that size stay
            var e=new MissionOccluders.Entry{shell=rs};var at=Space(root,g,rs);e.space=at;e.volume=Local(at,rs);entries.Add(e);foreach(var r in rs)owned[r]=e;added++;log.AppendLine("NEW "+Hierarchy(g)+" "+b.center.ToString("F0")+" "+b.size.ToString("F1"));
        }
        cut.entries=entries.ToArray();var scenery=Scenery();var over=new List<(MissionOccluders.Entry e,Transform at,MeshRenderer[] rs)>();int bases=0,capped=0,boxed=0,corners=0,held=0;
        foreach(var e in entries.Where(e=>e.outline==null))
        {
            var rs=Drawn(e);if(rs.Length==0)continue;var g=Whole(rs[0]);var at=e.space!=null&&e.space.parent==root?e.space:Space(root,g,rs);var b=Local(at,rs);
            if(e.space==null){e.space=at;e.volume=b;}
            // Veils made as one upright box round a turned model reached far past it.
            if(e.space!=null&&e.space.name.StartsWith("Camera volume / SM_")){e.space=at;e.volume=b;}
            e.parts=e.space==at&&Mathf.Max(b.size.x,b.size.z)>6&&Mathf.Min(b.size.x,b.size.z)>1.2f?Slabs(at,rs,b):Array.Empty<Bounds>();
            bool wall=Mathf.Min(b.size.x,b.size.z)<1.2f&&b.size.y>1.2f;e.outline=Outline(at,rs,b,wall,meshes,both,library,scene);
            if(e.outline==null){over.Add((e,at,rs));continue;}bases++;if(!(wall&&rs.Length==1)){float lid=Cap(at,e.outline.transform,rs,library,both);if(lid>0)capped++;if(lid<.35f*b.size.x*b.size.z&&Solid(at,b)){Plinth(at,e.outline.transform,b,rs,both);boxed++;}}
            log.AppendLine("BASE "+at.name+" "+at.position.ToString("F0"));
        }
        // Overhead pieces, once every wall below them has its base.
        foreach(var (e,at,rs) in over)
        {
            var b=Box(rs);if(IsWing(e,rs)){e.outline=Rim(at,rs,library,both);corners++;continue;}
            if(!NeedsMark(e,rs)&&Supported(cut,e,b,at.position.y,scenery,owned)){held++;continue;}
            e.outline=Corners(at,Local(at,rs),rs[0].sharedMaterial,both);corners++;log.AppendLine("CORNERS "+at.name+" "+at.position.ToString("F0"));
        }
        // A few stubs, or a base buried under raised ground, are no base. Judged by what can really be seen of it.
        foreach(var e in entries.Where(e=>e.outline!=null))
        {
            var rs=Drawn(e);if(rs.Length>0&&IsWing(e,rs)&&!e.outline.GetComponentsInChildren<Transform>(true).Any(q=>q.name=="Rim")){var spot=Space(root,Whole(rs[0]),rs);var rim=Rim(spot,rs,library,both);rim.name=Marks;rim.SetActive(true);rim.transform.SetParent(e.outline.transform,true);corners++;if(spot.childCount==0&&e.space!=spot)Object.DestroyImmediate(spot.gameObject);log.AppendLine("RIM "+rs[0].name);continue;}
            if(rs.Length==0||!NeedsMark(e,rs)||Strength(e,rs)>=Enough(e,rs))continue;var g=Whole(rs[0]);var at=Space(root,g,rs);var b=Local(at,rs);var holder=new GameObject(Marks).transform;holder.SetPositionAndRotation(at.position,at.rotation);
            if(Solid(at,b)){Plinth(at,holder,b,rs,both);boxed++;}else{var c=Corners(at,b,rs[0].sharedMaterial,both).transform;c.gameObject.SetActive(true);while(c.childCount>0)c.GetChild(0).SetParent(holder,true);Object.DestroyImmediate(c.gameObject);corners++;}
            holder.SetParent(e.outline.transform,true);if(at.childCount==0&&e.space!=at)Object.DestroyImmediate(at.gameObject);log.AppendLine("STRONGER "+rs[0].name+" "+b.size.ToString("F1")+" now "+Strength(e,rs).ToString("F2"));
        }
        foreach(var e in entries.Where(e=>e.outline!=null)){var rs=Drawn(e);if(rs.Length>0&&NeedsMark(e,rs))log.AppendLine("HAS "+(e.space!=null?e.space.name:"?")+" / "+rs[0].name+" "+Strength(e,rs).ToString("F2")+" of "+Enough(e,rs)+", base at "+e.outline.transform.position.ToString("F0")+" object at "+Box(rs).center.ToString("F0"));}
        foreach(var m in both.Values)EditorUtility.SetDirty(m);cut.entries=entries.ToArray();EditorUtility.SetDirty(cut);
        log.Insert(0,"ADDED new entries "+added+", cut bases "+bases+" (closed on top "+capped+", with a box "+boxed+"), corner marks "+corners+", overhead with something below "+held+", triangles "+meshes.Values.Where(m=>m!=null).Sum(m=>m.triangles.Length/3)+"\n");Directory.CreateDirectory(Evidence);File.WriteAllText(Evidence+"/bases-"+Slug(scene)+".txt",log.ToString());
        Report(scene,"after",before);
    }
    const string Marks="Added marks";
    // A solid thing needs nearly a full kerb, or it reads as litter; posts and cords are enough for what can be walked under.
    static float Enough(MissionOccluders.Entry e,MeshRenderer[] rs){var b=Box(rs);var at=new GameObject("probe").transform;at.position=new Vector3(b.center.x,FloorNear(b),b.center.z);var g=Whole(rs[0]);var f=g.right;f.y=0;if(f.sqrMagnitude>.01f)at.rotation=Quaternion.Euler(0,Quaternion.LookRotation(f).eulerAngles.y,0);bool solid=Solid(at,Local(at,rs));Object.DestroyImmediate(at.gameObject);return solid?1f:.3f;}
    static bool IsWing(MissionOccluders.Entry e,MeshRenderer[] rs)=>Wing.IsMatch(rs[0].name)||e.space!=null&&Wing.IsMatch(e.space.name);
    static bool NeedsMark(MissionOccluders.Entry e,MeshRenderer[] rs){var b=Box(rs);return b.size.x*b.size.z>5&&Mathf.Min(b.size.x,b.size.z)>1.5f&&!Slim.IsMatch(rs[0].name)&&!(e.space!=null&&Slim.IsMatch(e.space.name))&&!IsWing(e,rs);}
    // Upright surface of the base above the ground, against a full kerb of cut height round the footprint.
    static float Strength(MissionOccluders.Entry e,MeshRenderer[] rs)
    {
        var b=Box(rs);float floor=FloorNear(b),area=0;foreach(var r in e.outline.GetComponentsInChildren<MeshRenderer>(true)){var mesh=r.GetComponent<MeshFilter>().sharedMesh;if(mesh==null)continue;var v=mesh.vertices.Select(p=>r.transform.TransformPoint(p)).ToArray();var t=mesh.triangles;for(int i=0;i<t.Length;i+=3){var x=v[t[i]];var y=v[t[i+1]];var z=v[t[i+2]];if(Mathf.Max(x.y,y.y,z.y)<floor+.12f)continue;var n=Vector3.Cross(y-x,z-x);if(Mathf.Abs(n.y)<.7f*n.magnitude)area+=n.magnitude/2;}}
        return area/(2*(b.size.x+b.size.z)*CutHeight);
    }
    // A wing in the air: its edge stays, as a thin band at its own height.
    static GameObject Rim(Transform at,MeshRenderer[] rs,Mesh library,Dictionary<Material,Material> both)
    {
        var all=rs.SelectMany(r=>{var m=at.worldToLocalMatrix*r.transform.localToWorldMatrix;return r.GetComponent<MeshFilter>().sharedMesh.vertices.Select(p=>m.MultiplyPoint3x4(p));}).ToArray();var o=Hull(all.Select(p=>new Vector2(p.x,p.z)).ToList());var line=o.Select(q=>all.OrderBy(p=>(new Vector2(p.x,p.z)-q).sqrMagnitude).First()).ToArray();var mid=line.Aggregate(Vector3.zero,(a,q)=>a+q)/line.Length;
        var P=new List<Vector3>();var T=new List<int>();foreach(var q in line){P.Add(q);P.Add(q+(mid-q).normalized*.35f);}int n=line.Length;for(int i=0;i<n;i++){int a=2*i,b=2*((i+1)%n);T.AddRange(new[]{a,b,b+1,a,b+1,a+1,b+1,b,a,a+1,b+1,a});}
        var mesh=new Mesh{name="Rim "+rs[0].name};mesh.SetVertices(P);mesh.SetTriangles(T,0);mesh.SetNormals(P.Select(_=>Vector3.up).ToList());mesh.RecalculateBounds();AssetDatabase.AddObjectToAsset(mesh,library);
        var low=new GameObject("Low outline while the camera looks through");low.transform.SetParent(at,false);var go=new GameObject("Rim",typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(low.transform,false);go.GetComponent<MeshFilter>().sharedMesh=mesh;var x=go.GetComponent<MeshRenderer>();x.sharedMaterial=Edge(both);x.shadowCastingMode=ShadowCastingMode.Off;low.SetActive(false);return low;
    }
    static Transform Space(Transform root,Transform g,MeshRenderer[] rs)
    {
        var at=new GameObject(g.name).transform;at.SetParent(root,false);var c=Box(rs);var facing=g.right;facing.y=0;at.SetPositionAndRotation(new Vector3(c.center.x,FloorNear(c),c.center.z),Quaternion.Euler(0,facing.sqrMagnitude>.01f?Quaternion.LookRotation(facing).eulerAngles.y:0,0));return at;
    }
    // Eight boxes along the longer side, each as wide and high as the model is there.
    static Bounds[] Slabs(Transform at,MeshRenderer[] rs,Bounds b)
    {
        int axis=b.size.x>b.size.z?0:2;const int n=8;var made=new Bounds?[n];float start=b.min[axis],step=b.size[axis]/n;
        foreach(var r in rs){var mesh=r.GetComponent<MeshFilter>().sharedMesh;var m=at.worldToLocalMatrix*r.transform.localToWorldMatrix;var v=mesh.vertices.Select(p=>m.MultiplyPoint3x4(p)).ToArray();var t=mesh.triangles;
            for(int i=0;i<t.Length;i+=3){var p=new[]{v[t[i]],v[t[i+1]],v[t[i+2]]};float lo=p.Min(q=>q[axis]),hi=p.Max(q=>q[axis]);for(int k=Mathf.Clamp((int)((lo-start)/step),0,n-1);k<=Mathf.Clamp((int)((hi-start)/step),0,n-1);k++){float a=start+k*step,z=a+step;
                foreach(var q in Inside(p,axis,a,z)){if(made[k]==null)made[k]=new Bounds(q,Vector3.zero);else{var x=made[k].Value;x.Encapsulate(q);made[k]=x;}}}}}
        // A little wider than the model, so the player's shoulders are clear too.
        return made.Where(x=>x!=null).Select(x=>{var q=x.Value;q.Expand(new Vector3(.7f,.2f,.7f));return q;}).ToArray();
    }
    static IEnumerable<Vector3> Inside(Vector3[] p,int axis,float a,float z){for(int i=0;i<3;i++){var u=p[i];var w=p[(i+1)%3];if(u[axis]>=a&&u[axis]<=z)yield return u;foreach(float at in new[]{a,z})if(u[axis]<at!=w[axis]<at)yield return Vector3.Lerp(u,w,(at-u[axis])/(w[axis]-u[axis]));}}
    // The whole footprint can be walked into, not only a trunk in the middle of it.
    static bool Solid(Transform at,Bounds b)=>new[]{(-.3f,-.3f),(.3f,-.3f),(-.3f,.3f),(.3f,.3f)}.All(q=>Physics.CheckSphere(at.TransformPoint(new Vector3(b.center.x+q.Item1*b.size.x,.55f,b.center.z+q.Item2*b.size.z)),.15f,~0,QueryTriggerInteraction.Ignore));
    // Buildings on stilts have nearly nothing below the cut: a low box in their own colour stands for them.
    static void Plinth(Transform at,Transform low,Bounds b,MeshRenderer[] rs,Dictionary<Material,Material> both)
    {
        void Block(string n,Vector3 c,Vector3 s,Material q){var g=GameObject.CreatePrimitive(PrimitiveType.Cube);Object.DestroyImmediate(g.GetComponent<Collider>());g.name=n;g.transform.SetParent(low,false);g.transform.localPosition=c;g.transform.localScale=s;var r=g.GetComponent<MeshRenderer>();r.sharedMaterial=q;r.shadowCastingMode=ShadowCastingMode.Off;}
        Block("Base box",new Vector3(b.center.x,.35f,b.center.z),new Vector3(b.size.x*.94f,.7f,b.size.z*.94f),BoxSide());Block("Cut edge",new Vector3(b.center.x,.715f,b.center.z),new Vector3(b.size.x*.94f-.3f,.03f,b.size.z*.94f-.3f),Edge(both));
    }
    static Material BoxSide()
    {
        var path=Folder+"/Base box.mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m!=null)return m;m=new Material(Shader.Find("Universal Render Pipeline/Lit")){color=new Color(.36f,.34f,.31f)};m.SetFloat("_Smoothness",0);AssetDatabase.CreateAsset(m,path);return m;
    }
    // Close the cut: one dark lid per connected piece, but only where the object is solid to walk into.
    static float Cap(Transform at,Transform low,MeshRenderer[] rs,Mesh library,Dictionary<Material,Material> both)
    {
        const float h=CutHeight-.01f;float covered=0;var P=new List<Vector3>();var T=new List<int>();
        foreach(var r in rs)
        {
            var mesh=r.GetComponent<MeshFilter>().sharedMesh;var m=at.worldToLocalMatrix*r.transform.localToWorldMatrix;var v=mesh.vertices.Select(p=>m.MultiplyPoint3x4(p)).ToArray();var t=mesh.triangles;var weld=new Dictionary<Vector3Int,int>();var id=v.Select(p=>{var k=Vector3Int.RoundToInt(p*200);if(!weld.TryGetValue(k,out int i))weld[k]=i=weld.Count;return i;}).ToArray();
            var up=Enumerable.Range(0,weld.Count).ToArray();int Find(int i){while(up[i]!=i)i=up[i]=up[up[i]];return i;}for(int i=0;i<t.Length;i+=3){up[Find(id[t[i]])]=Find(id[t[i+1]]);up[Find(id[t[i+1]])]=Find(id[t[i+2]]);}
            var ring=new Dictionary<int,List<Vector2>>();for(int i=0;i<t.Length;i++){int a=t[i],b=t[i-i%3+(i%3+1)%3];if(v[a].y<=h==v[b].y<=h)continue;var q=Vector3.Lerp(v[a],v[b],(h-v[a].y)/(v[b].y-v[a].y));int k=Find(id[a]);if(!ring.TryGetValue(k,out var l))ring[k]=l=new List<Vector2>();l.Add(new Vector2(q.x,q.z));}
            // Legs and lattices: how much of the outer side the model itself closes below the cut.
            var side=new Dictionary<int,float>();for(int i=0;i<t.Length;i+=3){var a=v[t[i]];var b=v[t[i+1]];var c=v[t[i+2]];if((a.y+b.y+c.y)/3>h)continue;var n=Vector3.Cross(b-a,c-a);if(Mathf.Abs(n.y)>.7f*n.magnitude)continue;int k=Find(id[t[i]]);side[k]=(side.TryGetValue(k,out float q)?q:0)+n.magnitude/2;}
            foreach(var (piece,l) in ring.Select(x=>(x.Key,x.Value))){var o=Hull(l);if(o.Count<3)continue;var mid=Vector2.zero;foreach(var q in o)mid+=q;mid/=o.Count;if(o.Max(q=>(q-mid).magnitude)<.12f)continue;var w=at.TransformPoint(new Vector3(mid.x,.55f,mid.y));if(!Physics.CheckSphere(w,.15f,~0,QueryTriggerInteraction.Ignore))continue;int s=P.Count;foreach(var q in o)P.Add(new Vector3(q.x,h,q.y));for(int k=1;k+1<o.Count;k++)T.AddRange(new[]{s,s+k+1,s+k});
                float around=0,area=0;for(int k=0;k<o.Count;k++){var q=o[(k+1)%o.Count];around+=(q-o[k]).magnitude;area+=(o[k].x*q.y-q.x*o[k].y)/2;}covered+=Mathf.Abs(area);
                if((side.TryGetValue(piece,out float shut)?shut:0)<.35f*around*h)for(int k=0;k<o.Count;k++){var a=o[k];var c=o[(k+1)%o.Count];int j=P.Count;P.Add(new Vector3(a.x,h,a.y));P.Add(new Vector3(c.x,h,c.y));P.Add(new Vector3(c.x,0,c.y));P.Add(new Vector3(a.x,0,a.y));T.AddRange(new[]{j,j+1,j+2,j,j+2,j+3});}}
        }
        if(T.Count==0)return 0;var lid=new Mesh{name="Lid "+at.name};lid.SetVertices(P);lid.SetTriangles(T,0);lid.RecalculateNormals();lid.RecalculateBounds();AssetDatabase.AddObjectToAsset(lid,library);
        var go=new GameObject("Cut edge",typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(low,false);go.GetComponent<MeshFilter>().sharedMesh=lid;var x=go.GetComponent<MeshRenderer>();x.sharedMaterial=Edge(both);x.shadowCastingMode=ShadowCastingMode.Off;return Mathf.Max(.001f,covered);
    }
    // Counter-clockwise outer line of a set of points.
    static List<Vector2> Hull(List<Vector2> points)
    {
        var p=points.Distinct().OrderBy(q=>q.x).ThenBy(q=>q.y).ToList();if(p.Count<3)return new List<Vector2>();var h=new List<Vector2>();float Turn(Vector2 a,Vector2 b,Vector2 c)=>(b.x-a.x)*(c.y-a.y)-(b.y-a.y)*(c.x-a.x);
        for(int pass=0;pass<2;pass++){int start=h.Count;foreach(var q in p){while(h.Count>=start+2&&Turn(h[h.Count-2],h[h.Count-1],q)<=0)h.RemoveAt(h.Count-1);h.Add(q);}h.RemoveAt(h.Count-1);p.Reverse();}return h;
    }
    // For roofs and nets on nothing: four low blocks and a thin line between them. Nobody bumps into it.
    static GameObject Corners(Transform at,Bounds b,Material like,Dictionary<Material,Material> both)
    {
        var low=new GameObject("Low outline while the camera looks through").transform;low.SetParent(at,false);var m=like!=null?BothSides(like,both):Edge(both);
        void Block(Vector3 c,Vector3 s,Material q){var g=GameObject.CreatePrimitive(PrimitiveType.Cube);Object.DestroyImmediate(g.GetComponent<Collider>());g.name="Base";g.transform.SetParent(low,false);g.transform.localPosition=c;g.transform.localScale=s;var r=g.GetComponent<MeshRenderer>();r.sharedMaterial=q;r.shadowCastingMode=ShadowCastingMode.Off;}
        float x=Mathf.Max(.2f,b.extents.x-.2f),z=Mathf.Max(.2f,b.extents.z-.2f);foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})Block(new Vector3(b.center.x+i*x,.6f,b.center.z+j*z),new Vector3(.4f,1.2f,.4f),m);
        foreach(int i in new[]{-1,1}){Block(new Vector3(b.center.x,.4f,b.center.z+i*z),new Vector3(2*x,.1f,.12f),Edge(both));Block(new Vector3(b.center.x+i*x,.4f,b.center.z),new Vector3(.12f,.1f,2*z),Edge(both));}
        low.gameObject.SetActive(false);return low.gameObject;
    }
    static int Bare(MissionOccluders cut,StringBuilder log)
    {
        var owners=Owners(cut.entries);var scenery=Scenery();int bare=0;foreach(var e in cut.entries.Where(e=>e.outline!=null)){var q=Drawn(e);if(q.Length>0&&NeedsMark(e,q)&&Strength(e,q)<Enough(e,q)*.55f){bare++;log.AppendLine("WEAK "+q[0].name+" "+Box(q).center.ToString("F0")+" "+Strength(e,q).ToString("F2"));}}
        foreach(var e in cut.entries.Where(e=>e.outline==null)){var rs=Drawn(e);if(rs.Length==0)continue;var b=Box(rs);float floor=FloorNear(b);
            // What stands on the ground itself needs its own base; only what hangs above it may rely on something else.
            if(b.min.y>floor+CutHeight-.15f&&Supported(cut,e,b,floor,scenery,owners))continue;bare++;log.AppendLine("BARE "+(e.space!=null?e.space.name:"?")+" "+b.center.ToString("F0"));}return bare;
    }
    static void Report(string scene,string name,int? before)
    {
        var cut=Cut();var log=new StringBuilder();int bare=Bare(cut,log);var views=Seen(StepFor());var left=Left(cut,views,out int hidden);string Share(int n)=>n+" ("+(100f*n/views.Count).ToString("F1")+"%)";
        log.Insert(0,"SUMMARY "+scene+": entries "+cut.entries.Length+", vanish without a trace "+bare+", views "+views.Count+", player hidden "+(before!=null?"before "+Share(before.Value)+", now ":"")+Share(hidden)+"\n");foreach(var l in left.OrderByDescending(l=>l.Value).Take(25))log.AppendLine("LEFT "+l.Value+" "+Hierarchy(l.Key.transform)+" "+l.Key.bounds.center.ToString("F0")+" "+l.Key.bounds.size.ToString("F1"));
        File.WriteAllText(Evidence+"/bases-"+name+"-"+Slug(scene)+".txt",log.ToString());
        if(name!="after")return;
        // One place per kind of object where it stands between camera and player, for pictures and the play test.
        var spots=new List<string>();foreach(var kind in cut.entries.Where(e=>Drawn(e).Length>0).GroupBy(e=>System.Text.RegularExpressions.Regex.Replace(Drawn(e)[0].name.Replace("Base",""),@"[\s\d()_]+$","")+(e.outline==null?" / overhead":"")).OrderBy(k=>k.First().space.parent!=null&&k.First().space.parent.name==BasesRoot?0:1).Take(14))
        {
            var found=kind.Select(e=>{var c=Box(Drawn(e)).center;return (e,v:views.Where(v=>MissionOccluders.Blocks(e,v.from,v.feet+Vector3.up*.8f)&&MissionOccluders.Blocks(e,v.from,v.feet+Vector3.up*2.6f)).OrderBy(v=>Mathf.Abs(Vector2.Distance(new Vector2(v.feet.x,v.feet.z),new Vector2(c.x,c.z))-4)).FirstOrDefault());}).FirstOrDefault(q=>q.v!=null);if(found.v==null)continue;
            spots.Add(string.Join(";",new[]{found.v.feet.x,found.v.feet.y,found.v.feet.z,found.v.from.x,found.v.from.y,found.v.from.z}.Select(f=>f.ToString("R",CultureInfo.InvariantCulture)))+";"+Array.IndexOf(cut.entries,found.e)+";"+kind.Key);
        }
        File.WriteAllLines(Recovery+"/bases-"+Slug(scene)+".txt",spots);
    }
    static (Vector3 feet,Vector3 from,int entry,string kind)[] BaseSpots(string scene)=>File.ReadAllLines(Recovery+"/bases-"+Slug(scene)+".txt").Select(l=>{var f=l.Split(';');float N(int i)=>float.Parse(f[i],CultureInfo.InvariantCulture);return (new Vector3(N(0),N(1),N(2)),new Vector3(N(3),N(4),N(5)),int.Parse(f[6]),f[7]);}).ToArray();
    // Edit-mode pictures of each kind, whole and opened, with a red figure where the player stands.
    static void Look(string scene)
    {
        var cut=Cut();var main=Camera.main;var figure=GameObject.CreatePrimitive(PrimitiveType.Capsule);figure.transform.localScale=new Vector3(1,1.4f,1);var red=new Material(Shader.Find("Universal Render Pipeline/Unlit")){color=new Color(1,.1f,.1f)};figure.GetComponent<Renderer>().sharedMaterial=red;int n=0;
        foreach(var old in Directory.GetFiles(Evidence,"base-"+Slug(scene)+"-*.png"))File.Delete(old);
        foreach(var (feet,from,at,kind) in BaseSpots(scene))
        {
            n++;figure.transform.position=feet+Vector3.up*1.4f;var v=new View{feet=feet,from=from};var open=cut.entries.Where(e=>e.space!=null&&Opened(e,v)).ToArray();Shoot("base-"+Slug(scene)+"-"+n.ToString("00")+"-a",main,from,feet+Vector3.up*1.5f);
            foreach(var e in open){foreach(var r in e.shell)if(r!=null)r.forceRenderingOff=true;if(e.outline!=null)e.outline.SetActive(true);}Shoot("base-"+Slug(scene)+"-"+n.ToString("00")+"-b",main,from,feet+Vector3.up*1.5f);foreach(var e in open){foreach(var r in e.shell)if(r!=null)r.forceRenderingOff=false;if(e.outline!=null)e.outline.SetActive(false);}
        }
        Object.DestroyImmediate(figure);Object.DestroyImmediate(red);
    }
    static void Shoot(string name,Camera main,Vector3 from,Vector3 to)
    {
        var go=new GameObject("See-through evidence camera");var c=go.AddComponent<Camera>();c.CopyFrom(main);c.enabled=false;c.transform.SetPositionAndRotation(from,Quaternion.LookRotation(to-from));c.fieldOfView=58;c.farClipPlane=1000;var rt=new RenderTexture(800,450,24);var old=RenderTexture.active;
        try{rt.Create();c.targetTexture=rt;RenderPipeline.SubmitRenderRequest(c,new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest{destination=rt});RenderTexture.active=rt;var t=new Texture2D(800,450,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,800,450),0,0);t.Apply();File.WriteAllBytes(Evidence+"/"+name+".png",t.EncodeToPNG());Object.DestroyImmediate(t);}finally{RenderTexture.active=old;c.targetTexture=null;Object.DestroyImmediate(rt);Object.DestroyImmediate(go);}
    }
    // Play test: with the real player and camera, each kind opens, leaves its base, and closes again.
    static IEnumerator BasesScenario()
    {
        yield return Pause(1);var manager=All<GameManager>().Single();var flow=manager.authoredMission;var player=flow.player;var cut=Cut();var camera=Camera.main;Check(cut.OpenCount==0,"Nothing is open during the opening cutscene");manager.missionCinematic.Skip();yield return Pause(1.2f);
        foreach(var g in All<NPCController>().Where(g=>g.gameObject.activeInHierarchy)){g.SetInvestigationPaused(true);g.enabled=false;var a=g.GetComponent<NavMeshAgent>();if(a.enabled&&a.isOnNavMesh)a.isStopped=true;foreach(var b in g.GetComponentsInChildren<Behaviour>(true))if(b is FieldOfView||b is TriggerSound||b is Weapon)b.enabled=false;}
        camera.GetComponent<PlayerCameraOrbit>().enabled=false;yield return null;foreach(var d in camera.GetComponents<Behaviour>().Where(b=>b is Cinemachine.CinemachineBrain))d.enabled=false;string Solid()=>string.Join("|",All<Collider>().Where(c=>c.gameObject.isStatic).Select(c=>c.GetInstanceID()+":"+c.enabled+c.bounds.center.ToString("F1")));var solid=Solid();
        foreach(var (feet,from,at,kind) in BaseSpots(playing))
        {
            var e=cut.entries[at];Require(player.GetComponent<NavMeshAgent>().Warp(feet),"Warp");camera.transform.SetPositionAndRotation(from,Quaternion.LookRotation(feet+Vector3.up*1.5f-from));yield return null;yield return null;yield return null;
            Check(e.open&&(e.outline==null||e.outline.activeInHierarchy&&e.outline.GetComponentsInChildren<MeshRenderer>().Length>0),"Opens and leaves "+(e.outline==null?"what stands below it: ":"its base: ")+kind);
        }
        foreach(var x in cut.entries)x.changed=0;camera.transform.position=player.transform.position+new Vector3(0,3,-.2f);yield return Pause(.6f);var stuck=cut.entries.Where(e=>e.open&&!Opened(e,new View{feet=player.transform.position,from=camera.transform.position})).ToArray();Check(stuck.Length==0,"Everything closes again");
        Check(cut.entries.Where(e=>!e.open).All(e=>(e.outline==null||!e.outline.activeSelf)&&e.shell.All(r=>r==null||!r.forceRenderingOff)),"Closed objects look as before, with no base showing");Check(Solid()==solid,"Nothing solid has changed");
        var times=new List<float>();foreach(bool on in new[]{false,true}){cut.enabled=on;yield return Pause(.3f);times.Clear();for(float end=Time.realtimeSinceStartup+2;Time.realtimeSinceStartup<end;){times.Add(Time.unscaledDeltaTime*1000);yield return null;}times.Sort();results.AppendLine("INFO: Editor frame, see-through "+(on?"on":"off")+": median "+times[times.Count/2].ToString("F1")+" ms ("+cut.entries.Length+" objects)");}
    }
}
