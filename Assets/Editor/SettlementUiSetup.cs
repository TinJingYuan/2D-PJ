using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Builds a shared visual prefab from the saved Field UI; never saves the reference Scene.
public static class SettlementUiSetup
{
    public const string PrefabPath="Assets/prefab/UI/SettlementUI.prefab";
    class RectStyle { public Vector2 min,max,pivot,position,size; public RectStyle(RectTransform r){min=r.anchorMin;max=r.anchorMax;pivot=r.pivot;position=r.anchoredPosition;size=r.sizeDelta;}public void Apply(RectTransform r){r.anchorMin=min;r.anchorMax=max;r.pivot=pivot;r.anchoredPosition=position;r.sizeDelta=size;r.localScale=Vector3.one;} }
    class TextStyle { public TMP_FontAsset font;public Material material;public float size,line,spacing;public Color color;public FontStyles style;public TextAlignmentOptions alignment;public RectStyle rect;public TextStyle(TMP_Text t){font=t.font;material=t.fontSharedMaterial;size=t.fontSize;line=t.lineSpacing;spacing=t.characterSpacing;color=t.color;style=t.fontStyle;alignment=t.alignment;rect=new RectStyle(t.rectTransform);}public void Apply(TMP_Text t,bool geometry){t.font=font;t.fontSharedMaterial=material;t.fontSize=size;t.lineSpacing=line;t.characterSpacing=spacing;t.color=color;t.fontStyle=style;t.raycastTarget=false;if(geometry){rect.Apply(t.rectTransform);t.alignment=alignment;}} }
    static T Ref<T>(DialogueTextController d,string field) where T:Object=>new SerializedObject(d).FindProperty(field).objectReferenceValue as T;
    [MenuItem("Tools/RedDust/UI/Unify Four Settlement Scenes")]
    public static void Apply()
    {
        if(!SceneUiAudit.Safe())return;string start=SceneManager.GetActiveScene().path;
        var reference=EditorSceneManager.OpenScene("Assets/Scenes/Cultivation Area.unity",OpenSceneMode.Single);
        var field=Object.FindAnyObjectByType<CultivationPresentation>();var labor=Object.FindAnyObjectByType<LaborDayController>();
        if(field==null||labor==null){Debug.LogError("Reference Field UI missing; no changes.");return;}
        var sourceDialog=Ref<GameObject>(labor.dialogue,"dialogueRoot");var dialogRect=new RectStyle(sourceDialog.GetComponent<RectTransform>());var dialogImage=sourceDialog.GetComponent<Image>();
        var dialogColor=dialogImage.color;var dialogSprite=dialogImage.sprite;var dialogType=dialogImage.type;
        var bodyStyle=new TextStyle(Ref<TMP_Text>(labor.dialogue,"contentText"));var nameStyle=new TextStyle(Ref<TMP_Text>(labor.dialogue,"nameText"));var hintStyle=new TextStyle(Ref<TMP_Text>(labor.dialogue,"breathingText"));var portraitRect=new RectStyle(Ref<Image>(labor.dialogue,"portraitImage").rectTransform);
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if(prefab==null){
            Directory.CreateDirectory("Assets/prefab/UI");AssetDatabase.Refresh();
            var copy=Object.Instantiate(field.gameObject);copy.name="SettlementUI";var ui=copy.GetComponent<CultivationPresentation>();ui.controller=null;ui.site=null;ui.homeController=null;ui.sourceObjective=null;ui.sceneChapter="聚落生活";
            ui.chapter.text=ui.sceneChapter;ui.title.text="";ui.description.text="";ui.count.text="";ui.progressGroup.gameObject.SetActive(false);ui.promptGroup.alpha=ui.completionGroup.alpha=0;
            ui.title.enableAutoSizing=true;ui.title.fontSizeMin=24;ui.title.fontSizeMax=field.title.fontSize;
            ui.title.textWrappingMode=TextWrappingModes.NoWrap;
            copy.transform.Find("TargetPrompt/TillingProgress").gameObject.SetActive(false);
            prefab=PrefabUtility.SaveAsPrefabAsset(copy,PrefabPath);Object.DestroyImmediate(copy);
        }
        // Reading the source above never saves Cultivation Area, including temporary clone changes.
        foreach(var sceneName in new[]{"New Home","New Home Assembly","New Home Interior","New Home Morning"}){
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+sceneName+".unity",OpenSceneMode.Single);
            if(Object.FindAnyObjectByType<CultivationPresentation>()!=null){Debug.Log("Existing settlement UI preserved: "+sceneName);continue;}
            var home=Object.FindAnyObjectByType<NewHomeSceneController>();var c=Object.FindAnyObjectByType<LaborDayController>();var quest=Object.FindAnyObjectByType<NewHomeQuestController>();
            TMP_Text original=c!=null?c.objective:quest!=null?quest.questText:null;
            if(original==null){Debug.LogError("Source objective missing: "+sceneName);continue;}
            var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);var ui=instance.GetComponent<CultivationPresentation>();
            ui.sourceObjective=original;ui.controller=c;ui.homeController=home;ui.sceneChapter="聚落生活";
            original.enabled=false;var oldPlate=original.transform.parent.GetComponent<Image>();if(oldPlate!=null)oldPlate.enabled=false;
            if(c!=null){c.savedPrompt=ui.actionText;c.settlementPresentation=ui;}
            if(home!=null&&home.prompt!=null){var old=new SerializedObject(home.prompt).FindProperty("promptImage").objectReferenceValue as Image;if(old!=null)old.enabled=false;}
            foreach(var root in scene.GetRootGameObjects()){
                foreach(var scaler in root.GetComponentsInChildren<CanvasScaler>(true)){scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;scaler.matchWidthOrHeight=.5f;}
                foreach(var d in root.GetComponentsInChildren<DialogueTextController>(true)){
                    var panel=Ref<GameObject>(d,"dialogueRoot");var name=Ref<TMP_Text>(d,"nameText");var content=Ref<TMP_Text>(d,"contentText");var hint=Ref<TMP_Text>(d,"breathingText");var portrait=Ref<Image>(d,"portraitImage");
                    // Illustration announcements keep their full-frame image and original references.
                    bool standard=name!=null;
                    if(standard&&panel!=null){dialogRect.Apply(panel.GetComponent<RectTransform>());var image=panel.GetComponent<Image>();if(image!=null){image.color=dialogColor;image.sprite=dialogSprite;image.type=dialogType;image.raycastTarget=false;}}
                    if(name!=null)nameStyle.Apply(name,true);if(content!=null)bodyStyle.Apply(content,standard);if(hint!=null)hintStyle.Apply(hint,standard);if(standard&&portrait!=null)portraitRect.Apply(portrait.rectTransform);
                }
                foreach(var evening in root.GetComponentsInChildren<NewHomeEveningController>(true)){
                    if(evening.savedPanel!=null)continue;
                    var panel=new GameObject("EveningRestUI",typeof(RectTransform),typeof(Image));panel.transform.SetParent(evening.uiParent,false);dialogRect.Apply((RectTransform)panel.transform);
                    var plate=panel.GetComponent<Image>();plate.color=dialogColor;plate.sprite=dialogSprite;plate.type=dialogType;
                    evening.savedPanel=panel;
                    evening.savedHeading=Text("Heading",panel.transform,nameStyle,new Vector2(.055f,.75f),new Vector2(.945f,.98f));
                    evening.savedBody=Text("Body",panel.transform,bodyStyle,new Vector2(.055f,.26f),new Vector2(.945f,.75f));
                    evening.savedHint=Text("Hint",panel.transform,hintStyle,new Vector2(.055f,.02f),new Vector2(.52f,.23f));
                    evening.savedRestButton=Button("Rest","休息",panel.transform,hintStyle,new Vector2(.55f,.025f),new Vector2(.72f,.23f));
                    evening.savedCancelButton=Button("Cancel","再等一下",panel.transform,hintStyle,new Vector2(.75f,.025f),new Vector2(.94f,.23f));
                    evening.choiceSelected=new Color(.46f,.48f,.28f);evening.choiceNormal=new Color(.33f,.3f,.22f);
                    panel.SetActive(false);
                }
            }
            ui.RefreshHud();ui.hudGroup.alpha=1;
            PrefabUtility.RecordPrefabInstancePropertyModifications(ui);
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            Debug.Log("SETTLEMENT UI SAVED: "+sceneName+"; original objective/prompt/dialogue references retained; fixed UI, no task state changes.");
        }
        AssetDatabase.SaveAssets();EditorSceneManager.OpenScene(start,OpenSceneMode.Single);
    }
    static TMP_Text Text(string name,Transform parent,TextStyle style,Vector2 min,Vector2 max){var go=new GameObject(name,typeof(RectTransform),typeof(TextMeshProUGUI));go.transform.SetParent(parent,false);var t=go.GetComponent<TextMeshProUGUI>();style.Apply(t,false);t.alignment=TextAlignmentOptions.MidlineLeft;Place(t.rectTransform,min,max);return t;}
    static Button Button(string name,string label,Transform parent,TextStyle style,Vector2 min,Vector2 max){var go=new GameObject(name,typeof(RectTransform),typeof(Image),typeof(Button));go.transform.SetParent(parent,false);Place((RectTransform)go.transform,min,max);var b=go.GetComponent<Button>();b.targetGraphic=go.GetComponent<Image>();b.image.color=new Color(.33f,.3f,.22f);b.navigation=new Navigation{mode=Navigation.Mode.None};var text=Text("Label",go.transform,style,Vector2.zero,Vector2.one);text.alignment=TextAlignmentOptions.Center;text.text=label;return b;}
    static void Place(RectTransform r,Vector2 min,Vector2 max){r.anchorMin=min;r.anchorMax=max;r.offsetMin=r.offsetMax=Vector2.zero;}
}
