using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Authoring only. Does not rerun any previous installer or overwrite an installed level.
[InitializeOnLoad]
public static class OfficeInfiltrationSetup
{
    const string Room="Assets/Scenes/ManagementOfficeInterior.unity", Art="Assets/Art/RedDust/Office", Data="Assets/Story/OfficeInfiltration.asset";
    private const string DebugSceneKey = "RedDust.Stage4Debug.ArmedScene";
    private const string Exterior = "Assets/Scenes/New Home.unity";

    static OfficeInfiltrationSetup()
    {
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
    }
    static T Find<T>(Scene s)where T:Component=>s.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>(true)).FirstOrDefault();
    static Transform Named(Scene s,string name)=>s.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).FirstOrDefault(t=>t.name==name);
    [MenuItem("Tools/RedDust/Story/Build Stage 4 Office Infiltration")]
    static void Build()
    {
        if(!SceneUiAudit.Safe())return;
        string previous=SceneManager.GetActiveScene().path;
        var outside=EditorSceneManager.OpenScene("Assets/Scenes/New Home.unity");
        if(Find<OfficeInfiltrationController>(outside)!=null||File.Exists(Room)||File.Exists(Data)){Debug.LogWarning("Stage 4 already exists or partial assets present; preserving all manual edits. Use Check Stage 4 Configuration.");EditorSceneManager.OpenScene(previous);return;}
        if(Named(outside,"ManagementOffice")==null||Named(outside,"Gate")==null)throw new Exception("Saved Stage 3 management office required; nothing rebuilt.");
        foreach(string path in new[]{Art+"/OfficeInterior.png",Art+"/OfficeDocuments.png"})if(!File.Exists(path))throw new Exception("Missing supplied image: "+path);
        Import(Art+"/OfficeInterior.png");Import(Art+"/OfficeDocuments.png");
        var data=ScriptableObject.CreateInstance<OfficeInfiltrationStory>();Fill(data);
        data.registerCloseup=Slice("RegisterDetail",new Rect(40,584,510,260));
        data.transferCloseup=Slice("TransferDetail",new Rect(960,614,195,255));
        AssetDatabase.CreateAsset(data,Data);
        var legacy=Find<ParentsMissingController>(outside);var c=Attach(legacy.home,data,false,legacy.dialogue,legacy.objective,legacy.transition);
        c.previousStory=legacy;
        var world=new GameObject("OfficeInfiltrationWorld");c.stageWorld=world;
        c.legacyPeople=new[]{Named(outside,"FrightenedNeighbor").gameObject,Named(outside,"WitnessResident").gameObject,Named(outside,"OrganizationManager").gameObject,Named(outside,"ManagementGuard").gameObject};
        c.closedGate=new[]{Named(outside,"Gate").gameObject};
        c.approachCheckpoint=Anchor(world.transform,"ApproachCheckpoint",new Vector2(-1,-2.7f));
        c.escapeCheckpoint=Anchor(world.transform,"EscapeCheckpoint",new Vector2(5.7f,1.1f));
        c.safeZone=Anchor(world.transform,"EscapeSafeZone",new Vector2(-1,-2.7f));
        var entrance=Point(world.transform,"OfficeDoorInteraction",new Vector2(5.7f,1.75f),c,OfficeInfiltrationController.Action.EnterOffice,.9f);
        c.stagePoints=new[]{entrance};
        var blockers=Named(outside,"Stage3Environment").GetComponentsInChildren<BoxCollider2D>(true).Where(b=>new[]{"Gate","FenceLeft","FenceRight","ManagementOffice"}.Contains(b.name)).Cast<Collider2D>().ToList();
        blockers.Add(Cover(world.transform,"WoodpileCoverWest",new Vector2(4.2f,-.75f),"Assets/Art/RedDust/Props/Wood_B.png",c));
        blockers.Add(Cover(world.transform,"WoodpileCoverEast",new Vector2(6.9f,-.6f),"Assets/Art/RedDust/Props/Wood_C.png",c));
        var materialPath=Art+"/SightOutline.mat";var material=new Material(Shader.Find("Sprites/Default"));AssetDatabase.CreateAsset(material,materialPath);
        c.guards=new[]{Guard(world.transform,"EntranceGuard",c,new[]{new Vector2(4.4f,.45f),new Vector2(6.9f,.45f)},new[]{new Vector2(7.8f,.25f),new Vector2(7.8f,-1.5f),new Vector2(5.25f,-1.5f),new Vector2(5.25f,.25f)},material),
            Guard(world.transform,"PerimeterGuard",c,new[]{new Vector2(1.4f,-.7f),new Vector2(3.4f,-.7f),new Vector2(3.4f,.5f),new Vector2(1.4f,.5f)},new[]{new Vector2(.7f,-.4f),new Vector2(2.7f,-.4f),new Vector2(2.7f,-1.5f),new Vector2(.7f,-1.5f)},material)};
        foreach(var g in c.guards)g.sightBlockers=blockers.ToArray();
        world.SetActive(false);EditorUtility.SetDirty(c);EditorSceneManager.MarkSceneDirty(outside);EditorSceneManager.SaveScene(outside);
        // Copy the existing room UI/control wiring; all removals below affect the NEW Scene only.
        var source=EditorSceneManager.OpenScene("Assets/Scenes/New Home Interior.unity");EditorSceneManager.SaveScene(source,Room,true);
        var room=EditorSceneManager.OpenScene(Room);var old=Find<ParentsMissingController>(room);var home=old.home;
        var indoor=Attach(home,data,true,old.dialogue,old.objective,old.transition);
        var ui=Find<CultivationPresentation>(room);var roots=room.GetRootGameObjects();
        var keep=new[]{home.transform.root,home.player.transform.root,Camera.main.transform.root,home.dialogueRoot.transform.root,home.prompt.transform.root,indoor.transition.transform.root,indoor.objective.transform.root,ui.transform.root};
        foreach(var r in roots)if(!keep.Contains(r.transform)&&r.GetComponentInChildren<UnityEngine.EventSystems.EventSystem>(true)==null&&!r.GetComponentsInChildren<Component>(true).Any(x=>x!=null&&x.GetType().Name=="Light2D"))UnityEngine.Object.DestroyImmediate(r);
        foreach(Transform child in home.transform.Cast<Transform>().ToArray()){
            if(indoor.objective.transform.IsChildOf(child)||home.dialogueRoot.transform.IsChildOf(child))continue;UnityEngine.Object.DestroyImmediate(child.gameObject);
        }
        foreach(var mb in home.GetComponents<MonoBehaviour>())if(mb!=home&&mb!=indoor&&mb!=indoor.dialogue)UnityEngine.Object.DestroyImmediate(mb);
        foreach(var root in room.GetRootGameObjects())foreach(var component in root.GetComponentsInChildren<MonoBehaviour>(true)){
            if(component is NewHomeQuestController||component is NewHomeEveningController||component is NewHomeTravelController||component is ParentsMissingController||component is NewHomeInteriorRoom||component is NewHomePhysicsPolish||component is NewHomeArrivalController||component is BroadcastResponder)UnityEngine.Object.DestroyImmediate(component);
        }
        home.travel=null;home.arrival=null;home.opening=null;
        indoor.transition.initialScreenState=ChapterEndingController.InitialScreenState.Clear;
        indoor.transition.onOpeningFinished=new UnityEvent();indoor.transition.onEndingFinished=new UnityEvent();indoor.transition.onBlackoutFinished=new UnityEvent();
        var transitionSO=new SerializedObject(indoor.transition);transitionSO.FindProperty("nextSceneName").stringValue="";transitionSO.FindProperty("pendingBroadcastAfterLoad").stringValue="";transitionSO.ApplyModifiedPropertiesWithoutUndo();
        var camera=Camera.main;camera.orthographicSize=4.8f;camera.transform.position=new Vector3(0,0,-10);var follow=camera.GetComponent<CameraFollow>();if(follow!=null)follow.enabled=false;
        var roomWorld=new GameObject("ManagementOfficeRoom");indoor.stageWorld=roomWorld;
        var bg=new GameObject("OfficeInteriorBackground",typeof(SpriteRenderer));bg.transform.SetParent(roomWorld.transform,false);var sr=bg.GetComponent<SpriteRenderer>();sr.sprite=Sprite(Art+"/OfficeInterior.png");sr.sharedMaterial=home.player.GetComponent<SpriteRenderer>().sharedMaterial;sr.sortingLayerName="Background";bg.transform.localScale=Vector3.one*(14/sr.sprite.bounds.size.x);
        Solid(roomWorld.transform,"NorthWall",new Vector2(0,3.25f),new Vector2(10.6f,.3f));Solid(roomWorld.transform,"SouthWall",new Vector2(0,-3.25f),new Vector2(10.6f,.3f));
        Solid(roomWorld.transform,"WestWall",new Vector2(-5.15f,0),new Vector2(.3f,6.8f));Solid(roomWorld.transform,"EastWall",new Vector2(5.15f,0),new Vector2(.3f,6.8f));
        Solid(roomWorld.transform,"DeskFootprint",new Vector2(-2.9f,2.1f),new Vector2(2.8f,1.2f));Solid(roomWorld.transform,"CabinetFootprint",new Vector2(3.9f,2.4f),new Vector2(1.5f,1.65f));
        Solid(roomWorld.transform,"WestCrateFootprint",new Vector2(-3.82f,0),new Vector2(.75f,.7f));Solid(roomWorld.transform,"EastCrateFootprint",new Vector2(3.25f,-.2f),new Vector2(.75f,.65f));
        indoor.indoorSpawn=Anchor(roomWorld.transform,"PlayerSpawn",new Vector2(0,-2.45f));home.player.transform.position=indoor.indoorSpawn.position;
        var desk=Point(roomWorld.transform,"RegisterInteraction",new Vector2(-3,1.2f),indoor,OfficeInfiltrationController.Action.Register,1);
        var cabinet=Point(roomWorld.transform,"TransferFilesInteraction",new Vector2(3.9f,1.2f),indoor,OfficeInfiltrationController.Action.Cabinet,1);
        var exit=Point(roomWorld.transform,"OfficeExitInteraction",new Vector2(0,-2.8f),indoor,OfficeInfiltrationController.Action.ExitOffice,.85f);
        indoor.stagePoints=home.interactionPoints=new[]{desk,cabinet,exit};
        ui.homeController=home;ui.controller=null;ui.site=null;ui.sourceObjective=indoor.objective;ui.sceneChapter="管理所／文件調查";PrefabUtility.RecordPrefabInstancePropertyModifications(ui);
        DocumentUI(indoor,home.dialogueRoot.transform.root);
        EditorUtility.SetDirty(home);EditorUtility.SetDirty(indoor);EditorSceneManager.MarkSceneDirty(room);EditorSceneManager.SaveScene(room);
        if(!EditorBuildSettings.scenes.Any(x=>x.path==Room))EditorBuildSettings.scenes=EditorBuildSettings.scenes.Concat(new[]{new EditorBuildSettingsScene(Room,true)}).ToArray();
        AssetDatabase.SaveAssets();EditorSceneManager.OpenScene(previous);Check();
        Debug.Log("STAGE 4 BUILT: saved New Home, ManagementOfficeInterior, story, document slices, guards, covers, routes and Scene List. Play Mode is reserved for user acceptance.");
    }
    static OfficeInfiltrationController Attach(NewHomeSceneController home,OfficeInfiltrationStory data,bool interior,DialogueTextController dialogue,TMP_Text objective,ChapterEndingController transition)
    {var c=home.gameObject.AddComponent<OfficeInfiltrationController>();c.home=home;c.story=data;c.interior=interior;c.dialogue=dialogue;c.objective=objective;c.transition=transition;c.endingTitle=transition.titleGroup.GetComponentInChildren<TMP_Text>(true);c.guards=Array.Empty<StealthPatrolGuard>();c.legacyPeople=c.closedGate=Array.Empty<GameObject>();return c;}
    static void Import(string path){var i=(TextureImporter)AssetImporter.GetAtPath(path);i.textureType=TextureImporterType.Sprite;i.spriteImportMode=SpriteImportMode.Single;i.spritePixelsPerUnit=100;i.filterMode=FilterMode.Bilinear;i.textureCompression=TextureImporterCompression.Uncompressed;i.maxTextureSize=2048;i.alphaIsTransparency=true;i.SaveAndReimport();}
    static Sprite Sprite(string path)=>AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().First();
    static Sprite Slice(string name,Rect rect){var sp=UnityEngine.Sprite.Create(AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"/OfficeDocuments.png"),rect,Vector2.one*.5f,100,0,SpriteMeshType.FullRect);sp.name=name;AssetDatabase.CreateAsset(sp,Art+"/"+name+".asset");return sp;}
    static Transform Anchor(Transform parent,string name,Vector2 pos){var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.position=pos;return go.transform;}
    static BoxCollider2D Solid(Transform parent,string name,Vector2 pos,Vector2 size){var t=Anchor(parent,name,pos);var box=t.gameObject.AddComponent<BoxCollider2D>();box.size=size;box.isTrigger=false;return box;}
    static NewHomeInteractionPoint Point(Transform parent,string name,Vector2 pos,OfficeInfiltrationController c,OfficeInfiltrationController.Action action,float radius){var t=Anchor(parent,name,pos);var p=t.gameObject.AddComponent<NewHomeInteractionPoint>();p.officeStory=c;p.officeAction=action;p.interactionRadius=radius;return p;}
    static Collider2D Cover(Transform parent,string name,Vector2 pos,string image,OfficeInfiltrationController c)
    {var box=Solid(parent,name,pos,new Vector2(.95f,.43f));var visual=new GameObject("Visual",typeof(SpriteRenderer),typeof(WorldYSort));visual.transform.SetParent(box.transform,false);visual.transform.localPosition=Vector3.up*.15f;var sr=visual.GetComponent<SpriteRenderer>();sr.sprite=Sprite(image);sr.sharedMaterial=c.home.player.GetComponent<SpriteRenderer>().sharedMaterial;visual.transform.localScale=Vector3.one*(1.1f/sr.sprite.bounds.size.x);var ys=visual.GetComponent<WorldYSort>();ys.groundAnchor=box.transform;ys.Apply();return box;}
    static StealthPatrolGuard Guard(Transform parent,string name,OfficeInfiltrationController c,Vector2[] approach,Vector2[] escape,Material lineMaterial)
    {
        var t=Anchor(parent,name,approach[0]);var body=t.gameObject.AddComponent<Rigidbody2D>();body.bodyType=RigidbodyType2D.Kinematic;body.gravityScale=0;body.constraints=RigidbodyConstraints2D.FreezeRotation;body.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
        var g=t.gameObject.AddComponent<StealthPatrolGuard>();g.controller=c;
        var routes=Anchor(parent,name+"Waypoints",Vector2.zero);
        g.approachRoute=approach.Select((p,i)=>Anchor(routes,"Approach_"+i,p)).ToArray();g.escapeRoute=escape.Select((p,i)=>Anchor(routes,"Escape_"+i,p)).ToArray();
        var visual=new GameObject("Visual",typeof(SpriteRenderer),typeof(BoxCollider2D),typeof(WorldYSort));visual.transform.SetParent(t,false);var sr=visual.GetComponent<SpriteRenderer>();var sp=sr.sprite=Sprite("Assets/image/Soldier_Portrait.png");sr.sharedMaterial=c.home.player.GetComponent<SpriteRenderer>().sharedMaterial;float scale=1.15f/sp.bounds.size.y;visual.transform.localScale=Vector3.one*scale;visual.transform.localPosition=new Vector3(-sp.bounds.center.x*scale,-sp.bounds.min.y*scale);
        var box=visual.GetComponent<BoxCollider2D>();box.size=new Vector2(.28f/scale,.17f/scale);box.offset=new Vector2(sp.bounds.center.x,sp.bounds.min.y+box.size.y/2);var ys=visual.GetComponent<WorldYSort>();ys.groundAnchor=t;ys.Apply();
        var line=t.gameObject.AddComponent<LineRenderer>();line.sharedMaterial=lineMaterial;line.useWorldSpace=true;line.loop=true;line.widthMultiplier=.022f;line.startColor=line.endColor=new Color(.74f,.61f,.31f,.28f);line.sortingLayerName="Ground";line.sortingOrder=10;line.positionCount=0;g.sightOutline=line;g.visual=sr;return g;
    }
    static void DocumentUI(OfficeInfiltrationController c,Transform parent)
    {
        var go=new GameObject("DocumentCloseup",typeof(RectTransform),typeof(CanvasGroup),typeof(Image));go.transform.SetParent(parent,false);var rt=go.GetComponent<RectTransform>();rt.anchorMin=new Vector2(.23f,.36f);rt.anchorMax=new Vector2(.77f,.92f);rt.offsetMin=rt.offsetMax=Vector2.zero;go.GetComponent<Image>().color=new Color(.12f,.105f,.08f,.94f);go.GetComponent<Image>().raycastTarget=false;c.documentGroup=go.GetComponent<CanvasGroup>();c.documentGroup.alpha=0;
        var photo=new GameObject("DocumentImage",typeof(RectTransform),typeof(Image));photo.transform.SetParent(go.transform,false);var pr=photo.GetComponent<RectTransform>();pr.anchorMin=Vector2.zero;pr.anchorMax=Vector2.one;pr.offsetMin=new Vector2(28,28);pr.offsetMax=new Vector2(-28,-28);c.documentImage=photo.GetComponent<Image>();c.documentImage.preserveAspect=true;c.documentImage.raycastTarget=false;c.documentImage.sprite=c.story.registerCloseup;go.transform.SetAsFirstSibling();
    }
    static DialogueTextController.DialogueLine[] Lines(params string[] ss)=>ss.Select(s=>{int i=s.IndexOf('|');return new DialogueTextController.DialogueLine{speakerName=s.Substring(0,i),content=s.Substring(i+1)};}).ToArray();
    static void Fill(OfficeInfiltrationStory d)
    {
        d.intro=Lines("小明|如果爸爸媽媽真的被調走，這裡一定會有紀錄。","小明|門口有人看守……得想辦法繞過去。");
        d.register=Lines("小明|應該就是這裡……人員調動登記簿。","系統旁白|登記簿中列有居民姓名、調動日期與工作地點。","小明|這幾個人都有登記……","小明|可是……爸爸和媽媽呢？","系統旁白|你再次翻閱相關頁面，依然沒有找到兩人的調動紀錄。","小明|管理員不是說他們被調走了嗎？","小明|如果沒有紀錄，他為什麼要這麼說？");
        d.registerRepeat=Lines("小明|我已經翻過這些頁面，仍找不到爸爸媽媽的調動紀錄。");
        d.cabinetLocked=Lines("小明|先看看桌上的調動登記簿吧。");
        d.transfer=Lines("小明|這是……糧食轉運紀錄？","系統旁白|文件記錄著近期集中存放的糧食，以及即將進行的運送安排。","小明|可是大家分到的食物明明越來越少……","小明|為什麼還有糧食要運出去？","系統旁白|文件上標示了一處糧食存放地點。","小明|那裡一定還有什麼事情瞞著我們。");
        d.transferRepeat=Lines("小明|這些糧食被集中存放，還安排了轉運。我得去那個存放地點看看。");
        d.exitLocked=Lines("小明|還沒查清楚，先把桌上和文件櫃裡的資料看完吧。");
        d.escapeIntro=Lines("小明|糟了……他們的位置變了。","小明|得趕快離開這裡。");
        d.ending=Lines("小明|爸爸媽媽沒有調動紀錄……","小明|還有那些糧食……","小明|我必須知道，他們到底隱瞞了什麼。");
    }
    [MenuItem("Tools/RedDust/Story/Check Stage 4 Configuration")]
    static void Check()
    {
        if(!SceneUiAudit.Safe())return;
        string previous=SceneManager.GetActiveScene().path;int points=0,guards=0;
        try{foreach(var path in new[]{"Assets/Scenes/New Home.unity",Room}){
            var s=EditorSceneManager.OpenScene(path);var c=Find<OfficeInfiltrationController>(s);
            if(c==null||c.home==null||c.story==null||c.dialogue==null||c.transition==null||c.objective==null||c.endingTitle==null||c.stageWorld==null)throw new Exception("Stage 4 reference missing: "+path);
            foreach(var p in c.stagePoints){if(p==null||p.officeStory!=c)throw new Exception("Interaction reference missing: "+path);points++;}
            foreach(var g in c.guards){if(g==null||g.controller!=c||g.approachRoute.Length<2||g.escapeRoute.Length<2||g.sightBlockers.Any(x=>x==null))throw new Exception("Patrol reference missing");guards++;}
            if(c.interior&&(c.documentImage==null||c.documentGroup==null||c.indoorSpawn==null||c.story.registerCloseup==null||c.story.transferCloseup==null))throw new Exception("Document/spawn reference missing");
        }
        if(!EditorBuildSettings.scenes.Any(x=>x.enabled&&x.path==Room))throw new Exception("Office Scene not enabled in global Scene List");
        File.WriteAllText("/private/tmp/reddust-stage4/configuration.txt",$"STATIC CONFIGURATION OK: 2 Scenes, {points} F points, {guards} guards; documents, waypoints, blockers, spawn and global Scene List bound. No Play Mode or gameplay acceptance performed.\n");
        Debug.Log("STAGE 4 CONFIGURATION OK (static only).");}finally{EditorSceneManager.OpenScene(previous);}
    }
    [MenuItem("Tools/Debug/Reset Test Progress")]
    private static void ResetTestProgress()
    {
        CancelDebugStart();
        GameBroadcast.ClearPending();
        Debug.Log("測試進度已重置。再次按 Play 會從空白測試狀態開始。");
    }

    [MenuItem("Tools/Debug/Reset Test Progress", true)]
    private static bool CanResetTestProgress() => !EditorApplication.isPlayingOrWillChangePlaymode;

    [MenuItem("Tools/Debug/Start Stage 4/Exterior")]
    private static void PrepareExterior() => PrepareDebugStart(Exterior);

    [MenuItem("Tools/Debug/Start Stage 4/Interior")]
    private static void PrepareInterior() => PrepareDebugStart(Room);

    [MenuItem("Tools/Debug/Start Stage 4/Cancel Debug Start")]
    private static void CancelDebugStart()
    {
        SessionState.EraseString(DebugSceneKey);
        SessionState.EraseInt(NewGameBootstrap.TruthDebugModeKey);
        Debug.Log("[Stage 4 Debug] 快速測試已取消。");
    }

    [MenuItem("Tools/Debug/Start Stage 4/Cancel Debug Start", true)]
    private static bool CanCancelDebugStart() =>
        !EditorApplication.isPlayingOrWillChangePlaymode && SessionState.GetString(DebugSceneKey, "") != "";

    [MenuItem("Tools/RedDust/Story/Preview Stage 4 (Play Mode)")]
    private static void Preview()
    {
        if (PrepareDebugStart(Exterior))
            EditorApplication.isPlaying = true;
    }

    [MenuItem("Tools/Debug/Start Stage 5")]
    private static void PrepareTruth() => PrepareDebugStart(Exterior, 1);

    internal static bool PrepareDebugStart(string path, int truthMode = 0)
    {
        if (!SceneUiAudit.Safe())
            return false;

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null)
        {
            Debug.LogError("[Stage 4 Debug] 找不到測試場景 " + path);
            return false;
        }

        if (SceneManager.sceneCount != 1 || SceneManager.GetActiveScene().path != path)
            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

        SessionState.SetString(DebugSceneKey, path);
        SessionState.SetInt(NewGameBootstrap.TruthDebugModeKey, truthMode);
        Debug.Log("[Stage 4 Debug] 已選擇 " + Path.GetFileNameWithoutExtension(path) + "。按 Play 開始測試。");
        return true;
    }

    private static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredEditMode)
        {
            if (NewGameBootstrap.IsStage4DebugSession)
            {
                GameBroadcast.ClearPending();
                SessionState.EraseBool(NewGameBootstrap.Stage4DebugSessionKey);
                SessionState.EraseInt(NewGameBootstrap.TruthDebugModeKey);
            }
            return;
        }

        if (state != PlayModeStateChange.ExitingEditMode)
            return;

        string path = SessionState.GetString(DebugSceneKey, "");
        if (string.IsNullOrEmpty(path))
            return;

        var startupScene = EditorSceneManager.playModeStartScene;
        bool matches = SceneManager.sceneCount == 1 && SceneManager.GetActiveScene().path == path &&
            (startupScene == null || AssetDatabase.GetAssetPath(startupScene) == path);
        if (!matches)
        {
            EditorApplication.isPlaying = false;
            Debug.LogWarning("[Stage 4 Debug] 目前場景或 Play Mode Start Scene 與測試入口不符。請重新選擇入口，或取消快速測試。");
            return;
        }

        SessionState.EraseString(DebugSceneKey);
        SessionState.SetBool(NewGameBootstrap.Stage4DebugSessionKey, true);
    }
}
