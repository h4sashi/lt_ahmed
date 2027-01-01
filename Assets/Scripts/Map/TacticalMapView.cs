using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DefaultExecutionOrder(200), DisallowMultipleComponent]
public sealed class TacticalMapView : MonoBehaviour
{
    static readonly HashSet<TacticalMapView> views = new HashSet<TacticalMapView>();
    static int lastDismissFrame = -1;
    public bool IsOpen { get; private set; }
    public Button MapButton { get; private set; }
    public Button CloseButton { get; private set; }
    public TacticalMapGraphic MapGraphic { get; private set; }
    public int AreaCount => entries.Count;
    public string SelectedDetails => details != null ? details.text : "";
    public Canvas MapCanvas { get; private set; }
    MinimapFollow follow;
    GameManager manager;
    RawImage source;
    PauseScript[] pauses;
    PlayerScript actor;
    Canvas sourceCanvas;
    GameObject panel;
    TMP_FontAsset font;
    TMP_Text details;
    float previousScale;
    bool ready;
    Vector2 lastMapSize;
    readonly Vector3[] corners = new Vector3[4];
    readonly List<Entry> entries = new List<Entry>();
    sealed class HudState { public CanvasGroup group;public bool created;public float alpha;public bool raycasts; }
    readonly List<HudState> hiddenHud=new List<HudState>();
    readonly List<RectTransform> labels = new List<RectTransform>();
    sealed class Entry
    {
        public string title, details;
        public Vector3 position;
        public Vector2 size;
    }
    public static void Install(MinimapFollow owner)
    {
        if (owner.GetComponent<TacticalMapView>() != null) return;
        var view=owner.gameObject.AddComponent<TacticalMapView>();view.Initialize(owner);
    }
    public static bool BlocksPauseInput(Scene scene) => lastDismissFrame==Time.frameCount ||
        views.Any(v=>v!=null&&v.gameObject.scene==scene&&v.IsOpen);
    IEnumerable<T> SceneObjects<T>() where T:Component => gameObject.scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>(true));
    bool Paused => pauses!=null&&pauses.Any(p=>p!=null&&p.isPaused);
    bool HudVisible => source!=null&&source.gameObject.activeInHierarchy&&sourceCanvas!=null&&sourceCanvas.enabled;
    public bool CanOpen => ready&&HudVisible&&manager!=null&&!manager.MissionEnded&&!manager.CinematicBlocksGameplay&&!Paused&&Time.timeScale>0&&(actor==null||actor.CanAcceptGameplayInput);
    void Initialize(MinimapFollow owner)
    {
        follow=owner;manager=GameManager.ForScene(gameObject.scene);pauses=SceneObjects<PauseScript>().ToArray();actor=owner.player!=null?owner.player.GetComponentInParent<PlayerScript>():null;var camera=owner.GetComponent<Camera>();
        source=SceneObjects<RawImage>().Where(r=>camera!=null&&r.texture==camera.targetTexture)
            .OrderByDescending(r=>manager!=null&&manager.minimapCanvas!=null&&r.transform.IsChildOf(manager.minimapCanvas.transform))
            .ThenByDescending(r=>r.gameObject.activeInHierarchy).FirstOrDefault();
        if(source==null){Debug.LogWarning("Tactical map needs the existing minimap RawImage in "+gameObject.scene.name,this);enabled=false;return;}
        sourceCanvas=source.GetComponentInParent<Canvas>();
        font=SceneObjects<TMP_Text>().Select(t=>t.font).FirstOrDefault(f=>f!=null)??TMP_Settings.defaultFontAsset;
        var root=new GameObject("Tactical map / shared mission overlay",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        SceneManager.MoveGameObjectToScene(root,gameObject.scene);
        MapCanvas=root.GetComponent<Canvas>();MapCanvas.renderMode=RenderMode.ScreenSpaceOverlay;MapCanvas.sortingOrder=150;
        var scaler=root.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1280,720);scaler.matchWidthOrHeight=.5f;
        MapButton=Button("Expand minimap",root.transform,"",Open);MapButton.image.color=Color.clear;
        panel=Rect("Expanded map",root.transform,Vector2.zero,Vector2.one).gameObject;
        var shade=panel.AddComponent<Image>();shade.color=new Color(.015f,.025f,.035f,.42f);
        var card=Rect("Map panel",panel.transform,new Vector2(.055f,.055f),new Vector2(.945f,.945f));
        card.gameObject.AddComponent<Image>().color=new Color(.025f,.045f,.05f,.76f);
        Text("Map heading",card,"TACTICAL MAP",new Vector2(.025f,.91f),new Vector2(.7f,.985f),25);
        CloseButton=Button("Close map",card,"CLOSE",Close);var close=(RectTransform)CloseButton.transform;
        close.anchorMin=new Vector2(.86f,.915f);close.anchorMax=new Vector2(.975f,.985f);close.offsetMin=close.offsetMax=Vector2.zero;
        var mapRect=Rect("Facility floor plan",card,Vector2.zero,Vector2.one);mapRect.offsetMin=new Vector2(24,104);mapRect.offsetMax=new Vector2(-24,-68);
        MapGraphic=mapRect.gameObject.AddComponent<TacticalMapGraphic>();MapGraphic.raycastTarget=false;
        Text("North",card,"N",new Vector2(.75f,.92f),new Vector2(.83f,.98f),18);
        details=Text("Area and signage details",card,"",new Vector2(.025f,.045f),new Vector2(.975f,.135f),16);details.alignment=TextAlignmentOptions.TopLeft;
        Text("Map legend",card,"YOU: CYAN   •   ENEMIES: RED   •   WHAT THEY SEE: BLUE AREA   •   OBJECTIVES: AMBER   •   EXTRACTION ROUTE: GREEN",new Vector2(.025f,.005f),new Vector2(.975f,.04f),13);
        panel.SetActive(false);ready=true;views.Add(this);TacticalMapRendering.Configure(camera);UpdateLauncher();
    }
    void Update()
    {
        if(!ready)return;
        if(IsOpen&&(manager==null||manager.MissionEnded||manager.CinematicBlocksGameplay||!HudVisible||Paused)){Close();return;}
        if(Input.GetKeyDown(KeyCode.M)){if(IsOpen)Close();else Open();}
        else if(IsOpen&&Input.GetKeyDown(KeyCode.Escape))Close();
    }
    void LateUpdate()
    {
        if(!ready)return;UpdateLauncher();
        if(IsOpen&&lastMapSize!=MapGraphic.rectTransform.rect.size)PositionLabels();
    }
    void UpdateLauncher()
    {
        if(!ready||MapButton==null||MapCanvas==null)return;
        bool visible=HudVisible&&manager!=null&&!manager.MissionEnded&&!manager.CinematicBlocksGameplay&&!Paused&&!IsOpen;
        if(MapButton.gameObject.activeSelf!=visible)MapButton.gameObject.SetActive(visible);if(!visible)return;
        var raw=(RectTransform)source.transform;raw.GetWorldCorners(corners);
        var camera=sourceCanvas.renderMode==RenderMode.ScreenSpaceOverlay?null:sourceCanvas.worldCamera;
        var canvas=(RectTransform)MapCanvas.transform;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas,RectTransformUtility.WorldToScreenPoint(camera,corners[0]),null,out var a);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas,RectTransformUtility.WorldToScreenPoint(camera,corners[2]),null,out var b);
        var button=(RectTransform)MapButton.transform;button.anchorMin=button.anchorMax=button.pivot=new Vector2(.5f,.5f);if(button.anchoredPosition!=(a+b)*.5f)button.anchoredPosition=(a+b)*.5f;if(button.sizeDelta!=b-a)button.sizeDelta=b-a;
    }
    public void Open()
    {
        if(IsOpen||!CanOpen)return;
        Snapshot();HideHud();panel.SetActive(true);Canvas.ForceUpdateCanvases();BuildLabels();
        previousScale=Time.timeScale;Time.timeScale=0;IsOpen=true;UpdateLauncher();
        foreach(var stick in SceneObjects<PlayerJoystick>())stick.ResetInput();
    }
    public void Close()
    {
        if(!IsOpen)return;RestoreHud();IsOpen=false;lastDismissFrame=Time.frameCount;if(panel!=null)panel.SetActive(false);
        if(Time.timeScale==0&&manager!=null&&!manager.MissionEnded&&!Paused)Time.timeScale=previousScale;
        if(ready)UpdateLauncher();
    }
    void HideHud()
    {
        foreach(var canvas in SceneObjects<Canvas>().Where(c=>c.isRootCanvas&&c!=MapCanvas&&c.isActiveAndEnabled)){
            var group=canvas.GetComponent<CanvasGroup>();bool created=group==null;if(created)group=canvas.gameObject.AddComponent<CanvasGroup>();
            hiddenHud.Add(new HudState{group=group,created=created,alpha=group.alpha,raycasts=group.blocksRaycasts});group.alpha=0;group.blocksRaycasts=false;
        }
    }
    void RestoreHud()
    {
        foreach(var state in hiddenHud)if(state.group!=null){state.group.alpha=state.alpha;state.group.blocksRaycasts=state.raycasts;if(state.created)Destroy(state.group);}hiddenHud.Clear();
    }
    // A mission with two areas can show one of them alone. Empty in every other mission.
    public static Mesh Only;
    void Snapshot()
    {
        var mesh=NavMesh.CalculateTriangulation();if(Only!=null){mesh.vertices=Only.vertices;mesh.indices=Only.triangles;}MapGraphic.vertices=mesh.vertices;MapGraphic.triangles=mesh.indices;
        var player=follow.player!=null?follow.player.position:Vector3.zero;
        var bounds=new Bounds(player,new Vector3(20,1,20));
        if(mesh.vertices.Length>0){bounds=new Bounds(mesh.vertices[0],Vector3.zero);foreach(var v in mesh.vertices)bounds.Encapsulate(v);if(Only!=null){bounds=new Bounds(mesh.vertices[mesh.indices[0]],Vector3.zero);foreach(int i in mesh.indices)bounds.Encapsulate(mesh.vertices[i]);}}
        bounds.Expand(new Vector3(4,0,4));MapGraphic.worldBounds=bounds;MapGraphic.playerPosition=player;MapGraphic.playerYaw=follow.player!=null?follow.player.eulerAngles.y:0;
        MapGraphic.routes.Clear();MapGraphic.objectives.Clear();MapGraphic.guards.Clear();MapGraphic.sights.Clear();
        bool unmarked=manager.authoredMission!=null&&manager.authoredMission.unmarked;
        if(!unmarked)foreach(var guide in SceneObjects<ArrowTrigger>()){
            var gate=guide.GetComponent<LtAhmed.Missions.MissionExtractionGate>();
            bool available=guide.gameObject.activeInHierarchy&&(gate!=null?gate.Available:guide.enabled);
            if(!available)continue;guide.RefreshGuidance();var line=guide.GuidanceRenderer;
            if(line!=null&&line.enabled&&line.positionCount>1){var points=new Vector3[line.positionCount];line.GetPositions(points);MapGraphic.routes.Add(points);}
        }
        if(manager.authoredMission!=null&&!unmarked){
            var flow=manager.authoredMission;
            foreach(var stage in flow.stages)if(stage.destination!=null&&flow.State(stage.objectiveId)==LtAhmed.Missions.ObjectiveState.Active)MapGraphic.objectives.Add(stage.destination.position);
            if(flow.extraction!=null&&flow.extraction.Available)MapGraphic.objectives.Add(flow.extraction.transform.position);
        }
        foreach(var guard in SceneObjects<NPCController>())if(guard.isActiveAndEnabled&&!guard.isDead&&guard.minimapIcon!=null&&guard.minimapIcon.enabled){
            MapGraphic.guards.Add(guard.transform.position);
            if(guard.TryGetComponent(out FieldOfView sight)&&sight.OnMap)MapGraphic.sights.Add((guard.transform.position,sight.SightEdge.ToArray(),sight.MapColor));
        }
        CollectEntries();MapGraphic.RebuildEdges();
    }
    static string Clean(string value) => Regex.Replace(Regex.Replace(value??"", "<[^>]+>", ""),@"[\t ]+"," ").Trim();
    void CollectEntries()
    {
        entries.Clear();
        foreach(var area in SceneObjects<TacticalMapArea>())if(area.isActiveAndEnabled&&!string.IsNullOrWhiteSpace(area.title))
            entries.Add(new Entry{title=area.title,details="",position=area.WorldAnchor,size=area.size});
        if(manager.authoredMission!=null&&manager.authoredMission.unmarked)return;
        foreach(var sign in SceneObjects<TextMeshPro>()){
            if(!sign.isActiveAndEnabled||sign.renderer==null||!sign.renderer.enabled||sign.GetComponentInParent<Canvas>()!=null)continue;
            string text=Clean(sign.text);if(text.Length<3||text.Length>240)continue;
            var position=sign.transform.position;var b=MapGraphic.worldBounds;
            if(position.x<b.min.x-3||position.x>b.max.x+3||position.z<b.min.z-3||position.z>b.max.z+3)continue;
            var area=entries.Where(e=>Mathf.Abs(position.x-e.position.x)<=e.size.x*.5f+1&&Mathf.Abs(position.z-e.position.z)<=e.size.y*.5f+1)
                .OrderBy(e=>(e.position-position).sqrMagnitude).FirstOrDefault();
            if(area!=null){if(!area.details.Contains(text)&&!text.Equals(area.title,System.StringComparison.OrdinalIgnoreCase))area.details+=(area.details.Length>0?"  •  ":"")+text.Replace('\n',' ');}
            else if(entries.Count<48&&!entries.Any(e=>e.title.Equals(text,System.StringComparison.OrdinalIgnoreCase)))entries.Add(new Entry{title=text.Split('\n')[0],details=text,position=position,size=new Vector2(18,12)});
        }
        foreach(var guide in SceneObjects<ArrowTrigger>())if(!entries.Any(e=>e.title.ToUpperInvariant().Contains("EXTRACTION")||e.title.ToUpperInvariant().Contains("EXFIL")))
            entries.Add(new Entry{title="Extraction",details="Mission extraction point",position=guide.transform.position,size=new Vector2(16,12)});
        if(manager.authoredMission==null){int index=0;
            foreach(var objective in SceneObjects<MissionObjective>())if(objective.isActiveAndEnabled&&objective.GetComponent<Collider>()!=null&&!objective.IsCompleted){
                entries.Add(new Entry{title="Objective "+(++index),details=Clean(objective.Objectives),position=objective.transform.position,size=new Vector2(18,12)});
                MapGraphic.objectives.Add(objective.transform.position);
            }
        }
    }
    void BuildLabels()
    {
        foreach(var label in labels)if(label!=null){label.gameObject.SetActive(false);Destroy(label.gameObject);}labels.Clear();
        foreach(var entry in entries){
            var captured=entry;var button=Button("Area / "+entry.title,MapGraphic.transform,entry.title,()=>Select(captured));button.image.color=new Color(.02f,.04f,.045f,.65f);
            var label=button.GetComponentInChildren<TMP_Text>();label.fontSize=14;label.enableAutoSizing=true;label.fontSizeMin=10;label.fontSizeMax=14;
            labels.Add((RectTransform)button.transform);
        }
        PositionLabels();var nearest=entries.OrderBy(e=>(e.position-MapGraphic.playerPosition).sqrMagnitude).FirstOrDefault();
        if(nearest!=null)Select(nearest);else details.text="YOU   •   OBJECTIVES   •   GREEN EXTRACTION ROUTE";
    }
    void Select(Entry entry)
    {
        details.text=entry.title.ToUpperInvariant()+"\n"+(entry.details.Length>0?entry.details:"You: cyan   •   Enemies: red   •   Objectives: amber   •   Extraction route: green");
    }
    void PositionLabels()
    {
        lastMapSize=MapGraphic.rectTransform.rect.size;
        for(int i=0;i<labels.Count;i++){
            var label=labels[i];label.anchorMin=label.anchorMax=label.pivot=new Vector2(.5f,.5f);label.anchoredPosition=MapGraphic.Project(entries[i].position);
            label.sizeDelta=new Vector2(Mathf.Clamp(entries[i].size.x*MapGraphic.Scale-6,56,165),32);
        }
    }
    TMP_Text Text(string name,Transform parent,string text,Vector2 min,Vector2 max,float size)
    {
        var rect=Rect(name,parent,min,max);var label=rect.gameObject.AddComponent<TextMeshProUGUI>();label.font=font;label.text=text;label.fontSize=size;
        label.color=new Color(.89f,.9f,.8f);label.alignment=TextAlignmentOptions.Center;label.raycastTarget=false;label.overflowMode=TextOverflowModes.Ellipsis;return label;
    }
    Button Button(string name,Transform parent,string title,UnityEngine.Events.UnityAction action)
    {
        var rect=Rect(name,parent,Vector2.zero,Vector2.one);var image=rect.gameObject.AddComponent<Image>();image.color=new Color(.14f,.2f,.19f,.95f);
        var button=rect.gameObject.AddComponent<Button>();button.targetGraphic=image;button.navigation=new Navigation{mode=Navigation.Mode.None};button.onClick.AddListener(action);
        if(title.Length>0)Text(name+" label",rect,title,Vector2.zero,Vector2.one,17);return button;
    }
    static RectTransform Rect(string name,Transform parent,Vector2 min,Vector2 max)
    {
        var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rect.SetParent(parent,false);rect.anchorMin=min;rect.anchorMax=max;rect.offsetMin=rect.offsetMax=Vector2.zero;return rect;
    }
    // Pausing switches the minimap off, and this with it, before LateUpdate can hide the
    // button. Left behind, it would sit invisibly over the pause menu and swallow taps.
    void OnDisable(){Close();if(MapButton!=null)MapButton.gameObject.SetActive(false);}
    void OnDestroy(){Close();views.Remove(this);if(MapCanvas!=null)Destroy(MapCanvas.gameObject);}
}
