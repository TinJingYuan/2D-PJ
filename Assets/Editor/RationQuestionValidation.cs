using System;
using System.IO;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
public static class RationQuestionValidation
{
    const string RunKey="RationQuestionValidation",PreviewKey="RationQuestionPreview",CaptureKey="RationArtCapture";
    static int phase,page,line,completions;static double since,start;static bool initialized;static Vector3 position;
    static readonly System.Text.StringBuilder report=new System.Text.StringBuilder();
    static RationQuestionValidation(){EditorApplication.update+=Tick;}
    static bool Ready()=>!EditorApplication.isPlayingOrWillChangePlaymode&&!SceneManager.GetActiveScene().isDirty&&SceneManager.GetActiveScene().path==WeeksLaterStorySetup.ScenePath;
    [MenuItem("Tools/RedDust/Story/Validate Parents Ration Question")]
    static void Run(){if(!Ready())return;initialized=false;SessionState.SetBool(RunKey,true);EditorApplication.isPlaying=true;}
    [MenuItem("Tools/RedDust/Story/Preview Parents Ration Question")]
    static void Preview(){if(!Ready())return;SessionState.SetBool(PreviewKey,true);EditorApplication.isPlaying=true;}
    [MenuItem("Tools/RedDust/Story/Capture Current Ration Game View")]
    static void Capture(){if(!EditorApplication.isPlaying)return;var c=UnityEngine.Object.FindAnyObjectByType<LaborDayController>();var p=c!=null?c.illustratedStory:null;if(p==null||!p.IsPlaying)return;Directory.CreateDirectory("/private/tmp/reddust-ration-art-review");ScreenCapture.CaptureScreenshot($"/private/tmp/reddust-ration-art-review/manual-page{p.PageIndex+1}-line{p.LineIndex+1}.png");Debug.Log("RATION ACTUAL GAME VIEW CAPTURE: "+(p.PageIndex+1));}
    static void Keys(params Key[] keys){if(Keyboard.current!=null)InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(keys));}
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    static void Next(int p){Keys();phase=p;since=EditorApplication.timeSinceStartup;}
    static void Seed(){LaborDayProgress.Woke=LaborDayProgress.Ration=LaborDayProgress.Finished=true;LaborDayProgress.WeeksLaterCompleted=true;}
    static void Reload(){SceneManager.LoadScene("New Home Morning");}
    static void AssertFrame(LaborDayController c,int expectedPage,int expectedLine)
    {
        var p=c.illustratedStory;var data=c.rationQuestionStory.pages[expectedPage];
        Check(p.IsPlaying&&p.PageIndex==expectedPage&&p.LineIndex==expectedLine,"Page/line mismatch");
        Check(p.illustration.enabled&&p.illustration.sprite==data.illustration&&data.illustration!=null,"Illustration not actually displayed");
        Check(p.illustration.preserveAspect&&p.illustration.color.a>.99f&&p.surface.alpha>.99f,"Image visibility/aspect: preserve="+p.illustration.preserveAspect+" imageAlpha="+p.illustration.color.a+" canvasAlpha="+p.surface.alpha);
        Check(p.narration.text==data.dialogueLines[expectedLine],"Dialogue mismatch");p.narration.ForceMeshUpdate();Check(!p.narration.isTextOverflowing,"Text overflow");
        Check(!c.player.enabled&&c.InteractionBlocked&&!c.player.GetComponent<Rigidbody2D>().simulated,"World input unlocked");
        var imageCorners=new Vector3[4];var textCorners=new Vector3[4];p.illustration.rectTransform.GetWorldCorners(imageCorners);((RectTransform)p.narration.transform.parent).GetWorldCorners(textCorners);
        Check(imageCorners[0].y>=textCorners[1].y-.1f,"Image overlaps dialogue panel");
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;bool preview=SessionState.GetBool(PreviewKey,false);
        if(!preview&&!SessionState.GetBool(RunKey,false))return;
        var c=UnityEngine.Object.FindAnyObjectByType<LaborDayController>();if(c==null||c.illustratedStory==null)return;
        if(preview){Seed();SessionState.SetBool(PreviewKey,false);Reload();Debug.Log("RATION PREVIEW: weeks-later complete fixture; actual F controls remain for manual inspection.");return;}
        if(!initialized){initialized=true;phase=0;start=since=EditorApplication.timeSinceStartup;completions=0;report.Clear();Directory.CreateDirectory("/private/tmp/reddust-ration-art-review");}
        try{
            Check(EditorApplication.timeSinceStartup-start<110,"Timeout phase "+phase);var p=c.illustratedStory;double t=EditorApplication.timeSinceStartup-since;
            if(phase==0){Seed();LaborDayProgress.WeeksLaterCompleted=false;LaborDayProgress.WeeksLaterPage=2;Next(1);Reload();}
            else if(phase==1){Keys();if(!p.IsPlaying||t<3)return;Check(p.PageIndex==2,"Existing final weeks-later page missing");Check(p.narration.text==c.weeksLaterStory.pages[2].narration,"Existing story changed");var sprites=new HashSet<Sprite>();foreach(var x in c.rationQuestionStory.pages)Check(x.illustration!=null&&sprites.Add(x.illustration),"Missing/duplicate artwork");Next(2);}
            else if(phase==2){Keys(Key.Space);if(t<.8)return;Next(3);}
            else if(phase==3){Keys();if(!p.IsPlaying||!LaborDayProgress.WeeksLaterCompleted||p.surface.alpha<.99f||t<2.2)return;AssertFrame(c,0,0);position=c.player.transform.position;p.onCompleted.AddListener(()=>completions++);ScreenCapture.CaptureScreenshot("/private/tmp/reddust-ration-art-review/page1-game.png");Next(4);}
            else if(phase==4){Keys(Key.Space,Key.W);if(t<1)return;AssertFrame(c,0,1);Check(Vector3.Distance(position,c.player.transform.position)<.01f,"Moved during story");Check(!p.Play(c.rationQuestionStory,0,null,null),"Duplicate play accepted");Next(5);}
            else if(phase==5){Keys();if(t<.25)return;Next(6);Keys(Key.Space);}
            else if(phase==6){Keys();if(t<1)return;AssertFrame(c,1,0);Check(LaborDayProgress.RationQuestionPage==1,"Page not saved");Next(7);Reload();}
            else if(phase==7){Keys();if(!p.IsPlaying||p.surface.alpha<.99f||t<2.5)return;AssertFrame(c,1,0);p.onCompleted.AddListener(()=>completions++);page=1;line=0;report.AppendLine("PASS: original third-page handoff, four unique visible images; same-image line advance, held Space, movement lock, duplicate rejection, page-two reload/resume.");Next(8);}
            else if(phase==8){Keys();if(t<.55)return;AssertFrame(c,page,line);if(line==0)ScreenCapture.CaptureScreenshot($"/private/tmp/reddust-ration-art-review/page{page+1}-game.png");Next(9);}
            else if(phase==9){Keys(Key.Space);if(t<.12)return;Next(10);}
            else if(phase==10){Keys();if(t<1.6)return;line++;if(line<c.rationQuestionStory.pages[page].dialogueLines.Length){Next(8);return;}line=0;page++;if(page<4){Next(8);return;}Check(!p.IsPlaying&&GameFlag.Has(LaborDayController.RationQuestionCompletedFlag),"Completion missing");Check(completions==1,"Completion repeated");Check(c.player.enabled&&c.player.GetComponent<Rigidbody2D>().simulated&&!c.InteractionBlocked,"Controls not restored");report.AppendLine("PASS: all 14 dialogue lines, correct corresponding Sprite retained until each page ends, text fits, completion once, control restored.");Next(11);Reload();}
            else if(phase==11){Keys(Key.F);if(t<2)return;Check(!p.IsPlaying&&GameFlag.Has(LaborDayController.RationQuestionCompletedFlag)&&c.player.enabled&&!c.InteractionBlocked,"Completed reload replayed/locked");Finish(true,"Completed reload safe; focused Play Mode simulation, not full labor day or human walkthrough.");}
        }catch(Exception e){Finish(false,e.ToString());}
    }
    static void Finish(bool ok,string message){Keys();report.AppendLine((ok?"PASS: ":"FAIL: ")+message);File.WriteAllText("/private/tmp/reddust-ration-art-review/simulation.txt",report.ToString());Debug.Log(report.ToString());SessionState.SetBool(RunKey,false);initialized=false;EditorApplication.isPlaying=false;}
    [MenuItem("Tools/RedDust/Story/Render Ration Art Resolutions")]
    static void Render()
    {
        if(!Ready())return;var c=UnityEngine.Object.FindAnyObjectByType<LaborDayController>();if(c==null)return;
        Directory.CreateDirectory("/private/tmp/reddust-ration-art-review");
        foreach(var size in new[]{new Vector2Int(1920,1080),new Vector2Int(1280,720)}){
            GameObject clone=null,camObject=null;RenderTexture rt=null;Texture2D png=null;var previous=RenderTexture.active;
            try{
                clone=UnityEngine.Object.Instantiate(c.illustratedStory.gameObject);clone.hideFlags=HideFlags.HideAndDontSave;var p=clone.GetComponent<IllustratedStoryPlayer>();p.enabled=false;
                foreach(var tr in clone.GetComponentsInChildren<Transform>(true))tr.gameObject.layer=31;
                p.surface.alpha=1;p.illustration.enabled=true;p.illustration.rectTransform.anchorMin=new Vector2(0,.3f);p.illustration.rectTransform.anchorMax=Vector2.one;
                var panel=(RectTransform)p.narration.transform.parent;panel.anchorMin=Vector2.zero;panel.anchorMax=new Vector2(1,.3f);
                clone.GetComponent<CanvasScaler>().enabled=false;camObject=new GameObject("Temporary Ration UI QA Camera");camObject.hideFlags=HideFlags.HideAndDontSave;
                var camera=camObject.AddComponent<Camera>();camera.orthographic=true;camera.transform.position=new Vector3(0,0,-10);camera.cullingMask=1<<31;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;
                rt=new RenderTexture(size.x,size.y,24);camera.targetTexture=rt;var canvas=clone.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;canvas.scaleFactor=size.x/1920f;
                for(int page=0;page<4;page++){
                    p.illustration.sprite=c.rationQuestionStory.pages[page].illustration;
                    foreach(var text in c.rationQuestionStory.pages[page].dialogueLines){p.narration.text=text;p.hint.text="按 F 繼續";Canvas.ForceUpdateCanvases();p.narration.ForceMeshUpdate();Check(!p.narration.isTextOverflowing,"Overflow page "+page);foreach(var ch in p.narration.textInfo.characterInfo){if(ch.character==0)continue;if(!char.IsWhiteSpace(ch.character))Check(ch.textElement!=null&&ch.textElement.unicode==ch.character,"Missing glyph "+ch.character);}}
                    camera.Render();RenderTexture.active=rt;png=new Texture2D(size.x,size.y,TextureFormat.RGBA32,false);png.ReadPixels(new Rect(0,0,size.x,size.y),0,0);png.Apply();File.WriteAllBytes($"/private/tmp/reddust-ration-art-review/page{page+1}-{size.x}x{size.y}-ui.png",png.EncodeToPNG());UnityEngine.Object.DestroyImmediate(png);png=null;
                }
                Debug.Log($"RATION ART UI RENDER PASS: {size.x}x{size.y}, all four images, all 14 lines exact glyphs/fit; offscreen UGUI render, not human gameplay.");
            }catch(Exception e){Debug.LogError("RATION ART RENDER FAIL: "+e);}
            finally{RenderTexture.active=previous;if(clone!=null)UnityEngine.Object.DestroyImmediate(clone);if(camObject!=null)UnityEngine.Object.DestroyImmediate(camObject);if(rt!=null)UnityEngine.Object.DestroyImmediate(rt);if(png!=null)UnityEngine.Object.DestroyImmediate(png);}
        }
    }
}
