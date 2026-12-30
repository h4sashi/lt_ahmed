using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LtAhmed.Missions;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Object=UnityEngine.Object;

// The papers of VISIONS & VAPOUR, drawn once as pictures: the same sheet lies in a cutscene, on the board and in the player's hand.
public static partial class VisionsReconstruction
{
    static readonly Color PaperC=new Color(.886f,.855f,.776f),InkC=new Color(.15f,.14f,.14f),SoftInk=new Color(.44f,.41f,.36f),RedInk=new Color(.58f,.15f,.09f),PatchGreen=new Color(.18f,.227f,.20f),PatchGold=new Color(.77f,.69f,.49f),PatchPale=new Color(.89f,.84f,.68f);
    static RectTransform Card(Transform parent,string name,Vector2 min,Vector2 max,Color color,float turn=0){var g=new GameObject(name,typeof(RectTransform),typeof(Image));g.transform.SetParent(parent,false);var r=(RectTransform)g.transform;r.anchorMin=min;r.anchorMax=max;r.offsetMin=r.offsetMax=Vector2.zero;r.localRotation=Quaternion.Euler(0,0,turn);var i=g.GetComponent<Image>();i.color=color;i.raycastTarget=false;return r;}
    static TMP_Text Line(Transform parent,string text,Vector2 min,Vector2 max,float size,Color color,TextAlignmentOptions align=TextAlignmentOptions.Left){var g=new GameObject("Text / "+text.Split('\n')[0],typeof(RectTransform),typeof(TextMeshProUGUI));g.transform.SetParent(parent,false);var l=g.GetComponent<TMP_Text>();l.font=font;l.fontSize=size;l.text=text;l.color=color;l.alignment=align;l.raycastTarget=false;l.fontStyle=FontStyles.Bold;l.enableWordWrapping=false;l.rectTransform.anchorMin=min;l.rectTransform.anchorMax=max;l.rectTransform.offsetMin=l.rectTransform.offsetMax=Vector2.zero;return l;}
    static void Stroke(Transform parent,Vector2 size,Vector2 a,Vector2 b,float w,Color c){var r=Card(parent,"Stroke",Vector2.zero,Vector2.zero,c);var pa=Vector2.Scale(a,size);var pb=Vector2.Scale(b,size);r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=(pa+pb)/2;r.sizeDelta=new Vector2((pb-pa).magnitude+w*.6f,w);r.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(pb.y-pa.y,pb.x-pa.x)*Mathf.Rad2Deg);}
    static RawImage Picture(Transform parent,string name,Texture t,Vector2 min,Vector2 max){var g=new GameObject(name,typeof(RectTransform),typeof(RawImage));g.transform.SetParent(parent,false);var r=(RectTransform)g.transform;r.anchorMin=min;r.anchorMax=max;r.offsetMin=r.offsetMax=Vector2.zero;var i=g.GetComponent<RawImage>();i.texture=t;i.raycastTarget=false;return i;}
    // A page is laid out with ordinary UI, photographed, and finished pixel by pixel: stains, burns, edges.
    static Texture2D Page(string name,int w,int h,Color paper,Action<RectTransform> draw,Func<float,float,Color,Color> finish)
    {
        var far=new Vector3(0,-900,0);var go=new GameObject("Page",typeof(RectTransform),typeof(Canvas));foreach(var c in new[]{go})c.layer=5;var canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;var root=(RectTransform)go.transform;root.sizeDelta=new Vector2(w,h);root.position=far;root.localScale=Vector3.one*.01f;var back=Card(root,"Paper",Vector2.zero,Vector2.one,paper);draw(root);foreach(var t in go.GetComponentsInChildren<Transform>(true))t.gameObject.layer=5;foreach(var t in go.GetComponentsInChildren<TMP_Text>())t.ForceMeshUpdate();Canvas.ForceUpdateCanvases();
        var eye=new GameObject("Page camera").AddComponent<Camera>();eye.transform.position=far+Vector3.back*5;eye.orthographic=true;eye.orthographicSize=h*.005f;eye.aspect=(float)w/h;eye.cullingMask=1<<5;eye.clearFlags=CameraClearFlags.SolidColor;eye.backgroundColor=paper;eye.farClipPlane=20;var rt=new RenderTexture(w*2,h*2,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);rt.antiAliasing=1;rt.Create();eye.targetTexture=rt;RenderPipeline.SubmitRenderRequest(eye,new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest{destination=rt});var old=RenderTexture.active;RenderTexture.active=rt;var big=new Texture2D(w*2,h*2,TextureFormat.RGB24,false);big.ReadPixels(new Rect(0,0,w*2,h*2),0,0);big.Apply();RenderTexture.active=old;var px=big.GetPixels();var o=new Texture2D(w,h,TextureFormat.RGBA32,false);
        for(int y=0;y<h;y++)for(int x=0;x<w;x++){var c=(px[y*2*w*2+x*2]+px[y*2*w*2+x*2+1]+px[(y*2+1)*w*2+x*2]+px[(y*2+1)*w*2+x*2+1])/4;c.a=1;o.SetPixel(x,y,finish((x+.5f)/w,(y+.5f)/h,c));}
        eye.targetTexture=null;Object.DestroyImmediate(eye.gameObject);Object.DestroyImmediate(go);Object.DestroyImmediate(rt);Object.DestroyImmediate(big);o.Apply();return Store(name,o);
    }
    static Texture2D Store(string name,Texture2D t){string path=Folder+"/"+Safe(name)+".png";File.WriteAllBytes(path,t.EncodeToPNG());Object.DestroyImmediate(t);AssetDatabase.ImportAsset(path);var i=(TextureImporter)AssetImporter.GetAtPath(path);i.wrapMode=TextureWrapMode.Clamp;i.alphaIsTransparency=true;i.mipmapEnabled=true;i.npotScale=TextureImporterNPOTScale.None;i.maxTextureSize=1024;i.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(path);}
    static Color Aged(float x,float y,Color c,int seed){var luck=new System.Random(seed);float k=1;for(int i=0;i<16;i++){float sx=(float)luck.NextDouble(),sy=(float)luck.NextDouble(),r=.02f+(float)luck.NextDouble()*.04f;if(new Vector2(x-sx,(y-sy)*.8f).magnitude<r)k*=.965f;}c.r*=k;c.g*=k;c.b*=k;return c;}
    static bool Inside(Vector2 q,Vector2[] p){bool s=false;for(int i=0,j=p.Length-1;i<p.Length;j=i++)if(p[i].y>q.y!=p[j].y>q.y&&q.x<(p[j].x-p[i].x)*(q.y-p[i].y)/(p[j].y-p[i].y)+p[i].x)s=!s;return s;}

    static Texture2D patchPicture,dutyPicture,orderPicture,reportPicture,photoPicture,photoNoRook,photoNoTaji,patchCard;
    static void Papers()
    {
        // The unit patch: a shield, a tower, UNIT 4.
        var shield=new[]{new Vector2(.5f,.99f),new Vector2(.99f,.84f),new Vector2(.965f,.36f),new Vector2(.5f,.01f),new Vector2(.035f,.36f),new Vector2(.01f,.84f)};var size=new Vector2(420,460);
        patchPicture=Page("Unit patch",420,460,PatchGreen,r=>
        {
            for(int i=0;i<6;i++){Vector2 In(Vector2 q)=>new Vector2(.5f,.5f)+(q-new Vector2(.5f,.5f))*.885f;Stroke(r,size,In(shield[i]),In(shield[(i+1)%6]),7,PatchGold);}
            // The tower as it was scratched into the wall on LARYNX: a crown, a tapering body and a foot.
            var line=new[]{(.37f,.62f,.37f,.77f),(.37f,.77f,.43f,.77f),(.43f,.77f,.43f,.71f),(.43f,.71f,.57f,.71f),(.57f,.71f,.57f,.77f),(.57f,.77f,.63f,.77f),(.63f,.77f,.63f,.62f),(.63f,.62f,.37f,.62f),(.41f,.62f,.375f,.36f),(.59f,.62f,.625f,.36f),(.345f,.345f,.655f,.345f)};foreach(var (a,b,c,d) in line)Stroke(r,size,new Vector2(a,b),new Vector2(c,d),15,PatchPale);Line(r,"UNIT 4",new Vector2(.2f,.215f),new Vector2(.8f,.31f),42,PatchPale,TextAlignmentOptions.Center);
        },(x,y,c)=>{if(!Inside(new Vector2(x,y),shield))c.a=0;return c;});
        dutyPicture=Page("Duty sheet",600,710,PaperC,r=>
        {
            var z=new Vector2(600,710);Line(r,"FIELD UNIT 4",new Vector2(.06f,.89f),new Vector2(.9f,.965f),46,InkC);Line(r,"DUTY SHEET",new Vector2(.06f,.845f),new Vector2(.9f,.895f),27,SoftInk);Card(r,"Rule",new Vector2(.06f,.832f),new Vector2(.94f,.835f),SoftInk);
            for(int i=0;i<6;i++){float y=.745f-i*.092f;Line(r,"BED "+(i+1),new Vector2(.06f,y),new Vector2(.26f,y+.06f),31,InkC);Card(r,"Blacked out",new Vector2(.265f,y+.004f),new Vector2(.58f,y+.056f),new Color(.085f,.075f,.08f));for(int k=0;k<6;k++){float x=.635f+k*.046f;Stroke(r,z,new Vector2(x,y+.03f),new Vector2(x+.012f,y+.012f),4,InkC);Stroke(r,z,new Vector2(x+.012f,y+.012f),new Vector2(x+.034f,y+.05f),4,InkC);}}
            Line(r,"LAST ENTRY",new Vector2(.06f,.135f),new Vector2(.6f,.185f),26,SoftInk);Line(r,"14 SEPT  21:00",new Vector2(.06f,.045f),new Vector2(.95f,.135f),48,InkC);
        },(x,y,c)=>Aged(x,y,c,4));
        orderPicture=Page("Burned order",640,680,PaperC,r=>
        {
            Line(r,"CLEARANCE ORDER",new Vector2(.055f,.905f),new Vector2(.95f,.975f),46,InkC);Card(r,"Rule",new Vector2(.055f,.888f),new Vector2(.945f,.891f),SoftInk);float y=.835f;foreach(var (a,b,c) in new[]{("DATE","15 SEPT",InkC),("SITE","Fuel plant",InkC),("STEP 1","MOVE ALL SIX",InkC),("STEP 2","BURN THE RECORDS",InkC),("REPORT AS","NO TEAM PRESENT",RedInk)}){Line(r,a,new Vector2(.055f,y),new Vector2(.6f,y+.042f),22,SoftInk);Line(r,b,new Vector2(.055f,y-.066f),new Vector2(.95f,y+.004f),a=="DATE"?46:38,c);y-=.118f;}Line(r,"MOVE TO: LAR",new Vector2(.055f,.165f),new Vector2(.95f,.235f),38,InkC);
        },(x,y,c)=>{float n(float q)=>Mathf.PerlinNoise(q*5+3,.4f)*.6f+Mathf.PerlinNoise(q*17+9,2.4f)*.28f+Mathf.PerlinNoise(q*46,7)*.12f;float edge=.02f+.07f*n(x)+Mathf.SmoothStep(0,.15f,Mathf.InverseLerp(.48f,1,x));c=Aged(x,y,c,9);float d=y-edge;if(d<0){c.a=0;return c;}float b=Mathf.Clamp01(1-d/.055f);c=Color.Lerp(c,new Color(.36f,.22f,.12f),Mathf.Pow(b,.8f));c=Color.Lerp(c,new Color(.06f,.03f,.02f),Mathf.Clamp01(1-d/.018f));c.a=1;return c;});
        reportPicture=Page("Incident report",620,660,new Color(.905f,.89f,.846f),r=>
        {
            var z=new Vector2(620,660);Line(r,"INCIDENT REPORT",new Vector2(.055f,.9f),new Vector2(.95f,.97f),44,InkC);Card(r,"Rule",new Vector2(.055f,.882f),new Vector2(.945f,.885f),SoftInk);float y=.83f;foreach(var (a,b) in new[]{("2 SEPT","Six people arrive"),("14 SEPT","Six people sleep here"),("15 SEPT","Six moved. Records burned")}){Line(r,a,new Vector2(.055f,y),new Vector2(.6f,y+.046f),25,SoftInk);Line(r,b,new Vector2(.055f,y-.072f),new Vector2(.97f,y+.004f),37,InkC);y-=.132f;}
            foreach(var (a,b) in new[]{(new Vector2(.035f,.42f),new Vector2(.965f,.42f)),(new Vector2(.965f,.42f),new Vector2(.965f,.035f)),(new Vector2(.965f,.035f),new Vector2(.035f,.035f)),(new Vector2(.035f,.035f),new Vector2(.035f,.42f))})Stroke(r,z,a,b,6,RedInk);Line(r,"NEXT SITE TO CLEAR",new Vector2(.065f,.35f),new Vector2(.9f,.40f),24,SoftInk);Line(r,"VEILED SURGE",new Vector2(.065f,.255f),new Vector2(.95f,.35f),50,RedInk);Line(r,"ORDERED BY",new Vector2(.065f,.165f),new Vector2(.9f,.215f),24,SoftInk);Line(r,"THE COMMANDER",new Vector2(.065f,.065f),new Vector2(.95f,.165f),47,InkC);
        },(x,y,c)=>Aged(x,y,c,12));
        photoPicture=PhotoCard("Photograph","rook","taji");photoNoRook=PhotoCard("Photograph without Rook",null,"taji");photoNoTaji=PhotoCard("Photograph without Taji","rook",null);
    }
    static Texture2D PhotoCard(string name,string second,string third)
    {
        var shot=Group6(name+" / picture",second,third);return Page(name,1000,604,new Color(.925f,.898f,.82f),r=>
        {
            Picture(r,"Picture",shot,new Vector2(.037f,.26f),new Vector2(.963f,.94f));Line(r,"FIELD UNIT 4",new Vector2(.04f,.13f),new Vector2(.7f,.235f),54,new Color(.24f,.20f,.17f));Line(r,"2 SEPT",new Vector2(.04f,.035f),new Vector2(.5f,.135f),48,new Color(.30f,.26f,.22f));Picture(r,"Patch",patchPicture,new Vector2(.835f,.035f),new Vector2(.94f,.235f));
        },(x,y,c)=>c);
    }
    // Six people before the hangar. Two can be recognised; the other four faces are burned away.
    static Texture2D Group6(string name,string second,string third)
    {
        var set=Group("Photograph set",null);var graphs=new List<PlayableGraph>();var heads=new List<Vector3>();var hidden=crew.Where(g=>g.gameObject.activeSelf).ToArray();foreach(var g in hidden)g.gameObject.SetActive(false);var clip=AssetDatabase.LoadAllAssetsAtPath(Stand).OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview__"));
        for(int i=0;i<6;i++)
        {
            var at=new Vector3(152.6f+i*2.1f,0,72.6f+(i%2)*.5f);string who=i==1?second:i==2?third:null;var a=who!=null?Actor(who,set,at,180+(i-2.5f)*-4):Soldier(i==1?4:i==2?5:i,set,at,180+(i-2.5f)*-4);foreach(var q in a.GetComponentsInChildren<Transform>().Where(q=>q.name=="Rifle").ToArray())Object.DestroyImmediate(q.gameObject);
            var graph=PlayableGraph.Create("Photograph");graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);var play=UnityEngine.Animations.AnimationClipPlayable.Create(graph,clip);UnityEngine.Animations.AnimationPlayableOutput.Create(graph,"Pose",a).SetSourcePlayable(play);play.SetTime(.3+i*.4);graph.Evaluate();graphs.Add(graph);heads.Add(a.GetBoneTransform(HumanBodyBones.Head).position+Vector3.up*.12f);
        }
        var day=new GameObject("Photograph light").AddComponent<Light>();day.type=LightType.Directional;day.intensity=1.5f;day.transform.rotation=Quaternion.Euler(28,18,0);var sky=RenderSettings.ambientSkyColor;var mid=RenderSettings.ambientEquatorColor;RenderSettings.ambientSkyColor=new Color(.6f,.6f,.6f);RenderSettings.ambientEquatorColor=new Color(.5f,.5f,.5f);bool fog=RenderSettings.fog;RenderSettings.fog=false;
        var eye=new Vector3(157.8f,2.5f,61.8f);var look=new Vector3(157.8f,2.15f,72.8f);const float fov=33;Capture("photo-raw",eye,look,false,0,fov);var cam=new GameObject("Measure").AddComponent<Camera>();cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(look-eye));cam.fieldOfView=fov;cam.aspect=16/9f;var view=heads.Select(h=>(Vector2)cam.WorldToViewportPoint(h)).ToArray();Object.DestroyImmediate(cam.gameObject);
        RenderSettings.ambientSkyColor=sky;RenderSettings.ambientEquatorColor=mid;RenderSettings.fog=fog;foreach(var g in graphs)g.Destroy();Object.DestroyImmediate(day.gameObject);Object.DestroyImmediate(set.gameObject);foreach(var g in hidden)g.gameObject.SetActive(true);
        var raw=new Texture2D(2,2);raw.LoadImage(File.ReadAllBytes(Evidence+"/photo-raw.png"));const int w=930,h=412;float strip=h/(w*9/16f),low=.5f-strip*.5f+.02f;var o=new Texture2D(w,h,TextureFormat.RGB24,false);var tone=new float[w*h];for(int y=0;y<h;y++)for(int x=0;x<w;x++)tone[y*w+x]=raw.GetPixelBilinear((x+.5f)/w,low+(y+.5f)/h*strip).grayscale;var order=tone.OrderBy(t=>t).ToArray();float dark=order[w*h/60],light=order[w*h*59/60];
        for(int y=0;y<h;y++)for(int x=0;x<w;x++)
        {
            float t=Mathf.Clamp01((tone[y*w+x]-dark)/(light-dark));t=Mathf.Pow(t,.85f);var c=Color.Lerp(new Color(.13f,.09f,.06f),new Color(.93f,.83f,.66f),t);foreach(int i in new[]{0,3,4,5}){var d=new Vector2((x+.5f)/w-view[i].x,((y+.5f)/h*strip+low-view[i].y)*9/16f);float a=Mathf.Atan2(d.y,d.x),r=d.magnitude/(.052f*(1+.10f*Mathf.Sin(a*3+i)+.07f*Mathf.Sin(a*7+i*2)));if(r<1.75f)c=Color.Lerp(new Color(.24f,.13f,.07f),c,Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.05f,1.75f,r)));if(r<1.06f)c=Color.Lerp(new Color(.045f,.03f,.025f),new Color(.24f,.13f,.07f),Mathf.InverseLerp(.94f,1.06f,r));}
            o.SetPixel(x,y,c);
        }
        Object.DestroyImmediate(raw);return Store(name.Replace(" / "," "),o);
    }
}
