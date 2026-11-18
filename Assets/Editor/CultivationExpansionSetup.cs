using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

[InitializeOnLoad]
public static class CultivationExpansionSetup
{
    const string ScenePath="Assets/Scenes/Cultivation Area.unity";
    static CultivationExpansionSetup(){}
    static void Auto(){if(EditorApplication.isPlayingOrWillChangePlaymode || SessionState.GetBool("CultivationExpansionInstalled2",false))return;SessionState.SetBool("CultivationExpansionInstalled2",true);Install();}
    [MenuItem("Tools/RedDust/Install Cultivation Expansion")]
    public static void Install()
    {
        if(EditorApplication.isPlaying)return;
        var previous=SceneManager.GetActiveScene().path;
        // Never discard unsaved work in an open scene.
        var partial=Object.FindAnyObjectByType<CultivationWorkSite>();
        if(partial!=null && partial.prompt==null && SceneManager.GetActiveScene().path==ScenePath)EditorSceneManager.OpenScene(ScenePath);
        if(SceneManager.GetActiveScene().isDirty){Debug.LogWarning("請先儲存目前場景，再執行 Tools/RedDust/Install Cultivation Expansion。");return;}
        var scene=EditorSceneManager.OpenScene(ScenePath);
        var controller=Object.FindAnyObjectByType<LaborDayController>();
        if(controller.workSite!=null){if(previous!=ScenePath&&!string.IsNullOrEmpty(previous))EditorSceneManager.OpenScene(previous);return;}
        var layout=controller.layout;
        var source=layout.transform.Find("LaborDayPreview");
        if(source==null){Debug.LogError("Missing field preview; installation stopped.");return;}
        var baked=Object.Instantiate(source.gameObject,layout.transform);baked.name="CultivationWorld";
        AssetDatabase.CreateFolder("Assets","LaborDayAssets");
        var texture=new Texture2D(2,2);texture.SetPixels(new[]{Color.white,Color.white,Color.white,Color.white});texture.Apply();AssetDatabase.CreateAsset(texture,"Assets/LaborDayAssets/NeutralPixel.asset");
        var pixel=Sprite.Create(texture,new Rect(0,0,2,2),Vector2.one*.5f,2);AssetDatabase.CreateAsset(pixel,"Assets/LaborDayAssets/NeutralSprite.asset");
        foreach(var t in baked.GetComponentsInChildren<Transform>(true))t.gameObject.hideFlags=HideFlags.None;
        foreach(var component in baked.GetComponentsInChildren<Component>(true))component.hideFlags=HideFlags.None;
        foreach(var sr in baked.GetComponentsInChildren<SpriteRenderer>(true))if(sr.sprite!=null && !AssetDatabase.Contains(sr.sprite))sr.sprite=pixel;
        layout.bakedField=true;
        // Disabling the old preview generator destroys only its temporary hierarchy.
        layout.enabled=false;
        foreach(Transform item in baked.transform)if(item.name.StartsWith("待清理"))item.gameObject.SetActive(false);
        var site=layout.gameObject.AddComponent<CultivationWorkSite>();controller.workSite=site;
        var work=new GameObject("LaborWorkPoints");work.transform.SetParent(layout.transform,false);
        Sprite plot=layout.farmPlotSprite;
        Sprite Patch(string name,Rect rect){var sprite=Sprite.Create(plot.texture,rect,Vector2.one*.5f,plot.pixelsPerUnit);AssetDatabase.CreateAsset(sprite,"Assets/LaborDayAssets/"+name+".asset");return sprite;}
        var r=plot.rect;
        var soil=Patch("TilledSoil",new Rect(r.x+r.width*.22f,r.y+r.height*.51f,r.width*.24f,r.height*.1f));
        var stone=Patch("FieldStone",new Rect(r.x+r.width*.05f,r.y+r.height*.56f,r.width*.07f,r.height*.14f));
        var grass=Patch("FieldWeeds",new Rect(r.x+r.width*.12f,r.y+r.height*.78f,r.width*.10f,r.height*.15f));
        GameObject Art(string name,Transform parent,Sprite sprite,float width,Color color){var go=new GameObject(name);go.transform.SetParent(parent,false);var sr=go.AddComponent<SpriteRenderer>();sr.sprite=sprite;sr.color=color;sr.sortingLayerName="Ground";sr.sortingOrder=5;go.transform.localScale=Vector3.one*(width/sprite.bounds.size.x);return go;}
        CultivationWorkSite.Point Point(string name,Vector2 pos){var go=new GameObject(name);go.transform.SetParent(work.transform,false);go.transform.position=pos;return new CultivationWorkSite.Point{anchor=go.transform};}
        for(int i=0;i<4;i++){var point=Point("Clearing_"+(i+1),new Vector2(-2.8f+i*2.4f,-.9f));point.before=Art(i%2==0?"Weeds":"Stone",point.anchor,i%2==0?grass:stone,.55f,Color.white);point.after=Art("ClearedGround",point.anchor,soil,.6f,new Color(.72f,.67f,.57f));point.after.SetActive(false);site.clearing[i]=point;}
        for(int i=0;i<6;i++){
            Vector2 pos=new Vector2(i%2==0?-.8f:2.7f,.05f+(i/2)*.9f);
            var point=Point("Tilling_"+(i+1),pos);point.before=Art("UntilledSurface",point.anchor,soil,2.5f,new Color(.65f,.61f,.5f));point.after=Art("TurnedEarth",point.anchor,soil,2.5f,Color.white);point.after.SetActive(false);site.tilling[i]=point;
            var seed=Point("Sowing_"+(i+1),pos);var marks=new GameObject("SeedMarks");marks.transform.SetParent(seed.anchor,false);
            for(int j=0;j<5;j++){var mark=Art("SeedImpression",marks.transform,soil,.14f,new Color(.35f,.29f,.22f));mark.transform.localPosition=new Vector2((j-2)*.38f,0);}
            seed.after=marks;marks.SetActive(false);site.sowing[i]=seed;
        }
        site.soldier=baked.transform.Find("監督士兵");site.patrolWaypoints=new Transform[2];
        for(int i=0;i<2;i++)site.patrolWaypoints[i]=Point("PatrolWaypoint_"+(i+1),i==0?new Vector2(4,3.3f):new Vector2(-4,2.5f)).anchor;
        foreach(Transform item in baked.transform){
            if(item.name=="帶隊居民"||item.name=="工作的居民"||item.name=="監督士兵")foreach(var sr in item.GetComponentsInChildren<SpriteRenderer>())if(sr.enabled){var bounds=sr.sprite.bounds;var c=sr.gameObject.AddComponent<BoxCollider2D>();c.size=new Vector2(bounds.size.x*.6f,bounds.size.y*.15f);c.offset=new Vector2(bounds.center.x,bounds.min.y+bounds.size.y*.1f);var sort=sr.gameObject.AddComponent<WorldYSort>();sort.groundAnchor=sr.transform;sort.localGroundPoint=new Vector3(bounds.center.x,bounds.min.y,0);sort.Apply();}
            if(item.name=="配給桌" && item.GetComponent<SpriteRenderer>()!=null){item.name="RationTable";var c=item.gameObject.AddComponent<BoxCollider2D>();c.size=new Vector2(.94f,.85f);item.GetComponent<SpriteRenderer>().sortingLayerName="World";var a=new GameObject("InteractionArea");a.transform.SetParent(item,false);var trigger=a.AddComponent<BoxCollider2D>();trigger.isTrigger=true;trigger.size=new Vector2(1.6f,4.8f);}
        }
        var canvasGo=new GameObject("FieldInteractionUI",typeof(Canvas),typeof(CanvasScaler));var canvas=canvasGo.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=80;var scaler=canvasGo.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);
        var promptGo=new GameObject("FPrompt",typeof(RectTransform),typeof(TextMeshProUGUI));promptGo.transform.SetParent(canvasGo.transform,false);var text=promptGo.GetComponent<TextMeshProUGUI>();text.font=layout.font;text.fontSize=28;text.alignment=TextAlignmentOptions.Center;text.raycastTarget=false;text.rectTransform.anchorMin=new Vector2(.1f,.2f);text.rectTransform.anchorMax=new Vector2(.9f,.3f);text.rectTransform.offsetMin=text.rectTransform.offsetMax=Vector2.zero;site.prompt=text;
        var bar=new GameObject("TillingProgress",typeof(RectTransform),typeof(Image));bar.transform.SetParent(canvasGo.transform,false);var rect=bar.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=new Vector2(.5f,.2f);rect.sizeDelta=new Vector2(260,14);bar.GetComponent<Image>().color=new Color(.15f,.13f,.1f);
        var fill=new GameObject("Fill",typeof(RectTransform),typeof(Image));fill.transform.SetParent(bar.transform,false);var fr=fill.GetComponent<RectTransform>();fr.anchorMin=Vector2.zero;fr.anchorMax=Vector2.one;fr.offsetMin=fr.offsetMax=Vector2.zero;var image=fill.GetComponent<Image>();image.sprite=pixel;image.type=Image.Type.Filled;image.fillMethod=Image.FillMethod.Horizontal;image.color=new Color(.65f,.6f,.35f);site.holdBar=bar;site.holdFill=image;bar.SetActive(false);
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Debug.Log("Cultivation expansion saved: 4 clearing / 6 tilling / 6 sowing, permanent field and UI.");
        if(previous!=ScenePath&&!string.IsNullOrEmpty(previous))EditorSceneManager.OpenScene(previous);
    }
}
