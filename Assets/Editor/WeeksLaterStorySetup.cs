using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Additive authoring only. Never overwrite existing story UI or a populated data asset.
public static class WeeksLaterStorySetup
{
    public const string ScenePath="Assets/Scenes/New Home Morning.unity";
    public const string DataPath="Assets/Story/WeeksLaterHome.asset";
    [MenuItem("Tools/RedDust/Story/Install Weeks Later Home")]
    public static void Install()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty){Debug.LogWarning("先儲存目前場景；未覆寫人工修改。");return;}
        var sprites=new Sprite[3];
        for(int i=0;i<3;i++){
            string path=$"Assets/Art/RedDust/Story/WeeksLater_{i+1}.png";
            var importer=AssetImporter.GetAtPath(path) as TextureImporter;
            if(importer==null){Debug.LogError("Missing story art: "+path);return;}
            if(!importer.userData.Contains("WeeksLaterV1")){
                importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
                importer.spritePixelsPerUnit=100;importer.mipmapEnabled=false;importer.filterMode=FilterMode.Bilinear;
                importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=2048;
                importer.userData+="\nWeeksLaterV1";importer.SaveAndReimport();
            }
            sprites[i]=AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if(sprites[i]==null){Debug.LogError("Sprite missing: "+path);return;}
        }
        Directory.CreateDirectory("Assets/Story");AssetDatabase.Refresh();
        var data=AssetDatabase.LoadAssetAtPath<IllustratedStory>(DataPath);
        if(data==null){
            data=ScriptableObject.CreateInstance<IllustratedStory>();data.storyId="WEEKS_LATER_HOME";
            string[] text={
                "幾個星期過去了。\n父親修補了房屋，母親整理著我們僅有的東西。\n我們終於慢慢有了一個能遮風避雨的地方。",
                "每天清晨，我們都跟著其他居民前往農地。\n日子很辛苦，但至少，我們還能一起吃晚飯。\n我曾經以為，只要繼續努力，生活總有一天會變好。",
                "可是，分到我們手上的糧食，卻一天比一天少。\n管理員說，是因為收成不好。\n但我們每天都在田裡工作，沒有人知道那些糧食究竟去了哪裡。"};
            data.pages=new IllustratedStory.Page[3];
            for(int i=0;i<3;i++)data.pages[i]=new IllustratedStory.Page{illustration=sprites[i],narration=text[i]};
            AssetDatabase.CreateAsset(data,DataPath);
        }
        var scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
        var controller=UnityEngine.Object.FindAnyObjectByType<LaborDayController>();
        if(controller==null||controller.area!=0||controller.dialogue==null){Debug.LogError("Morning references missing; scene untouched.");return;}
        if(UnityEngine.Object.FindAnyObjectByType<IllustratedStoryPlayer>()!=null){Debug.Log("Existing illustrated story preserved.");return;}
        var so=new SerializedObject(controller.dialogue);
        var sourceContent=(TMP_Text)so.FindProperty("contentText").objectReferenceValue;
        var sourceHint=(TMP_Text)so.FindProperty("breathingText").objectReferenceValue;
        var sourceRoot=(GameObject)so.FindProperty("dialogueRoot").objectReferenceValue;
        var sourcePanel=sourceRoot.GetComponent<Image>();
        if(sourceContent==null||sourceHint==null||sourcePanel==null)throw new Exception("Existing dialogue style missing.");
        var go=new GameObject("IllustratedStoryCanvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(CanvasGroup));
        var canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=110;
        var scaler=go.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
        var group=go.GetComponent<CanvasGroup>();group.alpha=0;group.blocksRaycasts=false;group.interactable=false;
        MakeImage("StoryBlackBackdrop", go.transform, Vector2.zero, Vector2.one, Color.black);
        var contentRoot = new GameObject("PageContent", typeof(RectTransform), typeof(CanvasGroup));
        var contentRect = (RectTransform)contentRoot.transform;
        contentRect.SetParent(go.transform, false);
        contentRect.anchorMin = Vector2.zero;
        contentRect.anchorMax = Vector2.one;
        contentRect.offsetMin = contentRect.offsetMax = Vector2.zero;
        var image=MakeImage("Illustration",contentRoot.transform,Vector2.zero,Vector2.one,Color.white);
        image.preserveAspect=true;image.sprite=sprites[0];
        var panel=MakeImage("NarrationPanel",contentRoot.transform,Vector2.zero,new Vector2(1,.25f),sourcePanel.color);
        panel.sprite=sourcePanel.sprite;panel.type=sourcePanel.type;
        var content=MakeText("Narration",panel.transform,sourceContent,new Vector2(.055f,.22f),new Vector2(.945f,.94f));
        content.fontSize=sourceContent.fontSize;content.enableAutoSizing=true;content.fontSizeMin=26;content.fontSizeMax=sourceContent.fontSize;
        content.alignment=TextAlignmentOptions.MidlineLeft;content.text=data.pages[0].narration;
        var hint=MakeText("ContinueHint",panel.transform,sourceHint,new Vector2(.055f,.025f),new Vector2(.945f,.19f));
        hint.alignment=TextAlignmentOptions.Right;hint.text="按 F 繼續";
        var player=go.AddComponent<IllustratedStoryPlayer>();player.surface=group;player.illustration=image;player.narration=content;player.hint=hint;player.player=controller.player;
        var playerConfig = new SerializedObject(player);
        playerConfig.FindProperty("pageContent").objectReferenceValue = contentRoot.GetComponent<CanvasGroup>();
        playerConfig.ApplyModifiedPropertiesWithoutUndo();
        controller.illustratedStory=player;controller.weeksLaterStory=data;
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        Debug.Log($"WEEKS LATER SAVED: {ScenePath}; existing font={content.font.name}, content size={sourceContent.fontSize}, hint={hint.fontSize}, panel={panel.color}; no gameplay coordinates changed.");
    }
    static Image MakeImage(string name,Transform parent,Vector2 min,Vector2 max,Color color){var go=new GameObject(name,typeof(RectTransform),typeof(Image));go.transform.SetParent(parent,false);var rt=(RectTransform)go.transform;rt.anchorMin=min;rt.anchorMax=max;rt.offsetMin=rt.offsetMax=Vector2.zero;var im=go.GetComponent<Image>();im.color=color;im.raycastTarget=false;return im;}
    static TMP_Text MakeText(string name,Transform parent,TMP_Text source,Vector2 min,Vector2 max){var go=new GameObject(name,typeof(RectTransform),typeof(TextMeshProUGUI));go.transform.SetParent(parent,false);var text=go.GetComponent<TextMeshProUGUI>();text.font=source.font;text.fontSharedMaterial=source.fontSharedMaterial;text.fontSize=source.fontSize;text.fontStyle=source.fontStyle;text.color=source.color;text.lineSpacing=source.lineSpacing;text.raycastTarget=false;var rt=text.rectTransform;rt.anchorMin=min;rt.anchorMax=max;rt.offsetMin=rt.offsetMax=Vector2.zero;return text;}
}
