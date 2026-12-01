using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using LtAhmed.MissionFailedUI;
namespace LtAhmed.MissionFailedUI.Editor {
 public static class MissionFailedPrefabBuilder {
  const string Root="Assets/LtAhmedMissionFailedUI/";
  static Color C(string s){ColorUtility.TryParseHtmlString(s,out var c);return c;}
  static Sprite S(string n)=>AssetDatabase.LoadAssetAtPath<Sprite>(Root+"Sprites/"+n+".png");
  static TMP_FontAsset Font(string n){
   string path=Root+"Fonts/"+n+" SDF.asset"; var asset=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path); if(asset)return asset;
   foreach(string shared in new[]{"Assets/LtAhmedTakedownsUI/Resources/", "Assets/LtAhmedPauseUI/Generated/", "Assets/Sprites/All New/Desktop Fonts/TMP/"}) {
    asset=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(shared+"BarlowCondensed-"+n+" SDF.asset"); if(asset)return asset;
   }
   var source=AssetDatabase.LoadAssetAtPath<Font>(Root+"Fonts/BarlowCondensed-"+n+".ttf");
   if(!source)source=AssetDatabase.LoadAssetAtPath<Font>("Assets/LtAhmedBundlesShowcaseUI/Fonts/BarlowCondensed-"+n+".ttf");
   if(!source)throw new System.InvalidOperationException("Missing Barlow Condensed "+n+". Import original Bundles fonts or copy your existing TTF into "+Root+"Fonts/.");
   asset=TMP_FontAsset.CreateFontAsset(source); asset.name=n+" SDF"; AssetDatabase.CreateAsset(asset,path);
   if(asset.material&&!AssetDatabase.Contains(asset.material))AssetDatabase.AddObjectToAsset(asset.material,asset);
   foreach(var t in asset.atlasTextures)if(t&&!AssetDatabase.Contains(t))AssetDatabase.AddObjectToAsset(t,asset);
   EditorUtility.SetDirty(asset); return asset;
  }
  static RectTransform Rect(Transform p,string n,float x,float y,float w,float h){
   var r=new GameObject(n,typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(p,false);
   r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);return r;
  }
  static RectTransform Stretch(Transform p,string n){var r=Rect(p,n,0,0,0,0);r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;return r;}
  static Image Img(RectTransform r,Sprite s,Color c,bool ray=false,Image.Type type=Image.Type.Simple){var i=r.gameObject.AddComponent<Image>();i.sprite=s;i.color=c;i.raycastTarget=ray;i.type=type;return i;}
  static TMP_Text Text(Transform p,string n,string value,float x,float y,float w,float h,float size,TMP_FontAsset font,Color c){
   var t=Rect(p,n,x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();t.font=font;t.text=value;t.fontSize=size;t.color=c;t.raycastTarget=false;t.alignment=TextAlignmentOptions.MidlineLeft;t.enableAutoSizing=true;t.fontSizeMin=size*.65f;t.fontSizeMax=size;t.overflowMode=TextOverflowModes.Ellipsis;return t;
  }
  static Button Action(Transform p,string n,string label,float y,bool primary,TMP_FontAsset f){
   var r=Rect(p,n,140,y,660,88);var im=Img(r,S(primary?"button_primary":"button_secondary"),Color.white,true,Image.Type.Sliced);
   var b=r.gameObject.AddComponent<Button>();b.targetGraphic=im;b.transition=Selectable.Transition.SpriteSwap;
   b.spriteState=new SpriteState{highlightedSprite=im.sprite,selectedSprite=im.sprite,pressedSprite=S(primary?"button_primary_pressed":"button_secondary_pressed"),disabledSprite=S("button_disabled")};
   var tint=C(primary?"#161512":"#F5F0E4");Img(Rect(r,"Icon",62,20,48,48),S(primary?"icon_rotate":"icon_exit"),tint).preserveAspect=true;
   Img(Rect(r,"Divider",142,19,3,50),S("white_pixel"),tint);Text(r,"Label",label,175,0,395,88,43,f,tint);
   Img(Rect(r,"Chevron",588,28,26,32),S("icon_chevron_right"),tint).preserveAspect=true;return b;
  }
  [MenuItem("Tools/Lt. Ahmed/Build Mission Failed Prefab")]
  public static void Build()=>BuildPrefab();
  public static GameObject BuildPrefab(){
   var title=Font("ExtraBoldItalic");var italic=Font("MediumItalic");var body=Font("Medium");
   var go=new GameObject("MissionFailedCanvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
   try {
    var cv=go.GetComponent<Canvas>();cv.renderMode=RenderMode.ScreenSpaceOverlay;cv.sortingOrder=300;
    var scaler=go.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
    var ctl=go.AddComponent<MissionFailedController>();var overlay=Stretch(go.transform,"Overlay");ctl.overlay=overlay.gameObject.AddComponent<CanvasGroup>();
    ctl.overlay.alpha=0;ctl.overlay.interactable=false;ctl.overlay.blocksRaycasts=false;
    Img(Stretch(overlay,"Dimmer"),null,new Color(0,0,0,.38f),true);
    ctl.safeArea=Stretch(overlay,"SafeArea");var fitRoot=Stretch(ctl.safeArea,"FitRoot"); var stage=Rect(fitRoot,"Stage",0,0,1920,1080); stage.anchorMin=stage.anchorMax=new Vector2(.5f,.5f);stage.pivot=new Vector2(.5f,.5f);stage.anchoredPosition=Vector2.zero;
    var fit=fitRoot.gameObject.AddComponent<AspectRatioFitter>();fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;fit.aspectRatio=1920f/1080f;
    // Reference coordinates are 1920x1080. Scale stage contents via normalized anchors below.
    var ivory=C("#F5F0E4");var gold=C("#FFD21A");
    Text(stage,"Title","MISSION FAILED",148,244,820,126,100,title,ivory);
    Img(Rect(stage,"Underline",145,378,320,12),S("accent_underline"),gold);
    var warning=Rect(stage,"Warning",130,429,810,76);Img(warning,S("warning_plate"),Color.white);
    Img(Rect(warning,"Icon",36,16,44,44),S("icon_warning"),Color.white);
    ctl.reason=Text(warning,"Reason","Operation compromised. Objective was not completed.",112,4,660,68,32,italic,ivory);
    ctl.retry=Action(stage,"Retry","RETRY MISSION",576,true,title);ctl.mainMenu=Action(stage,"MainMenu","MAIN MENU",688,false,title);
    var nav=ctl.retry.navigation;nav.mode=Navigation.Mode.Explicit;nav.selectOnDown=ctl.mainMenu;ctl.retry.navigation=nav;
    nav=ctl.mainMenu.navigation;nav.mode=Navigation.Mode.Explicit;nav.selectOnUp=ctl.retry;ctl.mainMenu.navigation=nav;
    ctl.status=Text(stage,"Status","",145,790,700,55,30,body,ivory);
    var panel=Rect(stage,"MissionCard",1224,276,608,600);Img(panel,S("mission_panel"),Color.white,false,Image.Type.Sliced);
    ctl.thumbnail=Img(Rect(panel,"Thumbnail",12,12,584,247),AssetDatabase.LoadAssetAtPath<Sprite>(Root+"ReferenceArt/mission_thumbnail.png"),Color.white);ctl.thumbnail.preserveAspect=true;
    Text(panel,"Eyebrow","CURRENT MISSION",38,265,532,40,30,italic,ivory);
    ctl.missionName=Text(panel,"MissionName","PAPER TRAIL PROTOCOL",38,305,532,55,43,title,ivory);
    Img(Rect(panel,"Accent",38,367,240,8),S("accent_underline"),gold);
    Img(Rect(panel,"ReportDivider",38,390,532,2),S("divider_horizontal"),C("#8D877B"));
    Text(panel,"ReportTitle","FAILURE REPORT",38,400,532,40,30,italic,ivory);
    ctl.reportLines=new TMP_Text[3];for(int i=0;i<3;i++){var row=Rect(panel,"ReportRow"+i,38,444+i*42,532,40);Img(Rect(row,"Diamond",0,8,18,18),S("icon_diamond"),Color.white);ctl.reportLines[i]=Text(row,"Text","",32,0,500,40,28,body,ivory);}
    // Normalize direct stage children to fit its aspect-correct size. Nested children retain reference size via a scale driver.
    stage.gameObject.AddComponent<MissionFailedLayout>().referenceSize=new Vector2(1920,1080);
    Directory.CreateDirectory(Root+"Prefabs");AssetDatabase.Refresh();
    string path=Root+"Prefabs/MissionFailedCanvas.prefab";
    if(File.Exists(path))path=AssetDatabase.GenerateUniqueAssetPath(path);
    var prefab=PrefabUtility.SaveAsPrefabAsset(go,path);AssetDatabase.SaveAssets();Selection.activeObject=prefab;Debug.Log("Mission Failed prefab created: "+path);return prefab;
   } finally {Object.DestroyImmediate(go);}
  }
 }
}
