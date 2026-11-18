using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public static class CultivationUxSetup
{
    [MenuItem("Tools/RedDust/Apply Cultivation UX Polish")]
    public static void Apply()
    {
        var scene=SceneManager.GetActiveScene();
        if(EditorApplication.isPlayingOrWillChangePlaymode || scene.path!="Assets/Scenes/Cultivation Area.unity" || scene.isDirty){Debug.LogWarning("UX polish requires a saved Cultivation Area in Edit Mode.");return;}
        var site=Object.FindAnyObjectByType<CultivationWorkSite>();
        if(site==null || site.presentation!=null){Debug.Log("UX polish already configured or worksite missing; preserved existing scene.");return;}
        var c=site.GetComponent<LaborDayController>();
        var canvas=site.prompt.canvas;
        var font=site.prompt.font;
        var ui=canvas.gameObject.AddComponent<CultivationPresentation>();
        ui.controller=c;ui.site=site;ui.canvas=canvas;site.presentation=ui;
        var scaler=canvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;scaler.matchWidthOrHeight=.5f;
        var ink=new Color(.91f,.87f,.75f);var muted=new Color(.66f,.63f,.49f);var earth=new Color(.16f,.14f,.105f,.96f);var olive=new Color(.46f,.48f,.28f);
        RectTransform Rect(string name,Transform parent,Vector2 size,Vector2 pos,Vector2? anchor=null){var go=new GameObject(name,typeof(RectTransform));var rt=go.GetComponent<RectTransform>();rt.SetParent(parent,false);rt.anchorMin=rt.anchorMax=anchor??new Vector2(.5f,.5f);rt.sizeDelta=size;rt.anchoredPosition=pos;return rt;}
        Image Plate(RectTransform rect,Color color){var image=rect.gameObject.AddComponent<Image>();image.color=color;image.raycastTarget=false;return image;}
        TextMeshProUGUI Text(string name,Transform parent,Vector2 size,Vector2 pos,float sizeFont,Color color){var rt=Rect(name,parent,size,pos);var text=rt.gameObject.AddComponent<TextMeshProUGUI>();text.font=font;text.fontSize=sizeFont;text.color=color;text.raycastTarget=false;text.enableWordWrapping=true;text.alignment=TextAlignmentOptions.MidlineLeft;return text;}
        CanvasGroup Group(RectTransform rt){var cg=rt.gameObject.AddComponent<CanvasGroup>();cg.interactable=false;cg.blocksRaycasts=false;return cg;}
        void Layout(RectTransform rt,Transform parent,Vector2 size,Vector2 pos){rt.SetParent(parent,false);rt.anchorMin=rt.anchorMax=rt.pivot=new Vector2(.5f,.5f);rt.sizeDelta=size;rt.anchoredPosition=pos;rt.localScale=Vector3.one;}
        var hud=Rect("ObjectivePanel",canvas.transform,new Vector2(450,206),new Vector2(26,-26),new Vector2(0,1));hud.pivot=new Vector2(0,1);Plate(hud,earth);ui.hudGroup=Group(hud);
        var trim=Rect("Edge",hud,new Vector2(3,164),new Vector2(-223,0));Plate(trim,muted);
        ui.chapter=Text("Chapter",hud,new Vector2(402,32),new Vector2(0,75),18,muted);
        // Reuse the actual objective TMP and its serialized controller reference.
        var oldParent=c.objective.transform.parent;
        ui.title=c.objective;Layout(c.objective.rectTransform,hud,new Vector2(402,52),new Vector2(0,38));c.objective.fontSize=32;c.objective.color=ink;c.objective.alignment=TextAlignmentOptions.MidlineLeft;c.objective.raycastTarget=false;
        var oldImage=oldParent.GetComponent<Image>();if(oldImage!=null)oldImage.enabled=false;
        ui.description=Text("Description",hud,new Vector2(402,58),new Vector2(0,-14),23,ink);
        ui.progressGroup=Rect("ObjectiveProgress",hud,new Vector2(402,32),new Vector2(0,-75));
        ui.count=Text("Count",ui.progressGroup,new Vector2(92,44),new Vector2(155,0),24,ink);ui.count.alignment=TextAlignmentOptions.MidlineRight;
        var track=Rect("Track",ui.progressGroup,new Vector2(284,8),new Vector2(-59,0));Plate(track,new Color(.075f,.07f,.05f));
        var fill=Rect("Fill",track,new Vector2(284,8),Vector2.zero);ui.objectiveFill=Plate(fill,olive);ui.objectiveFill.sprite=site.holdFill.sprite;ui.objectiveFill.type=Image.Type.Filled;ui.objectiveFill.fillMethod=Image.FillMethod.Horizontal;ui.objectiveFill.fillOrigin=0;
        var panel=Rect("TargetPrompt",canvas.transform,new Vector2(330,50),Vector2.zero);Plate(panel,earth);ui.promptPanel=panel;ui.promptGroup=Group(panel);ui.promptGroup.alpha=0;
        ui.keyBox=Rect("Keycap",panel,new Vector2(40,34),new Vector2(14,0),new Vector2(0,.5f));ui.keyBox.pivot=new Vector2(0,.5f);Plate(ui.keyBox,new Color(.33f,.3f,.22f));
        ui.keyText=Text("Key",ui.keyBox,new Vector2(82,32),Vector2.zero,22,ink);ui.keyText.alignment=TextAlignmentOptions.Center;ui.keyText.rectTransform.anchorMin=Vector2.zero;ui.keyText.rectTransform.anchorMax=Vector2.one;ui.keyText.rectTransform.sizeDelta=Vector2.zero;
        ui.actionText=site.prompt;Layout(site.prompt.rectTransform,panel,new Vector2(250,48),Vector2.zero);site.prompt.rectTransform.anchorMin=Vector2.zero;site.prompt.rectTransform.anchorMax=Vector2.one;site.prompt.rectTransform.offsetMin=new Vector2(64,0);site.prompt.rectTransform.offsetMax=new Vector2(-12,0);site.prompt.fontSize=24;site.prompt.alignment=TextAlignmentOptions.MidlineLeft;site.prompt.color=ink;
        Layout(site.holdBar.GetComponent<RectTransform>(),panel,new Vector2(298,8),new Vector2(0,-33));site.holdBar.GetComponent<Image>().color=new Color(.075f,.07f,.05f);site.holdFill.color=muted;
        var toast=Rect("WorkCompletion",canvas.transform,new Vector2(90,42),Vector2.zero);ui.completionPanel=toast;ui.completionGroup=Group(toast);ui.completionGroup.alpha=0;ui.completionText=Text("CountFeedback",toast,new Vector2(90,42),Vector2.zero,25,ink);ui.completionText.alignment=TextAlignmentOptions.Center;ui.completionText.text="+1";
        var soilA=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/LaborDayAssets/Clearing/Clearing_Soil_A.png");
        var soilB=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/LaborDayAssets/Clearing/Clearing_Soil_B.png");
        void Soil(GameObject go,Sprite sprite,Vector2 size,Color tint,int order){var sr=go.GetComponent<SpriteRenderer>();sr.sprite=sprite;sr.color=tint;sr.sortingLayerName="Ground";sr.sortingOrder=order;go.transform.localScale=new Vector3(size.x/sprite.bounds.size.x,size.y/sprite.bounds.size.y,1);}
        for(int i=0;i<site.tilling.Length;i++){
            Soil(site.tilling[i].before,soilB,new Vector2(2.5f,.48f),new Color(.50f,.48f,.37f,.7f),4);
            Soil(site.tilling[i].after,soilA,new Vector2(2.5f,.50f),new Color(.83f,.79f,.69f),5);
            var seed=site.sowing[i];
            foreach(var sr in seed.after.GetComponentsInChildren<SpriteRenderer>(true))Soil(sr.gameObject,soilB,new Vector2(.14f,.075f),new Color(.48f,.4f,.27f),7);
            if(seed.before==null){var guide=new GameObject("SowingSoilGuide",typeof(SpriteRenderer));guide.transform.SetParent(seed.anchor,false);Soil(guide,soilB,new Vector2(.22f,.13f),new Color(.63f,.56f,.42f),6);guide.SetActive(false);seed.before=guide;}
        }
        site.Refresh();ui.RefreshHud();
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        Debug.Log("CULTIVATION UX SAVED: persistent HUD, target prompt, feedback and irregular soil visuals; anchors and counts preserved.");
    }
}
