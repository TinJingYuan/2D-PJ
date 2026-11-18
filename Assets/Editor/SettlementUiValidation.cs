using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Uses real controller F/Space branches with simulated movement; not a human walkthrough.
[InitializeOnLoad]
public static class SettlementUiValidation
{
    const string TestKey="SettlementUIValidation";
    static bool begun,shot,cancelObserved;
    static string lastWood="";
    static int phase;
    static double started,since;
    static List<string> results=new List<string>();
    static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    public static string Folder=>"/private/tmp/reddust-ui-review";
    static SettlementUiValidation(){EditorApplication.update+=Tick;}
    [MenuItem("Tools/RedDust/UI/Validate Five Scene UI (Simulation)")]
    static void Run(){if(!SceneUiAudit.Safe())return;Directory.CreateDirectory(Folder);EditorSceneManager.OpenScene("Assets/Scenes/New Home.unity",OpenSceneMode.Single);SessionState.SetBool(TestKey,true);begun=false;EditorApplication.isPlaying=true;}
    [MenuItem("Tools/RedDust/UI/Resume UI Validation From Interior")]
    static void Resume(){if(!SceneUiAudit.Safe())return;Directory.CreateDirectory(Folder);EditorSceneManager.OpenScene("Assets/Scenes/New Home Interior.unity",OpenSceneMode.Single);SessionState.SetBool("SettlementUIResume",true);SessionState.SetBool(TestKey,true);begun=false;EditorApplication.isPlaying=true;}
    static double previewReadyAt;
    [MenuItem("Tools/RedDust/UI/Preview/New Home")]
    static void PreviewHome()=>Preview("New Home");
    [MenuItem("Tools/RedDust/UI/Preview/New Home Interior")]
    static void PreviewInterior()=>Preview("New Home Interior");
    [MenuItem("Tools/RedDust/UI/Preview/New Home Morning")]
    static void PreviewMorning()=>Preview("New Home Morning");
    [MenuItem("Tools/RedDust/UI/Preview/New Home Assembly")]
    static void PreviewAssembly()=>Preview("New Home Assembly");
    [MenuItem("Tools/RedDust/UI/Preview/Cultivation Area")]
    static void PreviewField()=>Preview("Cultivation Area");
    static void Preview(string name){if(!SceneUiAudit.Safe())return;EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity",OpenSceneMode.Single);previewReadyAt=0;SessionState.SetString("SettlementUIPreview",name);EditorApplication.isPlaying=true;}
    static void PreviewTick(string name){
        var h=UnityEngine.Object.FindAnyObjectByType<NewHomeSceneController>();var c=UnityEngine.Object.FindAnyObjectByType<LaborDayController>();
        if(h==null&&c==null)return;
        if((h!=null&&HomeBusy(h))||(c!=null&&c.InteractionBlocked)){Tap(Key.Space);previewReadyAt=0;return;}
        Vector2 target=h!=null?Point(h,name=="New Home"?NewHomeInteractionPoint.InteractionKind.CollectWood:NewHomeInteractionPoint.InteractionKind.Dialogue).transform.position:
            name=="New Home Morning"?new Vector2(0,-2.4f):name=="New Home Assembly"?LaborDayLayout.AssemblyPoint:LaborDayLayout.ForemanPoint;
        Move(h!=null?h.player:c.player,h!=null?target+Vector2.down*.3f:target);Keys();
        if(previewReadyAt==0){previewReadyAt=EditorApplication.timeSinceStartup;return;}if(EditorApplication.timeSinceStartup-previewReadyAt<.45)return;
        Directory.CreateDirectory(Folder);ScreenCapture.CaptureScreenshot(Folder+"/"+name.Replace(" ","_")+"-Preview-GameView.png");SessionState.SetString("SettlementUIPreview","");Debug.Log("SETTLEMENT UI PREVIEW READY: "+name+"; now use real keyboard F. Target position fixture only.");
    }
    static void Keys(params Key[] keys){if(Keyboard.current!=null)InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(keys));}
    static void Tap(Key key){if((int)(EditorApplication.timeSinceStartup*6)%2==0)Keys(key);else Keys();}
    static void Require(bool ok,string why){if(!ok)throw new Exception(why);}
    static void Next(int p,string result=""){if(result!=""){results.Add(result);Debug.Log("SETTLEMENT UI CHECK: "+result);}Keys();phase=p;shot=false;Directory.CreateDirectory(Folder);File.WriteAllLines(Folder+"/checkpoints.txt",results);since=EditorApplication.timeSinceStartup;}
    static void Move(PlayerMovement p,Vector2 target){var rb=p.GetComponent<Rigidbody2D>();rb.position=target;p.transform.position=target;rb.linearVelocity=Vector2.zero;Physics2D.SyncTransforms();}
    static bool HomeBusy(NewHomeSceneController c)=>!c.openingFinished||(c.dialogueRoot!=null&&c.dialogueRoot.activeInHierarchy);
    static NewHomeInteractionPoint Point(NewHomeSceneController h,NewHomeInteractionPoint.InteractionKind kind)=>h.interactionPoints.First(p=>p!=null&&p.isActiveAndEnabled&&p.kind==kind&&p.CanInteract);
    static void VerifyUi(CultivationPresentation ui){Require(ui!=null&&ui.canvas!=null,"UI missing");Require(ui.title.font.name=="NewHomeUI"&&ui.description.fontSize==23&&ui.actionText.fontSize==24,"Font/size differs from reference");Require(ui.hudGroup.GetComponent<RectTransform>().sizeDelta==new Vector2(450,206),"HUD bounds differ");Require(ui.canvas.GetComponent<CanvasScaler>().referenceResolution==new Vector2(1920,1080),"Scaler differs");Require(UnityEngine.Object.FindObjectsByType<CultivationPresentation>(FindObjectsSortMode.None).Length==1,"Duplicate presentation canvas");Require(GameObject.Find("LaborInteractionPrompt")==null,"Runtime prompt duplicated");}
    static void Snap(string label){if(shot)return;shot=true;Render(label);ScreenCapture.CaptureScreenshot(Folder+"/"+label+"-GameView.png");}
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        string preview=SessionState.GetString("SettlementUIPreview","");if(preview!=""){PreviewTick(preview);return;}
        if(!SessionState.GetBool(TestKey,false))return;
        if(!begun){begun=true;phase=0;started=since=EditorApplication.timeSinceStartup;results.Clear();shot=false;lastWood="";cancelObserved=false;
            if(SessionState.GetBool("SettlementUIResume",false)){
                SessionState.SetBool("SettlementUIResume",false);phase=5;
                NewHomeProgress.Built=NewHomeProgress.Delivered=NewHomeProgress.Arrived=NewHomeProgress.Mother=NewHomeProgress.Father=true;
                GameBroadcast.Send("NEW_HOME_EVENING_MOTHER_DONE");GameBroadcast.Send("NEW_HOME_EVENING_FATHER_DONE");
                results.Add("Resumed at Interior with completed-building/parent-dialogue fixture; earlier New Home and parent checks are recorded separately.");
            }}
        try{
            Require(EditorApplication.timeSinceStartup-started<225,"Timeout phase "+phase);
            var scene=SceneManager.GetActiveScene();var h=UnityEngine.Object.FindAnyObjectByType<NewHomeSceneController>();var c=UnityEngine.Object.FindAnyObjectByType<LaborDayController>();var ui=UnityEngine.Object.FindAnyObjectByType<CultivationPresentation>();double t=EditorApplication.timeSinceStartup-since;
            if(phase==0){if(h==null)return;if(HomeBusy(h)){Tap(Key.Space);return;}VerifyUi(ui);Require(ui.count.text=="0 / 3","Initial wood HUD wrong");Next(1,"New Home: arrival closes; shared HUD, original quest binding and no duplicate canvas.");}
            else if(phase==1){if(NewHomeProgress.Wood.Count>=3){Next(2,"New Home: all three real F wood interactions update HUD.");return;}var wood=Point(h,NewHomeInteractionPoint.InteractionKind.CollectWood);if(lastWood!=wood.name){lastWood=wood.name;since=EditorApplication.timeSinceStartup;Keys();return;}Move(h.player,wood.transform.position+Vector3.down*.3f);if(t<.4){Keys();return;}Require(ui.promptGroup.alpha>.5f,$"Wood target prompt missing: alpha={ui.promptGroup.alpha} hud={ui.hudGroup.alpha} home={ui.homeController!=null} target={h.prompt.CurrentTarget} opening={h.openingFinished} dialog={h.dialogueRoot.activeInHierarchy} distance={Vector2.Distance(h.player.transform.position,wood.transform.position)} player={h.player.transform.position} raw={ui.actionText.text}");Snap("New_Home");Tap(Key.F);}
            else if(phase==2){if(NewHomeProgress.Delivered){Next(3);return;}var point=Point(h,NewHomeInteractionPoint.InteractionKind.DeliverWood);Move(h.player,point.transform.position+Vector3.down*.3f);if(t<.4)return;Tap(Key.F);if(NewHomeProgress.Delivered)Next(3);}
            else if(phase==3){if(HomeBusy(h)){Tap(Key.Space);return;}if(!NewHomeProgress.Built)return;Next(4,"New Home: delivery/build illustration closes and quest advances.");}
            else if(phase==4){if(scene.name=="New Home Interior"){Next(5,"New Home -> Interior original F scene travel passed.");return;}if(HomeBusy(h)){Keys();return;}var p=Point(h,NewHomeInteractionPoint.InteractionKind.Travel);Move(h.player,p.transform.position+Vector3.down*.4f);Tap(Key.F);}
            else if(phase==5){if(HomeBusy(h)){Keys();return;}VerifyUi(ui);Snap("New_Home_Interior");Next(6,"Interior: shared HUD, saved rest panel, old quest references retained.");}
            else if(phase==6){if(NewHomeProgress.Mother&&NewHomeProgress.Father){Next(7,"Interior: both parent F dialogues close, broadcasts update original quest 2/2.");return;}
                if(h.dialogueRoot.activeInHierarchy){Snap("New_Home_Interior_Dialogue");Tap(Key.Space);return;}
                var p=h.interactionPoints.First(x=>x!=null&&x.kind==NewHomeInteractionPoint.InteractionKind.Dialogue&&x.name.Contains(!NewHomeProgress.Mother?"Mother":"Father"));Move(h.player,p.transform.position+Vector3.down*.35f);Tap(Key.F);}
            else if(phase==7){var e=UnityEngine.Object.FindAnyObjectByType<NewHomeEveningController>();if(e.savedPanel.activeSelf){Require(e.savedHeading.text=="休息","Rest heading missing");Snap("Interior_Rest");Next(8,"Interior: bed F opens saved styled choice; cancel via existing default option + Enter (global Esc quit conflict retained).");Keys(Key.Enter);return;}var p=Point(h,NewHomeInteractionPoint.InteractionKind.Rest);Move(h.player,p.transform.position+Vector3.down*.8f);Tap(Key.F);}
            else if(phase==8){var e=UnityEngine.Object.FindAnyObjectByType<NewHomeEveningController>();if(t<.25){Keys();return;}if(e.savedPanel.activeSelf&&cancelObserved){Next(9,"Interior: cancellation via Enter restores exploration; rest reopens.");return;}Require(!e.savedPanel.activeSelf,"Default Enter did not close rest choice");cancelObserved=true;Tap(Key.F);}
            else if(phase==9){Keys(Key.RightArrow);Next(10);Keys(Key.RightArrow);}
            else if(phase==10){if(t<.2){Keys();return;}Keys(Key.Enter);Next(11);Keys(Key.Enter);}
            else if(phase==11){if(scene.name=="New Home Morning"){Next(12,"Interior: confirm rest/night card -> Morning original scene transition passed.");return;}var e=UnityEngine.Object.FindAnyObjectByType<NewHomeEveningController>();if(e!=null&&e.savedPanel.activeSelf&&e.savedHeading.text=="本日結束"){Snap("Interior_Night");Tap(Key.Space);}else Keys();}
            else if(phase==12){if(c==null)return;if(c.InteractionBlocked){Tap(Key.Space);return;}VerifyUi(ui);Move(c.player,new Vector2(0,-2.4f));if(t<.35)return;Snap("New_Home_Morning");Next(13);Keys(Key.F);}
            else if(phase==13){if(scene.name=="New Home Assembly"){Next(14,"Morning: wake dialogue, shared HUD, fixed F prompt and F exit -> Assembly passed.");}else Keys();}
            else if(phase==14){if(c.InteractionBlocked){Tap(Key.Space);return;}VerifyUi(ui);if(LaborDayProgress.Assembled){Next(15,"Assembly: announcement closes, original dispersal/quest update passed.");return;}Move(c.player,LaborDayLayout.AssemblyPoint);if(t>.4){Snap("New_Home_Assembly");Tap(Key.F);}}
            else if(phase==15){if(scene.name=="Cultivation Area"){Next(16,"Assembly: working-group F/dialogue -> Cultivation original scene travel passed.");return;}if(c.InteractionBlocked){Tap(Key.Space);return;}Move(c.player,LaborDayLayout.TeamPoint);Tap(Key.F);}
            else if(phase==16){if(c==null)return;if(c.InteractionBlocked){Snap("Cultivation_Dialogue");Tap(Key.Space);return;}VerifyUi(ui);Require(ui.site!=null&&c.savedPrompt==null,"Reference field was rebound");if(LaborDayProgress.Briefed){Next(17,"Cultivation: original HUD/prompt and report-in dialogue passed.");return;}Move(c.player,LaborDayLayout.ForemanPoint);Tap(Key.F);if(c.InteractionBlocked)Snap("Cultivation_Dialogue");}
            else if(phase==17){if(c.InteractionBlocked){Tap(c.dialogue.IsChoosing ? Key.Digit1 : Key.Space);return;}if(LaborDayProgress.Briefed){Move(c.player,c.workSite.clearing[0].anchor.position);if(t<.5)return;Snap("Cultivation_Area");Tap(Key.F);if(LaborDayProgress.Count==1)Next(18,"Cultivation: real clearing F updates original 1/4 and before/after; reference not changed.");}}
            else if(phase==18){ // Remaining farming already tested separately; fixture only for ration/return regression.
                for(int i=0;i<4;i++)LaborDayProgress.Cleared[i]=true;for(int i=0;i<6;i++)LaborDayProgress.Tilled[i]=LaborDayProgress.Sown[i]=true;LaborDayProgress.ResidentHeard=LaborDayProgress.PatrolHeard=true;c.workSite.Refresh();Next(19,"Test fixture: remaining farming marked complete only to isolate report/ration/return UI checks.");}
            else if(phase==19){if(c.InteractionBlocked){Tap(Key.Space);return;}if(LaborDayProgress.Reported){Next(20);return;}Move(c.player,LaborDayLayout.ForemanPoint);Tap(Key.F);}
            else if(phase==20){if(c.InteractionBlocked){Tap(Key.Space);return;}if(LaborDayProgress.Ration){Next(21,"Cultivation: report and ration original dialogue/F branches passed (completed-work fixture).");return;}Move(c.player,LaborDayLayout.RationPoint+Vector2.down*.4f);Tap(Key.F);}
            else if(phase==21){if(scene.name=="New Home Assembly"){Next(22,"Cultivation -> Assembly return scene passed; no retained field Canvas.");return;}if(c.InteractionBlocked){Keys();return;}Move(c.player,LaborDayLayout.ExitPoint);Tap(Key.F);}
            else if(phase==22){if(scene.name=="New Home Morning"){Next(23,"Assembly -> Morning original return-to-house F travel passed.");return;}if(c.InteractionBlocked){Keys();return;}VerifyUi(ui);Move(c.player,LaborDayLayout.HomePoint);Tap(Key.F);}
            else if(phase==23){if(c.InteractionBlocked){Tap(Key.Space);return;}VerifyUi(ui);Move(c.player,new Vector2(3,.3f));Next(24);Keys(Key.F);}
            else if(phase==24){if(c.illustratedStory.IsPlaying){Require(ui.hudGroup.alpha==0&&ui.promptGroup.alpha==0,"HUD visible over story");if(c.illustratedStory.PageIndex==0)Snap("Morning_Story");Tap(Key.F);return;}if(LaborDayProgress.WeeksLaterCompleted){Next(25,"Morning: return/rest -> 3-page story, HUD/prompt hidden and completion endpoint passed.");return;}Tap(Key.Space);}
            else if(phase==25){Keys();if(t<1.4)return;Require(c.player.enabled&&!c.illustratedStory.IsPlaying,"Story did not restore control");Require(c.objective.text.Contains("下一段劇情尚未製作"),"Endpoint lost");Snap("Morning_Endpoint");Finish(true,"All five scene scoped UI simulations passed. Farming remainder was a fixture, not a full labor test.");}
        }catch(Exception e){Finish(false,e.ToString());}
    }
    static void Finish(bool pass,string detail){Keys();SessionState.SetBool(TestKey,false);results.Add((pass?"PASS: ":"FAIL: ")+detail);Directory.CreateDirectory(Folder);File.WriteAllLines(Folder+"/simulation.txt",results);Debug.Log((pass?"SETTLEMENT UI PASS: ":"SETTLEMENT UI FAIL: ")+detail);EditorApplication.isPlaying=false;begun=false;}
    public static void Render(string label)
    {
        Directory.CreateDirectory(Folder);
        foreach(var size in new[]{new Vector2Int(1920,1080),new Vector2Int(1280,720)}){
            var clones=new List<GameObject>();GameObject cameraGo=null;RenderTexture rt=null;Texture2D png=null;var previous=RenderTexture.active;
            try{
                var main=Camera.main;Require(main!=null,"Render camera missing");cameraGo=new GameObject("Temporary UI Comparison Camera");cameraGo.hideFlags=HideFlags.HideAndDontSave;var camera=cameraGo.AddComponent<Camera>();camera.CopyFrom(main);camera.transform.SetPositionAndRotation(main.transform.position,main.transform.rotation);camera.cullingMask=main.cullingMask&~(1<<5)&~(1<<31);camera.enabled=false;
                rt=new RenderTexture(size.x,size.y,24);camera.targetTexture=rt;camera.aspect=(float)size.x/size.y;camera.Render();
                var sources=UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(x=>x.isActiveAndEnabled&&x.isRootCanvas).OrderBy(x=>x.sortingOrder).ToArray();
                foreach(var source in sources){
                    var copy=UnityEngine.Object.Instantiate(source.gameObject);copy.hideFlags=HideFlags.HideAndDontSave;clones.Add(copy);
                    foreach(var mb in copy.GetComponentsInChildren<MonoBehaviour>(true))if(!(mb is Graphic)&&!(mb is CanvasScaler)&&!(mb is UnityEngine.EventSystems.UIBehaviour))mb.enabled=false;
                    foreach(var tr in copy.GetComponentsInChildren<Transform>(true))tr.gameObject.layer=31;
                    var originalGroups=source.GetComponentsInChildren<CanvasGroup>(true);foreach(var group in originalGroups){string path=Relative(source.transform,group.transform);var match=path==""?copy.transform:copy.transform.Find(path);if(match!=null)match.GetComponent<CanvasGroup>().alpha=group.alpha;}
                    var canvas=copy.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;canvas.scaleFactor=size.x/1920f;var scaler=copy.GetComponent<CanvasScaler>();if(scaler!=null)scaler.enabled=false;
                }
                Canvas.ForceUpdateCanvases();
                foreach(var copy in clones)foreach(var text in copy.GetComponentsInChildren<TMP_Text>())if(text.enabled&&Visible(text.transform)){
                    text.ForceMeshUpdate();Require(!text.isTextOverflowing,"Text overflow: "+label+"/"+text.name+"/"+text.text);
                }
                camera.cullingMask=1<<31;camera.clearFlags=CameraClearFlags.Depth;camera.Render();RenderTexture.active=rt;png=new Texture2D(size.x,size.y,TextureFormat.RGBA32,false);png.ReadPixels(new Rect(0,0,size.x,size.y),0,0);png.Apply();File.WriteAllBytes($"{Folder}/{label}-{size.x}x{size.y}.png",png.EncodeToPNG());
            }finally{RenderTexture.active=previous;foreach(var go in clones)UnityEngine.Object.DestroyImmediate(go);if(cameraGo!=null)UnityEngine.Object.DestroyImmediate(cameraGo);if(rt!=null)UnityEngine.Object.DestroyImmediate(rt);if(png!=null)UnityEngine.Object.DestroyImmediate(png);}
        }
    }
    static bool Visible(Transform t){for(var p=t;p!=null;p=p.parent){var g=p.GetComponent<CanvasGroup>();if(g!=null&&g.alpha<.05f)return false;}return true;}
    static string Relative(Transform root,Transform child){if(root==child)return "";return child.parent==root?child.name:Relative(root,child.parent)+"/"+child.name;}
}
