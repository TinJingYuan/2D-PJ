#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

public static class NewHomeFoundationSetup
{
    const string Report = "/private/tmp/new-home-foundation/verification.txt";
    const string Texts = "安頓新家與父母交談（0/2）家人交談完成接下來的任務待設定媽媽爸爸互動點暫用標記先把東西放好。我們都在這裡，慢慢來。先看看四周，別走太遠。有事就回來找我們。按空白鍵繼續關閉新家WASD移動F交談";
    static GameObject Root(string name) => SceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(g=>g.name==name);
    static GameObject Make(string name, Transform parent=null, bool ui=false)
    {
        var g = ui ? new GameObject(name,typeof(RectTransform)) : new GameObject(name);
        Undo.RegisterCreatedObjectUndo(g,"New Home foundation");
        if (parent != null) g.transform.SetParent(parent,false);
        if (ui) { g.layer=5; Layout(g,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero); }
        return g;
    }
    static void Layout(GameObject g,Vector2 min,Vector2 max,Vector2 left,Vector2 right)
    {
        var r=(RectTransform)g.transform;r.anchorMin=min;r.anchorMax=max;r.offsetMin=left;r.offsetMax=right;
    }
    static TMP_FontAsset FontAsset()
    {
        const string folder="Assets/Fonts/NewHome";
        const string path=folder+"/NewHomeUI.asset";
        var font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if(font!=null)return font;
        if(!AssetDatabase.IsValidFolder(folder))AssetDatabase.CreateFolder("Assets/Fonts","NewHome");
        var source=AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/NotoSansTC-VariableFont_wght.ttf");
        font=TMP_FontAsset.CreateFontAsset(source,48,5,GlyphRenderMode.SDFAA,1024,1024,AtlasPopulationMode.Dynamic,true);
        font.name="NewHomeUI";
        if(!font.TryAddCharacters(Texts,out string missing))throw new Exception("Chinese glyphs unavailable: "+missing);
        AssetDatabase.CreateAsset(font,path);
        AssetDatabase.AddObjectToAsset(font.material,font);
        foreach(var atlas in font.atlasTextures)if(atlas!=null&&!EditorUtility.IsPersistent(atlas))AssetDatabase.AddObjectToAsset(atlas,font);
        EditorUtility.SetDirty(font);AssetDatabase.SaveAssets();return font;
    }
    static TextMeshProUGUI Label(string name,Transform parent,TMP_FontAsset font,string text,int size)
    {
        var t=Undo.AddComponent<TextMeshProUGUI>(Make(name,parent,true));t.font=font;t.fontSize=size;t.text=text;t.color=Color.white;t.raycastTarget=false;return t;
    }
    static Sprite Sprite(string path) => AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
    static void Reference(SerializedObject so,string name,UnityEngine.Object value) { so.FindProperty(name).objectReferenceValue=value; }
    static void Boundary(Transform parent,string name,Vector2 p,Vector2 size)
    {
        var g=Make(name,parent);g.transform.position=p;Undo.AddComponent<BoxCollider2D>(g).size=size;
    }
    [MenuItem("Tools/New Home/Build foundation")]
    public static void Build()
    {
        var scene=SceneManager.GetActiveScene();
        if(EditorApplication.isPlaying||scene.path!="Assets/Scenes/New Home.unity")throw new Exception("Open New Home in Edit mode.");
        if(Root("NewHomeSystems")!=null)throw new Exception("Foundation already exists; nothing overwritten.");
        var player=UnityEngine.Object.FindFirstObjectByType<PlayerMovement>();
        var map=Root("new home_0").GetComponent<SpriteRenderer>();
        var opening=Root("EndingCanvas").GetComponent<ChapterEndingController>();
        var cam=player.GetComponentInChildren<Camera>();
        if(player==null||map==null||opening==null||cam==null)throw new Exception("Required existing scene objects missing.");
        Directory.CreateDirectory("/private/tmp/new-home-foundation");
        File.Copy(scene.path,"/private/tmp/new-home-foundation/New Home.before.unity",false);
        var font=FontAsset();
        Undo.IncrementCurrentGroup();int group=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("New Home foundation");
        try
        {
            var systems=Make("NewHomeSystems");
            var director=Undo.AddComponent<NewHomeSceneController>(systems);
            var quest=Undo.AddComponent<NewHomeQuestController>(Make("QuestController",systems.transform));
            var quit=Make("ExitController",systems.transform);Undo.AddComponent<QuitGame>(quit);
            var bounds=map.bounds;
            // Keep current player placement and visual scale. Move the camera out of the scaled player hierarchy.
            Undo.SetTransformParent(cam.transform,null,"Detach camera from player scale");
            Undo.RecordObject(cam.transform,"Align camera");cam.transform.localScale=Vector3.one;
            cam.transform.position=new Vector3(bounds.center.x,bounds.center.y,-10);
            Undo.RecordObject(cam.gameObject,"Tag gameplay camera");cam.tag="MainCamera";
            Undo.RecordObject(cam,"Fit map camera");cam.orthographic=true;cam.orthographicSize=Mathf.Min(bounds.extents.y*.82f,bounds.extents.x/(16f/9f)*.82f);
            var follow=cam.GetComponent<CameraFollow>();Undo.RecordObject(follow,"Set map camera limits");
            follow.target=player.transform;follow.minX=bounds.min.x;follow.maxX=bounds.max.x;follow.minY=bounds.min.y;follow.maxY=bounds.max.y;
            foreach(var c in cam.GetComponents<Collider2D>()){Undo.RecordObject(c,"Disable camera trigger");c.enabled=false;}
            var walls=Make("WorldBounds");float x=bounds.extents.x-.45f,y=bounds.extents.y-.45f;Vector2 center=bounds.center;
            Boundary(walls.transform,"North",center+new Vector2(0,y),new Vector2(2*x,.25f));
            Boundary(walls.transform,"South",center-new Vector2(0,y),new Vector2(2*x,.25f));
            Boundary(walls.transform,"West",center-new Vector2(x,0),new Vector2(.25f,2*y));
            Boundary(walls.transform,"East",center+new Vector2(x,0),new Vector2(.25f,2*y));
            var spawn=Make("PlayerSpawn");spawn.transform.position=player.transform.position;
            var canvasGo=Make("GameplayCanvas",null,true);var canvas=Undo.AddComponent<Canvas>(canvasGo);canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=10;
            var scaler=Undo.AddComponent<CanvasScaler>(canvasGo);scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
            Undo.AddComponent<GraphicRaycaster>(canvasGo);
            Undo.RecordObject(opening.GetComponent<Canvas>(),"Keep opening above gameplay UI");opening.GetComponent<Canvas>().sortingOrder=100;
            var questPanel=Make("QuestPanel",canvasGo.transform,true);Layout(questPanel,new Vector2(0,1),new Vector2(0,1),new Vector2(28,-170),new Vector2(560,-28));
            Undo.AddComponent<Image>(questPanel).color=new Color(.06f,.06f,.04f,.8f);
            var qt=Label("QuestText",questPanel.transform,font,"安頓新家\n與父母交談（0/2）",30);Layout(qt.gameObject,Vector2.zero,Vector2.one,new Vector2(22,16),new Vector2(-22,-16));quest.questText=qt;
            var controls=Label("ControlsHint",canvasGo.transform,font,"WASD 移動   F 交談",23);Layout(controls.gameObject,Vector2.zero,Vector2.zero,new Vector2(30,20),new Vector2(550,65));
            var dialogue=Make("DialoguePanel",canvasGo.transform,true);Layout(dialogue,Vector2.zero,new Vector2(1,.29f),new Vector2(24,72),new Vector2(-24,0));
            Undo.AddComponent<Image>(dialogue).color=new Color(.04f,.04f,.03f,.94f);
            var portrait=Undo.AddComponent<Image>(Make("Portrait",dialogue.transform,true));portrait.preserveAspect=true;Layout(portrait.gameObject,Vector2.zero,new Vector2(.19f,1),new Vector2(12,8),new Vector2(-12,-8));
            var name=Label("SpeakerName",dialogue.transform,font,"",30);Layout(name.gameObject,new Vector2(.2f,.77f),new Vector2(.95f,1),Vector2.zero,new Vector2(0,-12));
            var content=Label("Content",dialogue.transform,font,"",32);Layout(content.gameObject,new Vector2(.2f,.23f),new Vector2(.95f,.77f),Vector2.zero,Vector2.zero);
            var hint=Label("ContinueHint",dialogue.transform,font,"按空白鍵關閉",24);Layout(hint.gameObject,new Vector2(.2f,0),new Vector2(.97f,.23f),new Vector2(0,12),Vector2.zero);hint.alignment=TextAlignmentOptions.Right;
            var promptGo=Make("InteractionPrompt",canvasGo.transform,true);var prompt=Undo.AddComponent<InteractionPromptUI>(promptGo);
            var pi=Undo.AddComponent<Image>(Make("PromptImage",promptGo.transform,true));Layout(pi.gameObject,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(-24,-24),new Vector2(24,24));pi.preserveAspect=true;
            var ps=new SerializedObject(prompt);Reference(ps,"promptImage",pi);ps.FindProperty("worldOffset").vector3Value=new Vector3(0,.7f,0);ps.ApplyModifiedProperties();
            if(UnityEngine.Object.FindFirstObjectByType<EventSystem>()==null){var ev=Make("EventSystem");Undo.AddComponent<EventSystem>(ev);Undo.AddComponent<InputSystemUIInputModule>(ev).AssignDefaultActions();}
            var points=Make("FamilyInteractionPoints");
            var names=new[]{"Mother","Father"};var captions=new[]{"媽媽","爸爸"};var images=new[]{"Assets/image/母.png","Assets/image/父.png"};
            var sentences=new[]{"先把東西放好。我們都在這裡，慢慢來。","先看看四周，別走太遠。有事就回來找我們。"};
            director.interactionPoints=new NewHomeInteractionPoint[2];
            for(int i=0;i<2;i++)
            {
                var point=Make(names[i]+"Interaction",points.transform);point.transform.position=(Vector2)player.transform.position+new Vector2(i==0?-1.6f:1.6f,.8f);
                var marker=Undo.AddComponent<SpriteRenderer>(Make("PlaceholderMarker",point.transform));marker.sprite=AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");marker.color=i==0?new Color(.95f,.75f,.45f):new Color(.45f,.75f,.95f);marker.sortingOrder=3;marker.transform.localScale=Vector3.one*.8f;
                var worldLabel=Undo.AddComponent<TextMeshPro>(Make("Label",point.transform));worldLabel.font=font;worldLabel.text=captions[i]+"\n互動點";worldLabel.fontSize=3;worldLabel.alignment=TextAlignmentOptions.Center;worldLabel.rectTransform.sizeDelta=new Vector2(2,1);worldLabel.transform.localPosition=new Vector3(0,.48f,0);worldLabel.GetComponent<MeshRenderer>().sortingOrder=4;
                var d=Undo.AddComponent<DialogueTextController>(Make(names[i]+"DialogueController",systems.transform));
                var ds=new SerializedObject(d);Reference(ds,"dialogueRoot",dialogue);Reference(ds,"portraitImage",portrait);Reference(ds,"nameText",name);Reference(ds,"contentText",content);Reference(ds,"breathingText",hint);
                var lines=ds.FindProperty("dialogueLines");lines.arraySize=1;var l=lines.GetArrayElementAtIndex(0);l.FindPropertyRelative("speakerName").stringValue=captions[i];l.FindPropertyRelative("speakerPortrait").objectReferenceValue=Sprite(images[i]);l.FindPropertyRelative("content").stringValue=sentences[i];l.FindPropertyRelative("breathingHint").stringValue="按空白鍵關閉";
                ds.FindProperty("onDialogueFinishedBroadcast").stringValue=i==0?quest.motherEvent:quest.fatherEvent;ds.ApplyModifiedProperties();
                director.interactionPoints[i]=Undo.AddComponent<NewHomeInteractionPoint>(point);director.interactionPoints[i].dialogue=d;
            }
            director.player=player;director.opening=opening;director.dialogueRoot=dialogue;director.prompt=prompt;director.promptSprite=Sprite("Assets/image/F.png");
            Undo.RecordObject(opening,"Connect opening finished");UnityEventTools.AddPersistentListener(opening.onOpeningFinished,director.FinishOpening);
            // Give the existing opening title the dedicated font too, avoiding unsupported glyphs.
            foreach(var t in opening.titleGroup.GetComponentsInChildren<TMP_Text>(true)){Undo.RecordObject(t,"Set opening title font");t.font=font;t.text="新家";}
            dialogue.SetActive(false);
            foreach(var obj in systems.GetComponentsInChildren<MonoBehaviour>(true))EditorUtility.SetDirty(obj);
            EditorUtility.SetDirty(opening);EditorSceneManager.MarkSceneDirty(scene);Undo.CollapseUndoOperations(group);Selection.activeGameObject=systems;
            Debug.Log("New Home foundation ready: opening, movement lock, parents, dialogue, objective, boundary and camera.");
        }
        catch {Undo.RevertAllDownToGroup(group);throw;}
    }

    static double start;static int stage;static bool openingLocked;static NewHomeSceneController test;
    [MenuItem("Tools/New Home/Test foundation in Play mode")]
    public static void Test()
    {
        if(!EditorApplication.isPlaying)throw new Exception("Enter Play mode first.");
        test=UnityEngine.Object.FindFirstObjectByType<NewHomeSceneController>();if(test==null)throw new Exception("No foundation.");
        start=EditorApplication.timeSinceStartup;stage=0;openingLocked=!test.openingFinished&&!test.player.enabled;
        File.WriteAllText(Report,"RUNNING");EditorApplication.update-=Check;EditorApplication.update+=Check;
    }
    static void Check()
    {
        if(!EditorApplication.isPlaying){EditorApplication.update-=Check;return;}
        try
        {
            if(EditorApplication.timeSinceStartup-start>20)throw new Exception("Opening or interaction timed out.");
            if(stage==0)
            {
                if(!test.openingFinished||!test.player.enabled)return;
                if(test.opening.fadePanel.alpha!=0)throw new Exception("Opening remains black.");
                test.player.transform.position=test.interactionPoints[0].transform.position;
                test.Interact(test.interactionPoints[0]);
                if(!test.dialogueRoot.activeSelf||test.player.enabled)throw new Exception("Dialogue/lock failed.");
                test.interactionPoints[0].dialogue.EndDialogueAndBroadcast("NEW_HOME_MOTHER_DONE");stage=1;return;
            }
            if(!test.player.enabled)return;
            if(stage==1)
            {
                test.player.transform.position=test.interactionPoints[1].transform.position;
                test.Interact(test.interactionPoints[1]);
                if(!test.dialogueRoot.activeSelf||test.player.enabled)throw new Exception("Father dialogue/lock failed.");
                test.interactionPoints[1].dialogue.EndDialogueAndBroadcast("NEW_HOME_FATHER_DONE");stage=2;return;
            }
            var q=UnityEngine.Object.FindFirstObjectByType<NewHomeQuestController>();
            if(q.CompletedCount!=2)throw new Exception("Quest not completed.");
            File.WriteAllText(Report,"PASS\nOpening finished and faded clear.\nBoth interaction points show dialogue and lock movement.\nMovement restored after dialogue.\nQuest completed 2/2.\nOpening lock observed: "+openingLocked);
            EditorApplication.update-=Check;Debug.Log("New Home foundation smoke test PASS");
        }
        catch(Exception e){EditorApplication.update-=Check;File.WriteAllText(Report,"FAIL\n"+e);Debug.LogException(e);}
    }
}
#endif
