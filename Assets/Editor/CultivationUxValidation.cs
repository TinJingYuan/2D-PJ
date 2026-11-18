using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

// Scoped simulation of changed UX. Does not visit ration or other scenes.
[InitializeOnLoad]
public static class CultivationUxValidation
{
    static bool started;
    static int phase;
    static double began, since, lastTap;
    static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static CultivationUxValidation(){EditorApplication.update+=Tick;}
    [MenuItem("Tools/RedDust/Validate Cultivation UX Polish")]
    static void Run(){var scene=SceneManager.GetActiveScene();if(EditorApplication.isPlayingOrWillChangePlaymode || scene.path!="Assets/Scenes/Cultivation Area.unity" || scene.isDirty)return;SessionState.SetBool("CultivationUXTest",true);started=false;EditorApplication.isPlaying=true;}
    static void Keys(params Key[] keys){if(Keyboard.current!=null)InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(keys));}
    static void Next(int value){Debug.Log($"UX checkpoint {phase}->{value}: C{LaborDayProgress.Count} T{LaborDayProgress.Total(LaborDayProgress.Tilled)} S{LaborDayProgress.Total(LaborDayProgress.Sown)}");phase=value;since=EditorApplication.timeSinceStartup;Keys();}
    static void Move(LaborDayController c,Vector2 pos){var rb=c.player.GetComponent<Rigidbody2D>();if(rb!=null)rb.position=pos;c.player.transform.position=pos;Physics2D.SyncTransforms();}
    static void Tap(Key key){if(EditorApplication.timeSinceStartup-lastTap>.22){Keys(key);lastTap=EditorApplication.timeSinceStartup;}else Keys();}
    static void Require(bool value,string detail){if(!value)throw new Exception(detail);}
    static void Tick()
    {
        if(!EditorApplication.isPlaying || !SessionState.GetBool("CultivationUXTest",false))return;
        if(!started){started=true;phase=0;began=since=EditorApplication.timeSinceStartup;}
        try{
            if(EditorApplication.timeSinceStartup-began>100)throw new Exception($"Timed out at phase {phase}, clearing {LaborDayProgress.Count}, till {LaborDayProgress.Total(LaborDayProgress.Tilled)}, sow {LaborDayProgress.Total(LaborDayProgress.Sown)}, resident {LaborDayProgress.ResidentHeard}, patrol {LaborDayProgress.PatrolHeard}");
            var c=UnityEngine.Object.FindAnyObjectByType<LaborDayController>();if(c==null || c.workSite==null || c.player==null)return;
            var site=c.workSite;var ui=site.presentation;Require(ui!=null,"Presentation missing");
            if(c.InteractionBlocked){if(c.dialogue.IsChoosing)Tap(Key.Digit1);else if(c.GetType().GetField("speech",Private).GetValue(c)!=null)Tap(Key.Space);else Keys();return;}
            float t=(float)(EditorApplication.timeSinceStartup-since);
            if(phase==0){if(!LaborDayProgress.Briefed){Move(c,LaborDayLayout.ForemanPoint);Tap(Key.F);return;}Next(1);}
            else if(phase==1){Move(c,new Vector2(-7,-3));Keys();if(t<.35f)return;Require(ui.promptGroup.alpha<.05f,"Prompt did not hide out of range");Next(2);}
            else if(phase==2){Move(c,site.clearing[0].anchor.position);Keys();if(t<.35f)return;Require(ui.promptGroup.alpha>.9f && ui.actionText.text.Contains("拔除雜草"),"Nearest clearing prompt/fade incorrect");Require(ui.count.text=="0 / 4" && ui.progressGroup.gameObject.activeSelf,"Clearing HUD incorrect");ScreenCapture.CaptureScreenshot("/private/tmp/reddust-ux-clearing.png");Next(3);}
            else if(phase==3){Move(c,site.clearing[0].anchor.position);Keys(Key.F);if(t<.65f)return;Require(LaborDayProgress.Count==1,"Held F repeated clearing");Require(!site.clearing[0].before.activeSelf && site.clearing[0].after.activeSelf,"Clearing before/after incorrect");Require(ui.count.text=="1 / 4","HUD did not update immediately");Next(4);}
            else if(phase==4){Move(c,site.clearing[0].anchor.position);Keys();if(t<.35f)return;Require(ui.promptGroup.alpha<.05f,"Completed target still shows prompt");Next(5);}
            else if(phase==5){if(LaborDayProgress.Count<4){for(int i=0;i<4;i++)if(!LaborDayProgress.Cleared[i]){Move(c,site.clearing[i].anchor.position);Tap(Key.F);return;}}Keys();if(!LaborDayProgress.ResidentHeard)return;Next(6);}
            else if(phase==6){Move(c,site.tilling[0].anchor.position);Keys(Key.F);if(t>.3f && t<.4f)ScreenCapture.CaptureScreenshot("/private/tmp/reddust-ux-tilling.png");if(t<.5f)return;Require(site.HoldProgress>.05f && site.HoldProgress<.8f && LaborDayProgress.Total(LaborDayProgress.Tilled)==0,"Hold progress/threshold incorrect");Require(site.holdBar.activeSelf,"Hold bar missing");Next(7);}
            else if(phase==7){Keys();if(t<.25f)return;Require(site.HoldProgress==0 && !site.holdBar.activeSelf,"Release did not cancel tilling");Next(8);}
            else if(phase==8){Move(c,site.tilling[0].anchor.position);Keys(Key.F);if(t>.4f)Next(9);}
            else if(phase==9){Move(c,new Vector2(-7,-3));Keys(Key.F);if(t<.25f)return;Require(site.HoldProgress==0 && !site.holdBar.activeSelf && LaborDayProgress.Total(LaborDayProgress.Tilled)==0,"Leaving range did not cancel tilling");Next(10);}
            else if(phase==10){Move(c,(site.tilling[0].anchor.position+site.tilling[2].anchor.position)*.5f);Keys(Key.F);if(t<1.85f)return;Require(LaborDayProgress.Total(LaborDayProgress.Tilled)==1,"Overlapping targets processed more than one action");Next(11);}
            else if(phase==11){for(int i=0;i<6;i++)if(!LaborDayProgress.Tilled[i]){Move(c,site.tilling[i].anchor.position);Keys(Key.F);return;}Keys();if(!LaborDayProgress.PatrolHeard)return;Next(12);}
            else if(phase==12){Move(c,site.sowing[0].anchor.position);if(t<.3f || site.FeedbackActive){Keys();return;}Keys(Key.F);if(t<.9f)return;Require(LaborDayProgress.Total(LaborDayProgress.Sown)==1,"Sowing single press count incorrect: "+LaborDayProgress.Total(LaborDayProgress.Sown));Require(!site.sowing[0].before.activeSelf && site.sowing[0].after.activeSelf,"Sowing marks incorrect");Next(13);}
            else if(phase==13){for(int i=0;i<6;i++)if(!LaborDayProgress.Sown[i]){Move(c,site.sowing[i].anchor.position);Tap(Key.F);return;}Keys();Next(14);}
            else if(phase==14){Keys();if(t<1.4f)return;Require(ui.title.text=="回報工作" && !ui.progressGroup.gameObject.activeSelf,"Non-count objective still shows progress");for(int i=0;i<6;i++){Require(!site.tilling[i].before.activeSelf && site.tilling[i].after.activeSelf,"Tilled visual incorrect");Require(!site.sowing[i].before.activeSelf && site.sowing[i].after.activeSelf,"Seed visual incorrect");}ScreenCapture.CaptureScreenshot("/private/tmp/reddust-ux-complete.png");Next(15);}
            else if(phase==15){Keys();if(t<.3f)return;Finish(true,"prompt fade/range/completed exclusion; clearing 4; hold/release/range cancel; nearest selection; till 6; sow 6; HUD and before/after verified. Ration/return not repeated.");}
        }catch(Exception ex){Finish(false,ex.Message);}
    }
    // Temporary UI clones for resolution QA; no Scene assets or game progress are changed.
    [MenuItem("Tools/RedDust/Render Cultivation UX Resolutions")]
    static void RenderResolutions()
    {
        var scene=SceneManager.GetActiveScene();
        if(EditorApplication.isPlayingOrWillChangePlaymode || scene.path!="Assets/Scenes/Cultivation Area.unity" || scene.isDirty)return;
        var original=UnityEngine.Object.FindAnyObjectByType<CultivationPresentation>();
        if(original==null)return;
        foreach(var size in new[]{new Vector2Int(1920,1080),new Vector2Int(1600,1000),new Vector2Int(1280,720)})
        {
            GameObject copy=null, cameraObject=null;RenderTexture texture=null;Texture2D png=null;
            var previous=RenderTexture.active;
            try{
                copy=UnityEngine.Object.Instantiate(original.canvas.gameObject);copy.hideFlags=HideFlags.HideAndDontSave;
                foreach(var tr in copy.GetComponentsInChildren<Transform>(true))tr.gameObject.layer=31;
                var ui=copy.GetComponent<CultivationPresentation>();ui.enabled=false;
                var scaler=copy.GetComponent<UnityEngine.UI.CanvasScaler>();scaler.enabled=false;
                cameraObject=new GameObject("Temporary UI QA camera");cameraObject.hideFlags=HideFlags.HideAndDontSave;
                var camera=cameraObject.AddComponent<Camera>();camera.orthographic=true;camera.orthographicSize=5;camera.transform.position=new Vector3(0,0,-10);camera.cullingMask=1<<31;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.25f,.23f,.18f);
                texture=new RenderTexture(size.x,size.y,24);camera.targetTexture=texture;
                var canvas=copy.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;canvas.scaleFactor=Mathf.Sqrt((size.x/1920f)*(size.y/1080f));
                ui.hudGroup.alpha=ui.promptGroup.alpha=1;ui.completionGroup.alpha=0;
                ui.title.text="翻土作業";ui.chapter.text="聚落生活／集體勞動";ui.description.text="靠近土塊，按住 F 直到進度條滿。";ui.count.text="2 / 6";ui.progressGroup.gameObject.SetActive(true);ui.objectiveFill.fillAmount=2f/6;
                ui.promptPanel.anchoredPosition=new Vector2(0,-40);ui.keyBox.sizeDelta=new Vector2(82,34);ui.keyText.text="按住 F";ui.actionText.text="翻土";ui.actionText.rectTransform.offsetMin=new Vector2(106,0);
                var hold=copy.transform.Find("TargetPrompt/TillingProgress");hold.gameObject.SetActive(true);hold.Find("Fill").GetComponent<UnityEngine.UI.Image>().fillAmount=.5f;
                Canvas.ForceUpdateCanvases();
                foreach(var text in copy.GetComponentsInChildren<TMPro.TMP_Text>()){
                    text.ForceMeshUpdate();
                    var ink=text.textBounds;var rect=text.rectTransform.rect;
                    if(text.text.Length>0 && (ink.min.x<rect.xMin-1 || ink.max.x>rect.xMax+1 || ink.min.y<rect.yMin-1 || ink.max.y>rect.yMax+1))throw new Exception("Visible glyphs exceed bounds at "+size+": "+text.name);
                }
                camera.Render();RenderTexture.active=texture;png=new Texture2D(size.x,size.y,TextureFormat.RGBA32,false);png.ReadPixels(new Rect(0,0,size.x,size.y),0,0);png.Apply();
                File.WriteAllBytes($"/private/tmp/reddust-ux-ui-{size.x}x{size.y}.png",png.EncodeToPNG());
                Debug.Log($"CULTIVATION UX UI RENDER: {size.x}x{size.y}; actual UGUI, text fits; no Scene saved.");
            }catch(Exception ex){Debug.LogError("CULTIVATION UX UI RENDER FAIL: "+ex.Message);}
            finally{RenderTexture.active=previous;if(cameraObject!=null)UnityEngine.Object.DestroyImmediate(cameraObject);if(copy!=null)UnityEngine.Object.DestroyImmediate(copy);if(texture!=null)UnityEngine.Object.DestroyImmediate(texture);if(png!=null)UnityEngine.Object.DestroyImmediate(png);}
        }
    }
    static void Finish(bool pass,string detail){Keys();SessionState.SetBool("CultivationUXTest",false);Debug.Log((pass?"CULTIVATION UX PASS: ":"CULTIVATION UX FAIL: ")+detail);EditorApplication.isPlaying=false;}
}
