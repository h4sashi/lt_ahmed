using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using LtAhmed.MissionSelectUI;
namespace LtAhmed.MissionSelectUI.Editor {
 public static class MissionSelectPrefabBuilder {
  const string Root="Assets/LtAhmedMissionSelectUI/";
  static Color C(string s){ColorUtility.TryParseHtmlString(s,out var c);return c;}
  static Sprite S(string n)=>AssetDatabase.LoadAssetAtPath<Sprite>(Root+"Sprites/"+n+".png");
  static TMP_FontAsset Font(string n){string path=Root+"Fonts/"+n+" SDF.asset";var a=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);if(a)return a;
   foreach(string shared in new[]{"Assets/LtAhmedTakedownsUI/Resources/", "Assets/LtAhmedPauseUI/Generated/"}){a=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(shared+"BarlowCondensed-"+n+" SDF.asset");if(a)return a;}
   var f=AssetDatabase.LoadAssetAtPath<Font>("Assets/LtAhmedBundlesShowcaseUI/Fonts/BarlowCondensed-"+n+".ttf");if(!f)f=AssetDatabase.LoadAssetAtPath<Font>(Root+"Fonts/BarlowCondensed-"+n+".ttf");if(!f)throw new System.InvalidOperationException("Missing existing Barlow Condensed "+n);a=TMP_FontAsset.CreateFontAsset(f);a.name=n+" SDF";AssetDatabase.CreateAsset(a,path);if(a.material&&!AssetDatabase.Contains(a.material))AssetDatabase.AddObjectToAsset(a.material,a);foreach(var t in a.atlasTextures)if(t&&!AssetDatabase.Contains(t))AssetDatabase.AddObjectToAsset(t,a);EditorUtility.SetDirty(a);return a;}
  static RectTransform R(Transform p,string n,float x,float y,float w,float h){var r=new GameObject(n,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(p,false);r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);return r;}
  static RectTransform Fill(Transform p,string n){var r=R(p,n,0,0,0,0);r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;return r;}
  static Image I(RectTransform r,Sprite s,Color c,bool ray=false){var i=r.gameObject.AddComponent<Image>();i.sprite=s;i.color=c;i.raycastTarget=ray;return i;}
  static TMP_Text T(Transform p,string n,string value,float x,float y,float w,float h,float size,TMP_FontAsset f,Color c){var t=R(p,n,x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();t.font=f;t.text=value;t.color=c;t.fontSize=size;t.enableAutoSizing=true;t.fontSizeMin=size*.72f;t.fontSizeMax=size;t.overflowMode=TextOverflowModes.Ellipsis;t.alignment=TextAlignmentOptions.MidlineLeft;t.raycastTarget=false;return t;}
  static Button B(Image i){var b=i.gameObject.AddComponent<Button>();b.targetGraphic=i;var nav=b.navigation;nav.mode=Navigation.Mode.None;b.navigation=nav;return b;}
  [MenuItem("Tools/Lt. Ahmed/Build Mission Select Prefab")]
  public static void Build()=>BuildPrefab();
  public static GameObject BuildPrefab(){var title=Font("ExtraBoldItalic");var body=Font("MediumItalic");var white=C("#F5F0E4");var gold=C("#FFD21A");var dark=C("#161512");var go=new GameObject("MissionSelectCanvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));go.SetActive(false);
   try{var cv=go.GetComponent<Canvas>();cv.renderMode=RenderMode.ScreenSpaceOverlay;cv.sortingOrder=200;var sc=go.GetComponent<CanvasScaler>();UICanvasScaling.Configure(sc);
    var ctl=go.AddComponent<MissionSelectController>();ctl.background=I(Fill(go.transform,"OptionalBackground"),null,Color.clear);I(Fill(go.transform,"Dimmer"),null,new Color(0,0,0,.48f),true);var safe=Fill(go.transform,"SafeArea");var stage=R(safe,"Stage",0,0,1920,1080);stage.anchorMin=stage.anchorMax=stage.pivot=new Vector2(.5f,.5f);stage.anchoredPosition=Vector2.zero;var fit=stage.gameObject.AddComponent<MissionSelectSafeFrame>();fit.safe=safe;
    ctl.back=B(I(R(stage,"Back",72,85,84,84),S("icon_back"),white,true));T(stage,"Heading","MISSION SELECT",215,75,1000,94,82,title,white);I(R(stage,"Underline",215,176,157,10),S("accent_underline"),gold);
    var wallet=R(stage,"Wallet",1580,84,270,82);I(wallet,null,new Color(.08f,.08f,.08f,.86f));I(R(wallet,"Coins",12,12,72,58),S("coins_stack"),Color.white).preserveAspect=true;ctl.balance=T(wallet,"Balance","—",95,0,165,82,48,title,white);
    var scrollR=R(stage,"Carousel",0,258,1920,655);ctl.scroll=scrollR.gameObject.AddComponent<MissionSwipeScroll>();ctl.scroll.horizontal=true;ctl.scroll.vertical=false;ctl.scroll.inertia=false;ctl.scroll.movementType=ScrollRect.MovementType.Clamped;ctl.scroll.scrollSensitivity=90;
    ctl.viewport=Fill(scrollR,"Viewport");I(ctl.viewport,null,new Color(1,1,1,0),true);ctl.viewport.gameObject.AddComponent<RectMask2D>();ctl.content=Fill(ctl.viewport,"Content");ctl.content.anchorMin=new Vector2(0,0);ctl.content.anchorMax=new Vector2(0,1);ctl.content.pivot=new Vector2(0,.5f);ctl.content.anchoredPosition=Vector2.zero;ctl.content.sizeDelta=new Vector2(1920,0);ctl.scroll.viewport=ctl.viewport;ctl.scroll.content=ctl.content;
    var card=R(ctl.content,"CardTemplate",0,0,640,520);card.anchorMin=card.anchorMax=new Vector2(0,.5f);card.pivot=new Vector2(.5f,.5f);card.anchoredPosition=Vector2.zero;var view=card.gameObject.AddComponent<MissionCardView>();ctl.cardTemplate=view;view.normal=S("card_normal");view.selected=S("card_selected");view.locked=S("card_locked");
    var mask=Fill(card,"Shape");var maskImage=I(mask,S("card_mask"),Color.white,true);mask.gameObject.AddComponent<Mask>().showMaskGraphic=false;view.select=B(maskImage);I(Fill(mask,"Base"),null,dark);view.art=I(R(mask,"MissionArt",0,0,640,340),null,Color.white);view.art.preserveAspect=false;I(R(mask,"Gradient",0,175,640,345),S("gradient"),Color.white);
    view.number=T(mask,"Number","",91,23,135,67,61,title,white);view.title=T(mask,"Title","",73,293,505,59,43,title,white);view.objective=T(mask,"Objective","",68,352,486,78,30,body,white);view.state=T(mask,"State","",335,447,220,54,30,title,gold);
    view.lockIcon=I(R(mask,"Lock",278,125,84,84),S("icon_lock"),white);var a=R(mask,"Deploy",57,441,255,61);var ai=I(a,S("button_primary"),Color.white,true);view.deploy=B(ai);view.deploy.transition=Selectable.Transition.SpriteSwap;view.deploy.spriteState=new SpriteState{pressedSprite=S("button_primary_pressed"),disabledSprite=S("button_disabled"),highlightedSprite=ai.sprite,selectedSprite=ai.sprite};I(R(a,"Play",30,13,34,34),S("icon_play"),dark);view.actionLabel=T(a,"Label","DEPLOY",80,0,154,61,36,title,dark);view.border=I(Fill(card,"Border"),view.normal,Color.white);card.gameObject.SetActive(false);
    ctl.message=T(stage,"Message","",250,950,1420,70,33,body,white);ctl.message.alignment=TextAlignmentOptions.Center;
    go.AddComponent<MissionSelectScreen>();go.SetActive(true);
    Directory.CreateDirectory(Root+"Resources");AssetDatabase.Refresh();string path=Root+"Resources/LtAhmedMissionSelect.prefab";var prefab=PrefabUtility.SaveAsPrefabAsset(go,path);AssetDatabase.SaveAssets();Debug.Log("Mission Select prefab: "+path);return prefab;
   }finally{Object.DestroyImmediate(go);}
  }
 }
}
