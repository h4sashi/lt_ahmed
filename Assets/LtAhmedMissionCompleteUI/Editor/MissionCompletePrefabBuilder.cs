using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using LtAhmed.MissionCompleteUI;
namespace LtAhmed.MissionCompleteUI.Editor {
 public static class MissionCompletePrefabBuilder {
  const string Root="Assets/LtAhmedMissionCompleteUI/";
  static Color C(string s){ColorUtility.TryParseHtmlString(s,out var c);return c;}
  static Sprite S(string n)=>AssetDatabase.LoadAssetAtPath<Sprite>(Root+"Sprites/"+n+".png");
  static TMP_FontAsset Font(string n){
   string path=Root+"Fonts/"+n+" SDF.asset"; var asset=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path); if(asset)return asset;
   foreach(string shared in new[]{"Assets/LtAhmedTakedownsUI/Resources/", "Assets/LtAhmedPauseUI/Generated/"}) {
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
  static Button Action(Transform p,string name,string label,string icon,float y,float h,bool primary,TMP_FontAsset f,TMP_FontAsset italic){
   var r=Rect(p,name,125,y,805,h);var im=Img(r,S(primary?"button_primary":"button_secondary"),Color.white,true,Image.Type.Sliced);
   var b=r.gameObject.AddComponent<Button>();b.targetGraphic=im;b.transition=Selectable.Transition.SpriteSwap;
   b.spriteState=new SpriteState{highlightedSprite=im.sprite,selectedSprite=im.sprite,pressedSprite=S(primary?"button_primary_pressed":"button_secondary_pressed"),disabledSprite=S("button_disabled")};
   var tint=C(primary?"#161512":"#F5F0E4");Img(Rect(r,"Icon",65,(h-52)/2,52,52),S(icon),tint).preserveAspect=true;
   Img(Rect(r,"Divider",155,18,3,h-36),S("white_pixel"),tint);
   Text(r,"Label",label,195,primary?7:0,530,primary?57:h,43,f,tint);
   if(primary)Text(r,"Subtitle","PROCEED TO NEXT MISSION",195,65,530,38,30,italic,tint);
   Img(Rect(r,"Chevron",733,(h-36)/2,28,36),S("icon_chevron_right"),tint).preserveAspect=true;return b;
  }
  static TMP_Text Stat(Transform p,string label,string icon,float x,TMP_FontAsset f,TMP_FontAsset italic,Color ivory){
   var r=Rect(p,label,x,472,280,120);Img(r,S("button_secondary"),Color.white,false,Image.Type.Sliced);
   Img(Rect(r,"Icon",37,30,55,55),S(icon),ivory).preserveAspect=true;Text(r,"Label",label,123,8,145,36,25,italic,ivory);
   return Text(r,"Value","—",123,43,145,65,54,f,ivory);
  }
  [MenuItem("Tools/Lt. Ahmed/Build Mission Complete Prefab")]
  public static void Build()=>BuildPrefab();
  public static GameObject BuildPrefab(){
   var title=Font("ExtraBoldItalic");var italic=Font("MediumItalic");var body=Font("Medium");
   var go=new GameObject("MissionCompleteCanvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
   try{
    var cv=go.GetComponent<Canvas>();cv.renderMode=RenderMode.ScreenSpaceOverlay;cv.sortingOrder=300;
    var scaler=go.GetComponent<CanvasScaler>();UICanvasScaling.Configure(scaler);
    var ctl=go.AddComponent<MissionCompleteController>();var overlay=Stretch(go.transform,"Overlay");ctl.overlay=overlay.gameObject.AddComponent<CanvasGroup>();ctl.overlay.alpha=0;ctl.overlay.interactable=false;ctl.overlay.blocksRaycasts=false;
    Img(Stretch(overlay,"Dimmer"),null,new Color(0,0,0,.38f),true);ctl.safeArea=Stretch(overlay,"SafeArea");
    var stage=Rect(ctl.safeArea,"Stage",0,0,1920,1080);stage.anchorMin=stage.anchorMax=stage.pivot=new Vector2(.5f,.5f);stage.anchoredPosition=Vector2.zero;stage.gameObject.AddComponent<MissionCompleteLayout>();
    var ivory=C("#F5F0E4");var gold=C("#FFD21A");var green=C("#63D52F");
    Text(stage,"Title","MISSION COMPLETE",152,188,820,110,94,title,ivory);Img(Rect(stage,"Underline",152,309,392,12),S("accent_underline"),gold);
    var success=Rect(stage,"Success",132,358,780,80);Img(success,S("success_plate"),Color.white);Img(Rect(success,"Check",49,20,42,42),S("icon_check"),green);Text(success,"Message","Objective completed. Operation successful.",122,4,640,72,36,italic,ivory);
    ctl.eliminations=Stat(stage,"ELIMINATIONS","icon_target",123,title,italic,ivory);ctl.detections=Stat(stage,"DETECTIONS","icon_eye_off",411,title,italic,ivory);ctl.elapsed=Stat(stage,"TIME","icon_timer",699,title,italic,ivory);
    ctl.next=Action(stage,"Next","CONTINUE","icon_arrow",630,114,true,title,italic);ctl.missionSelect=Action(stage,"MissionSelect","MISSION SELECT","icon_list",760,90,false,title,italic);ctl.mainMenu=Action(stage,"MainMenu","MAIN MENU","icon_exit",864,90,false,title,italic);
    var nav=ctl.next.navigation;nav.mode=Navigation.Mode.Explicit;nav.selectOnDown=ctl.missionSelect;ctl.next.navigation=nav;nav=ctl.missionSelect.navigation;nav.mode=Navigation.Mode.Explicit;nav.selectOnUp=ctl.next;nav.selectOnDown=ctl.mainMenu;ctl.missionSelect.navigation=nav;nav=ctl.mainMenu.navigation;nav.mode=Navigation.Mode.Explicit;nav.selectOnUp=ctl.missionSelect;ctl.mainMenu.navigation=nav;
    ctl.status=Text(stage,"Status","",150,966,830,60,28,body,ivory);
    var panel=Rect(stage,"MissionCard",1082,177,715,774);Img(panel,S("mission_panel"),Color.white,false,Image.Type.Sliced);
    ctl.thumbnail=Img(Rect(panel,"Thumbnail",12,12,691,273),AssetDatabase.LoadAssetAtPath<Sprite>(Root+"ReferenceArt/mission_thumbnail.png"),Color.white);ctl.thumbnail.preserveAspect=true;
    Text(panel,"Eyebrow","MISSION",52,283,600,42,33,italic,ivory);ctl.missionName=Text(panel,"MissionName","PAPER TRAIL PROTOCOL",52,324,610,58,47,title,ivory);Img(Rect(panel,"Accent",52,389,190,10),S("accent_underline"),gold);
    Text(panel,"ObjectiveLabel","OBJECTIVE",52,416,600,40,32,italic,ivory);Img(Rect(panel,"Diamond",52,468,20,20),S("icon_diamond"),gold);ctl.objective=Text(panel,"Objective","Infiltrate the office and retrieve the documents.",90,456,375,83,31,body,ivory);Text(panel,"Completed","COMPLETED",478,456,195,48,26,italic,green);
    Img(Rect(panel,"Divider",52,550,610,2),S("divider_horizontal"),C("#8D877B"));ctl.rewardStatus=Text(panel,"RewardStatus","REWARDS",52,565,610,42,32,italic,ivory);
    var rewards=Rect(panel,"Rewards",42,615,630,128);Img(rewards,S("mission_panel"),Color.white,false,Image.Type.Sliced);
    Img(Rect(rewards,"CoinIcon",25,22,105,87),S("coins_stack"),Color.white).preserveAspect=true;ctl.coins=Text(rewards,"Coins","—",150,5,150,75,51,title,ivory);Text(rewards,"CoinsLabel","COINS",150,80,150,40,30,italic,ivory);
    Img(Rect(rewards,"Divider",315,22,2,90),S("white_pixel"),C("#8D877B"));Img(Rect(rewards,"XpIcon",350,28,75,75),S("icon_xp"),gold);ctl.xp=Text(rewards,"XP","—",448,5,165,75,51,title,ivory);Text(rewards,"XPLabel","XP",448,80,150,40,30,italic,ivory);
    Directory.CreateDirectory(Root+"Resources");string path=Root+"Resources/LtAhmedMissionComplete.prefab";var prefab=PrefabUtility.SaveAsPrefabAsset(go,path);AssetDatabase.SaveAssets();Selection.activeObject=prefab;Debug.Log("Mission Complete prefab created: "+path);return prefab;
   }finally{Object.DestroyImmediate(go);}
  }
 }
}
