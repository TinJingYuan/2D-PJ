using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Explicit authoring only. Existing installation is never overwritten on a second run.
public static class Stage3VisualPolishSetup
{
    const string Folder="Assets/Art/RedDust/Stage3";
    static Transform root;
    static Material worldMaterial;
    static T Find<T>(Scene s) where T:Component=>s.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>(true)).First();
    static Transform Named(Scene s,string name)=>s.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).First(t=>t.name==name);
    [MenuItem("Tools/RedDust/Story/Apply Stage 3 Visual Polish")]
    public static void Apply()
    {
        if(!SceneUiAudit.Safe())return;
        string previous=SceneManager.GetActiveScene().path;
        var s=EditorSceneManager.OpenScene("Assets/Scenes/New Home.unity");
        var c=Find<ParentsMissingController>(s);
        // Resolve required existing references before authoring any Scene objects.
        foreach(var name in new[]{"FrightenedNeighbor","WitnessResident","OrganizationManager","Residence_Hut_Art"})Named(s,name);
        if(c.story==null||c.home==null||c.home.player==null)throw new Exception("Missing saved story/player references; nothing authored.");
        worldMaterial=c.home.player.GetComponent<SpriteRenderer>().sharedMaterial;
        if(c.residents==null)throw new Exception("Existing Stage 3 points required; original installer was not run.");
        if(c.residents.transform.Find("Stage3Environment")!=null){Debug.LogWarning("Stage 3 visual polish already present. Preserving saved edits.");EditorSceneManager.OpenScene(previous);return;}
        System.IO.Directory.CreateDirectory(Folder);AssetDatabase.Refresh();
        var frontA=Slice("ResidentFront_A","Assets/image/群眾正面.png",new Rect(270,520,235,490),new Vector2(.5f,0));
        var frontB=Slice("ResidentFront_B","Assets/image/群眾正面.png",new Rect(645,519,240,490),new Vector2(.5f,0));
        var board=Slice("NoticePlank","Assets/Art/RedDust/Props/Residence_Plot_Marker.png",new Rect(1170,382,275,176),new Vector2(.5f,.5f));
        var post=Slice("FencePost","Assets/Art/RedDust/Signs/Direction_Sign.png",new Rect(685,280,125,250),new Vector2(.5f,0));
        var rail=Slice("FenceRail","Assets/Art/RedDust/Signs/Direction_Sign.png",new Rect(485,600,480,180),new Vector2(.5f,.5f));
        var bucket=Slice("FarmBucket","Assets/Art/RedDust/Props/Construction_Wood_Dropoff.png",new Rect(1325,230,195,170),new Vector2(.5f,0));
        var soldier=AssetDatabase.LoadAllAssetsAtPath("Assets/image/Soldier_Portrait.png").OfType<Sprite>().First();
        Person(Named(s,"FrightenedNeighbor"),new Vector2(-4.5f,-1.25f),frontA);
        Person(Named(s,"WitnessResident"),new Vector2(-1.1f,-1.4f),frontB);
        Person(Named(s,"OrganizationManager"),new Vector2(3.5f,-.05f),soldier);
        root=new GameObject("Stage3Environment").transform;root.SetParent(c.residents.transform,false);
        var soilA=Sprite("Assets/LaborDayAssets/Clearing/Clearing_Soil_A.png");
        var soilB=Sprite("Assets/LaborDayAssets/Clearing/Clearing_Soil_B.png");
        // Irregular existing soil stamps form one continuous T junction; no flat rectangle/tile assumptions.
        for(int i=0;i<23;i++)Ground("MainRoad_"+i,new Vector2(-5.5f+i*.57f,-.65f+Mathf.Sin(i*1.7f)*.035f),i%2==0?soilA:soilB,1.02f,.64f);
        for(int i=0;i<4;i++)Ground("HousePath_"+i,new Vector2(-2,-.1f+i*.49f),i%2==0?soilB:soilA,.7f,.85f);
        for(int i=0;i<4;i++)Ground("OfficePath_"+i,new Vector2(5.7f,-.15f+i*.45f),soilB,.75f,.85f);
        var hut=Art("ManagementOffice",Sprite("Assets/Art/RedDust/Props/Residence_Hut.png"),new Vector2(5.5f,2),.27f);
        var hy=hut.gameObject.AddComponent<WorldYSort>();hy.localGroundPoint=new Vector3(0,-2.55f,0);hy.Apply();
        var hs=hut.gameObject.AddComponent<BoxCollider2D>();hs.size=new Vector2(12.3f,5.2f);hs.offset=new Vector2(-.3f,1.1f);
        var home=Named(s,"Residence_Hut_Art");var homeSort=home.GetComponent<WorldYSort>()??home.gameObject.AddComponent<WorldYSort>();homeSort.localGroundPoint=new Vector3(0,-2.55f,0);homeSort.Apply();
        var player=c.home.player;var playerSr=player.GetComponentInChildren<SpriteRenderer>();var py=playerSr.GetComponent<WorldYSort>()??playerSr.gameObject.AddComponent<WorldYSort>();py.groundAnchor=player.transform;py.localGroundPoint=new Vector3(0,-.35f,0);py.Apply();
        // The solid gate and two flanking rails block the doorway; interaction uses the original distance selector.
        Fence("Gate",new Vector2(5.7f,1),1.15f,post,rail);
        Fence("FenceLeft",new Vector2(4.45f,1),1.2f,post,rail);
        Fence("FenceRight",new Vector2(6.95f,1),1.2f,post,rail);
        var guard=Point("ManagementGuard",new Vector2(6.45f,.05f),c,ParentsMissingController.Action.Guard,1.05f);
        Person(guard.transform,(Vector2)guard.transform.position,soldier);
        var notice=Point("ManagementNotice",new Vector2(2.35f,.6f),c,ParentsMissingController.Action.Notice,.95f);
        var stand=Art("NoticePost",post,new Vector2(2.35f,.6f),.24f);Sort(stand,notice.transform);
        var plaque=Art("NoticeBoard",board,new Vector2(2.35f,1.05f),.3f);Sort(plaque,notice.transform,1);
        Text("NoticeTitle","公告",new Vector2(2.35f,1.1f),.48f,.18f,2.1f,notice.transform);
        Text("OfficeTitle","管理所",new Vector2(5.7f,2.6f),1.25f,.35f,3.2f,hut);
        var sign=Art("OfficeDirectionSign",Sprite("Assets/Art/RedDust/Signs/Direction_Sign.png"),new Vector2(-.8f,-.15f),.07f);Sort(sign,sign);
        var b=Art("WitnessBucket",bucket,new Vector2(-.65f,-1.5f),.15f);Sort(b,b);
        c.home.interactionPoints=c.home.interactionPoints.Concat(new[]{notice,guard}).ToArray();
        c.story.requireOfficeEntrance=true;
        c.story.notice=Lines("管理所公告|人員登記與工作調動由組織統一辦理。","管理所公告|未經許可，不得進入管理區域。");
        c.story.guardWaiting=Lines("守衛|這裡是管理區域。","守衛|沒有許可，不得進入。");
        c.story.guard=Lines("守衛|這裡是管理區域。","守衛|沒有許可，不得進入。","小明|父母的調動紀錄……應該就在裡面。","小明|我得想辦法進去。");
        EditorUtility.SetDirty(c.story);EditorUtility.SetDirty(c.home);EditorSceneManager.MarkSceneDirty(s);EditorSceneManager.SaveScene(s);AssetDatabase.SaveAssets();
        System.IO.File.WriteAllText("/private/tmp/reddust-stage3-polish/setup.txt","Saved New Home, shared story data and six texture-backed Sprite slices. No other Scene or shared importer/prefab changed.\n");
        EditorSceneManager.OpenScene(previous);Debug.Log("STAGE 3 POLISH SAVED: road junction, office, gate, noticeboard and existing-character NPCs.");
    }
    [MenuItem("Tools/RedDust/Story/Refine Stage 3 Road and Signs")]
    static void Refine()
    {
        if(!SceneUiAudit.Safe())return;
        string previous=SceneManager.GetActiveScene().path;
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/New Home.unity");
        var c=Find<ParentsMissingController>(scene);root=c.residents.transform.Find("Stage3Environment");
        if(root==null)throw new Exception("Apply saved Stage 3 configuration first.");
        if(root.Find("OfficeNamePlate")!=null){Debug.Log("Refinement already saved; no existing edits overwritten.");EditorSceneManager.OpenScene(previous);return;}
        worldMaterial=c.home.player.GetComponent<SpriteRenderer>().sharedMaterial;
        var soil=Sprite("Assets/LaborDayAssets/Clearing/Clearing_Soil_B.png");
        foreach(var sr in root.GetComponentsInChildren<SpriteRenderer>(true))
        {
            bool main=sr.name.StartsWith("MainRoad_"), branch=sr.name.StartsWith("HousePath_")||sr.name.StartsWith("OfficePath_");
            if(!main&&!branch)continue;
            sr.sprite=soil;sr.color=new Color(.68f,.75f,.85f,.48f);
            sr.transform.localScale=new Vector3((main?1.42f:.9f)/soil.bounds.size.x,(main?.9f:1.4f)/soil.bounds.size.y,1);
        }
        string path=Folder+"/NoticeBoardTrimmed.asset";
        var plank=AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if(plank==null){
            plank=UnityEngine.Sprite.Create(AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/RedDust/Props/Residence_Plot_Marker.png"),new Rect(1170,380,275,185),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
            var pixels=new[]{new Vector2(1180,473),new Vector2(1430,524),new Vector2(1424,635),new Vector2(1179,580)};
            plank.OverrideGeometry(pixels.Select(v=>new Vector2((v.x-1170-137.5f)/100,(1024-v.y-380-92.5f)/100)).ToArray(),new ushort[]{0,1,2,0,2,3});
            plank.name="NoticeBoardTrimmed";AssetDatabase.CreateAsset(plank,path);
        }
        root.Find("NoticeBoard").GetComponent<SpriteRenderer>().sprite=plank;
        var plate=Art("OfficeNamePlate",plank,new Vector2(5.55f,2.55f),.34f);Sort(plate,root.Find("ManagementOffice"),2);
        var title=root.Find("OfficeTitle").GetComponent<TextMeshPro>();title.fontSize=2;title.rectTransform.sizeDelta=new Vector2(.9f,.23f);title.transform.position=new Vector3(5.55f,2.55f,0);
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();EditorSceneManager.OpenScene(previous);
        Debug.Log("STAGE 3 REFINED: continuous muted dirt roads and mesh-trimmed existing wood signs saved.");
    }
    [MenuItem("Tools/RedDust/Story/Align Stage 3 Prompt and Feet")]
    static void Align()
    {
        if(!SceneUiAudit.Safe())return;
        string previous=SceneManager.GetActiveScene().path;
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/New Home.unity");
        var c=Find<ParentsMissingController>(scene);var p=Find<CultivationPresentation>(scene);
        if(Mathf.Approximately(p.promptOffset.y,68)){p.promptOffset=new Vector2(p.promptOffset.x,150);EditorUtility.SetDirty(p);PrefabUtility.RecordPrefabInstancePropertyModifications(p);}
        var sr=c.home.player.GetComponent<SpriteRenderer>();var ys=sr.GetComponent<WorldYSort>();
        if(ys!=null&&Mathf.Approximately(ys.localGroundPoint.y,-.35f)){ys.localGroundPoint=new Vector3(sr.sprite.bounds.center.x,sr.sprite.bounds.min.y+sr.sprite.bounds.size.y*.04f,0);ys.Apply();EditorUtility.SetDirty(ys);}
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);EditorSceneManager.OpenScene(previous);
        Debug.Log("STAGE 3 ALIGN SAVED: Scene-only prompt offset and sprite-local player foot point.");
    }
    static DialogueTextController.DialogueLine[] Lines(params string[] entries)=>entries.Select(s=>{int i=s.IndexOf('|');return new DialogueTextController.DialogueLine{speakerName=s.Substring(0,i),content=s.Substring(i+1)};}).ToArray();
    static Sprite Sprite(string path)=>AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().First();
    static Sprite Slice(string name,string texture,Rect rect,Vector2 pivot)
    {
        string path=Folder+"/"+name+".asset";var old=AssetDatabase.LoadAssetAtPath<Sprite>(path);if(old!=null)return old;
        var sp=UnityEngine.Sprite.Create(AssetDatabase.LoadAssetAtPath<Texture2D>(texture),rect,pivot,100,0,SpriteMeshType.FullRect);sp.name=name;AssetDatabase.CreateAsset(sp,path);return sp;
    }
    static Transform Art(string name,Sprite sp,Vector2 pos,float scale)
    {var go=new GameObject(name,typeof(SpriteRenderer));go.transform.SetParent(root,false);go.transform.position=pos;go.transform.localScale=Vector3.one*scale;var sr=go.GetComponent<SpriteRenderer>();sr.sprite=sp;sr.sharedMaterial=worldMaterial;return go.transform;}
    static void Sort(Transform t,Transform anchor,int detail=0){var ys=t.gameObject.AddComponent<WorldYSort>();ys.groundAnchor=anchor;ys.detailOffset=detail;ys.Apply();}
    static void Ground(string name,Vector2 pos,Sprite sp,float w,float h){var t=Art(name,sp,pos,1);t.localScale=new Vector3(w/sp.bounds.size.x,h/sp.bounds.size.y,1);var sr=t.GetComponent<SpriteRenderer>();sr.sortingLayerName="Ground";sr.sortingOrder=1;sr.color=new Color(.95f,.9f,.8f,.9f);}
    static void Fence(string name,Vector2 pos,float width,Sprite post,Sprite rail)
    {var g=new GameObject(name);g.transform.SetParent(root,false);g.transform.position=pos;var solid=g.AddComponent<BoxCollider2D>();solid.size=new Vector2(width,.2f);
      foreach(float dx in new[]{-width*.5f,width*.5f}){var p=Art(name+"Post",post,pos+Vector2.right*dx,.24f);p.SetParent(g.transform,true);Sort(p,g.transform);}
      var r=Art(name+"Rail",rail,pos+Vector2.up*.33f,width/rail.bounds.size.x);r.SetParent(g.transform,true);Sort(r,g.transform,1);}
    static NewHomeInteractionPoint Point(string name,Vector2 pos,ParentsMissingController c,ParentsMissingController.Action action,float radius)
    {var go=new GameObject(name);go.transform.SetParent(root,false);go.transform.position=pos;var p=go.AddComponent<NewHomeInteractionPoint>();p.missingStory=c;p.missingAction=action;p.interactionRadius=radius;return p;}
    static void Person(Transform t,Vector2 pos,Sprite sprite)
    {t.position=pos;var art=t.Find("Visual");if(art==null){art=new GameObject("Visual",typeof(SpriteRenderer),typeof(BoxCollider2D),typeof(WorldYSort)).transform;art.SetParent(t,false);}
      var sr=art.GetComponent<SpriteRenderer>();sr.sprite=sprite;sr.sharedMaterial=worldMaterial;float sc=1.15f/sprite.bounds.size.y;art.localScale=Vector3.one*sc;art.localPosition=new Vector3(-sprite.bounds.center.x*sc,-sprite.bounds.min.y*sc,0);
      var box=art.GetComponent<BoxCollider2D>();box.isTrigger=false;box.size=new Vector2(.28f/sc,.17f/sc);box.offset=new Vector2(sprite.bounds.center.x,sprite.bounds.min.y+box.size.y/2);
      var ys=art.GetComponent<WorldYSort>();ys.groundAnchor=t;ys.Apply();}
    static void Text(string name,string text,Vector2 pos,float w,float h,float font,Transform anchor)
    {var go=new GameObject(name,typeof(TextMeshPro));go.transform.SetParent(root,false);go.transform.position=pos;var t=go.GetComponent<TextMeshPro>();t.text=text;t.font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/NewHome/NewHomeUI.asset");t.fontSize=font;t.color=new Color(.92f,.85f,.65f);t.alignment=TextAlignmentOptions.Center;t.rectTransform.sizeDelta=new Vector2(w,h);t.GetComponent<MeshRenderer>().sortingLayerName="World";t.GetComponent<MeshRenderer>().sortingOrder=1000;}
}
