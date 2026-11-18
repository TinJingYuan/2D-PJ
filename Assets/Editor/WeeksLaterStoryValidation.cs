using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Focused simulation; seeds a completed labor day, never claims full labor playthrough.
[InitializeOnLoad]
public static class WeeksLaterStoryValidation
{
    const string KeyName="WeeksLaterValidation";
    static bool initialized;
    static int phase, events;
    static double began, since;
    static Vector3 lockedPosition;
    static WeeksLaterStoryValidation(){EditorApplication.update+=Tick;}
    [MenuItem("Tools/RedDust/Story/Validate Weeks Later (Simulation)")]
    static void Run(){if(!Ready())return;SessionState.SetBool(KeyName,true);initialized=false;EditorApplication.isPlaying=true;}
    [MenuItem("Tools/RedDust/Story/Preview From Rest (Play Mode)")]
    static void Preview(){if(!Ready())return;SessionState.SetBool("WeeksLaterPreview",true);EditorApplication.isPlaying=true;}
    static bool Ready(){var s=SceneManager.GetActiveScene();return !EditorApplication.isPlayingOrWillChangePlaymode&&!s.isDirty&&s.path==WeeksLaterStorySetup.ScenePath;}
    static void Keys(params Key[] keys){if(Keyboard.current!=null)InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(keys));}
    static void Tap(Key key){if((int)(EditorApplication.timeSinceStartup*6)%2==0)Keys(key);else Keys();}
    static void Require(bool ok,string message){if(!ok)throw new Exception(message);}
    static void Next(int p){Keys();phase=p;since=EditorApplication.timeSinceStartup;}
    static void Seed(LaborDayController c){LaborDayProgress.Woke=LaborDayProgress.Assembled=LaborDayProgress.Briefed=LaborDayProgress.Reported=LaborDayProgress.Ration=true;LaborDayProgress.ResidentHeard=LaborDayProgress.PatrolHeard=true;for(int i=0;i<4;i++)LaborDayProgress.Cleared[i]=true;for(int i=0;i<6;i++)LaborDayProgress.Tilled[i]=LaborDayProgress.Sown[i]=true;var rb=c.player.GetComponent<Rigidbody2D>();rb.position=new Vector2(3,.3f);c.player.transform.position=rb.position;Physics2D.SyncTransforms();}
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        bool preview=SessionState.GetBool("WeeksLaterPreview",false);
        if(!preview&&!SessionState.GetBool(KeyName,false))return;
        var c=UnityEngine.Object.FindAnyObjectByType<LaborDayController>();if(c==null||c.illustratedStory==null)return;
        if(preview){if(c.InteractionBlocked){Tap(Key.Space);return;}Keys();Seed(c);SessionState.SetBool("WeeksLaterPreview",false);Debug.Log("STORY PREVIEW: seeded completed workday; use F at bed, Space for original rest dialogue, then Space for story. Not a full labor test.");return;}
        if(!initialized){initialized=true;phase=events=0;began=since=EditorApplication.timeSinceStartup;}
        try{
            Require(EditorApplication.timeSinceStartup-began<55,"Timeout at phase "+phase);
            var p=c.illustratedStory;double t=EditorApplication.timeSinceStartup-since;
            if(phase==0){if(c.InteractionBlocked){Tap(Key.Space);return;}Seed(c);p.onCompleted.AddListener(()=>events++);Next(1);}
            else if(phase==1){if(t<.25)return;Keys(Key.F);Next(2);Keys(Key.F);}
            else if(phase==2){Keys(Key.Space,Key.F);if(!p.IsPlaying)return;lockedPosition=c.player.transform.position;Next(3);Keys(Key.F);}
            else if(phase==3){Keys(Key.Space,Key.W);if(t<1.1)return;Require(p.PageIndex==0,"Opening held Space skipped page one");Require(!c.player.enabled&&!c.player.GetComponent<Rigidbody2D>().simulated,"World controls not locked");Require(Vector3.Distance(c.player.transform.position,lockedPosition)<.01f,"Player moved during story");Require(!p.Play(c.weeksLaterStory,0,null,null),"Duplicate playback accepted");ScreenCapture.CaptureScreenshot("/private/tmp/reddust-weeks-page1.png");Next(4);}
            else if(phase==4){if(t<.2)return;Keys(Key.Space);Next(5);Keys(Key.Space);}
            else if(phase==5){Keys(Key.Space);if(t<1)return;Require(p.PageIndex==1,"Held Space skipped/repeated second page");Require(LaborDayProgress.WeeksLaterPage==1,"Page progress missing");Next(6);SceneManager.LoadScene("New Home Morning");}
            else if(phase==6){Keys();if(!p.IsPlaying||t<1.8)return;Require(p.PageIndex==1&&!LaborDayProgress.WeeksLaterCompleted,"Reload did not resume second page");p.onCompleted.AddListener(()=>events++);ScreenCapture.CaptureScreenshot("/private/tmp/reddust-weeks-page2.png");Next(7);}
            else if(phase==7){if(t<.2)return;Keys(Key.Space);Next(8);Keys(Key.Space);}
            else if(phase==8){Keys();if(t<.9)return;Require(p.PageIndex==2&&p.IsPlaying,"Third page missing");Require(p.narration.text==c.weeksLaterStory.pages[2].narration,"Narration mismatch");ScreenCapture.CaptureScreenshot("/private/tmp/reddust-weeks-page3.png");Next(9);}
            else if(phase==9){Keys(Key.Space);if(t<1)return;Require(p.IsPlaying&&!LaborDayProgress.WeeksLaterCompleted,"Closing Space passed through before release");Next(10);}
            else if(phase==10){Keys();if(t<1.5)return;Require(!p.IsPlaying&&LaborDayProgress.WeeksLaterCompleted&&LaborDayProgress.Finished,"Completion flags missing");Require(c.player.enabled&&c.player.GetComponent<Rigidbody2D>().simulated,"Movement not restored");Require(events==1,"Completion fired more than once");Next(11);SceneManager.LoadScene("New Home Morning");}
            else if(phase==11){Keys(Key.F);if(t<1.8)return;Require(!p.IsPlaying&&LaborDayProgress.WeeksLaterCompleted,"Completed story replayed");Require(c.player.enabled,"Reload endpoint locked movement");Require(c.objective.text.Contains("下一段劇情尚未製作"),"Safe endpoint missing");Finish(true,"real rest branch, 3 pages, held/opening/closing F, movement lock/restore, duplicate rejection, mid-story reload/resume, one completion, completed reload endpoint passed. Completed-workday fixture; not full labor playthrough.");}
        }catch(Exception e){Finish(false,e.ToString());}
    }
    static void Finish(bool success,string message){Keys();SessionState.SetBool(KeyName,false);Debug.Log((success?"WEEKS STORY PASS: ":"WEEKS STORY FAIL: ")+message);EditorApplication.isPlaying=false;initialized=false;}
    [MenuItem("Tools/RedDust/Story/Render Story Resolutions")]
    static void Render()
    {
        if(!Ready())return;
        var original=UnityEngine.Object.FindAnyObjectByType<IllustratedStoryPlayer>();
        var controller=UnityEngine.Object.FindAnyObjectByType<LaborDayController>();if(original==null||controller==null)return;
        foreach(var size in new[]{new Vector2Int(1920,1080),new Vector2Int(1600,900),new Vector2Int(1280,720)}){
            GameObject copy=null,camObject=null;RenderTexture rt=null;Texture2D png=null;var previous=RenderTexture.active;
            try{
                copy=UnityEngine.Object.Instantiate(original.gameObject);copy.hideFlags=HideFlags.HideAndDontSave;var p=copy.GetComponent<IllustratedStoryPlayer>();p.enabled=false;
                foreach(var tr in copy.GetComponentsInChildren<Transform>(true))tr.gameObject.layer=31;
                p.surface.alpha=1;p.narration.text=controller.weeksLaterStory.pages[2].narration;p.illustration.sprite=controller.weeksLaterStory.pages[2].illustration;
                copy.GetComponent<CanvasScaler>().enabled=false;
                camObject=new GameObject("Temporary Story QA Camera");camObject.hideFlags=HideFlags.HideAndDontSave;
                var camera=camObject.AddComponent<Camera>();camera.orthographic=true;camera.transform.position=new Vector3(0,0,-10);camera.cullingMask=1<<31;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;
                rt=new RenderTexture(size.x,size.y,24);camera.targetTexture=rt;var canvas=copy.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;canvas.scaleFactor=size.x/1920f;
                Canvas.ForceUpdateCanvases();
                foreach(var text in copy.GetComponentsInChildren<TMP_Text>()){
                    text.ForceMeshUpdate();Require(!text.isTextOverflowing,"Overflow: "+text.name);
                    for(int i=0;i<text.textInfo.characterCount;i++){var ch=text.textInfo.characterInfo[i];if(!char.IsWhiteSpace(ch.character))Require(ch.textElement!=null&&ch.textElement.unicode==ch.character,"Missing/substituted Chinese glyph: "+ch.character);}
                }
                camera.Render();RenderTexture.active=rt;png=new Texture2D(size.x,size.y,TextureFormat.RGBA32,false);png.ReadPixels(new Rect(0,0,size.x,size.y),0,0);png.Apply();File.WriteAllBytes($"/private/tmp/reddust-weeks-{size.x}x{size.y}.png",png.EncodeToPNG());
                Debug.Log($"WEEKS UI RENDER PASS: {size.x}x{size.y}; actual UGUI render, text fits, exact glyphs. Not human playtest.");
            }catch(Exception e){Debug.LogError("WEEKS UI RENDER FAIL: "+e.ToString());}
            finally{RenderTexture.active=previous;if(copy!=null)UnityEngine.Object.DestroyImmediate(copy);if(camObject!=null)UnityEngine.Object.DestroyImmediate(camObject);if(rt!=null)UnityEngine.Object.DestroyImmediate(rt);if(png!=null)UnityEngine.Object.DestroyImmediate(png);}
        }
    }
}
