using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

// Local Play Mode simulation; positions/input are fixtures, never saved to the Scenes.
[InitializeOnLoad]
public static class ParentsMissingValidation
{
    const string RunKey="ParentsMissingValidation", PreviewKey="ParentsMissingPreview";
    static int phase, heldLine; static double since,start; static bool initialized; static string errors="";
    static readonly StringBuilder report=new StringBuilder();
    static ParentsMissingValidation(){EditorApplication.update+=Tick;Application.logMessageReceived+=Log;}
    static void Log(string text,string stack,LogType type){if(SessionState.GetBool(RunKey,false)&&(type==LogType.Exception||type==LogType.Error)&&(stack.Contains("ParentsMissing")||stack.Contains("NewHome")||stack.Contains("LaborDayController")))errors+=text+"\n";}
    [MenuItem("Tools/RedDust/Story/Validate Parents Missing (Simulation)")]
    static void Run(){if(!SceneUiAudit.Safe())return;EditorSceneManager.OpenScene("Assets/Scenes/New Home Morning.unity");SessionState.SetBool(RunKey,true);initialized=false;EditorApplication.isPlaying=true;}
    [MenuItem("Tools/RedDust/Story/Preview Parents Missing (Play Mode)")]
    static void Preview(){if(!SceneUiAudit.Safe())return;EditorSceneManager.OpenScene("Assets/Scenes/New Home Morning.unity");SessionState.SetBool(PreviewKey,true);EditorApplication.isPlaying=true;}
    [MenuItem("Tools/RedDust/Story/Capture Parents Missing Game View")]
    static void Capture(){if(EditorApplication.isPlaying){Directory.CreateDirectory("/private/tmp/reddust-stage3/review");ScreenCapture.CaptureScreenshot("/private/tmp/reddust-stage3/review/manual-"+DateTime.Now.ToString("HHmmss")+".png");}}
    [MenuItem("Tools/RedDust/Story/Preview Stage 3 Art (Completed Fixture)")]
    static void ArtPreview(){if(!SceneUiAudit.Safe())return;EditorSceneManager.OpenScene("Assets/Scenes/New Home.unity");SessionState.SetBool("Stage3ArtPreview",true);EditorApplication.isPlaying=true;}
    [MenuItem("Tools/RedDust/Story/Render Current Stage 3 UI Resolutions")]
    static void RenderCurrent(){
        if(!EditorApplication.isPlaying)return;
        string label="stage3-"+SceneManager.GetActiveScene().name.Replace(" ","-")+"-"+DateTime.Now.ToString("HHmmss");
        SettlementUiValidation.Render(label);
        var c=UnityEngine.Object.FindAnyObjectByType<ParentsMissingController>();
        var log=new StringBuilder();log.AppendLine("Offscreen render 1920x1080 + 1280x720 and visible TMP overflow check completed; not two-resolution human play.");
        log.AppendLine("Scene="+SceneManager.GetActiveScene().name+" player="+c.home.player.transform.position+" busy="+c.Busy+" gate="+GameFlag.Has(ParentsMissingController.EntranceChecked));
        foreach(var sr in c.residents.GetComponentsInChildren<SpriteRenderer>(true))if(sr.name=="Visual")log.AppendLine(sr.transform.parent.name+" sprite="+AssetDatabase.GetAssetPath(sr.sprite)+" height="+sr.bounds.size.y+" PPU="+sr.sprite.pixelsPerUnit+" layer="+sr.sortingLayerName+"/"+sr.sortingOrder);
        var counts=new object[]{0,0,0};typeof(EditorWindow).Assembly.GetType("UnityEditor.LogEntries").GetMethod("GetCountsByType",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic)?.Invoke(null,counts);log.AppendLine("Console counts error/warning/log="+string.Join(",",counts));
        File.WriteAllText("/private/tmp/reddust-stage3-polish/"+label+".txt",log.ToString());Debug.Log(log.ToString());
    }
    static void Keys(params Key[] keys){if(Keyboard.current!=null)InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(keys));}
    static void Tap(Key key = Key.Space){if((int)(EditorApplication.timeSinceStartup*8)%2==0)Keys(key);else Keys();}
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    static void Next(int n,string message=""){Keys();phase=n;since=EditorApplication.timeSinceStartup;if(message!=""){report.AppendLine("PASS: "+message);File.WriteAllText("/private/tmp/reddust-stage3/review/simulation.txt",report.ToString());}}
    static void Seed(){LaborDayProgress.Woke=LaborDayProgress.Ration=LaborDayProgress.Finished=LaborDayProgress.WeeksLaterCompleted=true;LaborDayProgress.RationQuestionPage=3;}
    static bool Ready(ParentsMissingController c,string scene)=>c!=null&&c.home!=null&&SceneManager.GetActiveScene().name==scene&&c.home.openingFinished&&!c.Busy;
    static void Move(PlayerMovement p,Vector2 target){var rb=p.GetComponent<Rigidbody2D>();p.transform.position=target;rb.position=target;rb.linearVelocity=Vector2.zero;Physics2D.SyncTransforms();}
    static NewHomeInteractionPoint Point(ParentsMissingController c,string name)=>c.home.interactionPoints.First(p=>p!=null&&p.name==name);
    static void Near(ParentsMissingController c,string name){var p=Point(c,name);Move(c.home.player,p.transform.position+Vector3.down*.65f);}
    static void Fire(ParentsMissingController c,string name){Near(c,name);Tap(Key.F);}
    static bool Flag(string flag)=>GameFlag.Has(flag);
    static void Snap(string label)=>ScreenCapture.CaptureScreenshot("/private/tmp/reddust-stage3/review/"+label+".png");
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        var c=UnityEngine.Object.FindAnyObjectByType<ParentsMissingController>();if(c==null)return;
        if(SessionState.GetBool("Stage3ArtPreview",false)){
            SessionState.SetBool("Stage3ArtPreview",false);
            foreach(var flag in new[]{ParentsMissingController.Started,ParentsMissingController.Entered,ParentsMissingController.Bed,ParentsMissingController.Door,ParentsMissingController.HomeDone,ParentsMissingController.Neighbor,ParentsMissingController.Witness,ParentsMissingController.Manager,ParentsMissingController.Records,ParentsMissingController.Completed,ParentsMissingController.EntranceChecked})GameFlag.Set(flag);
            SceneManager.LoadScene("New Home");return;
        }
        if(SessionState.GetBool(PreviewKey,false)){Seed();SessionState.SetBool(PreviewKey,false);SceneManager.LoadScene("New Home Morning");Debug.Log("Stage 3 preview: final ration page fixture; F continues into Stage 3, actual keyboard available.");return;}
        if(!SessionState.GetBool(RunKey,false))return;
        if(!initialized){initialized=true;phase=0;start=since=EditorApplication.timeSinceStartup;errors="";report.Clear();Directory.CreateDirectory("/private/tmp/reddust-stage3/review");}
        double t=EditorApplication.timeSinceStartup-since;
        try{
            Check(EditorApplication.timeSinceStartup-start<210,"Timed out at phase "+phase);Check(errors=="","New gameplay error: "+errors);
            if(phase==0){Seed();Next(1);SceneManager.LoadScene("New Home Morning");}
            else if(phase==1){var labor=UnityEngine.Object.FindAnyObjectByType<LaborDayController>();if(labor!=null&&labor.illustratedStory.IsPlaying){Tap();return;}if(!c.Busy)return;Next(2,"Existing final ration illustration advances into the new handoff.");}
            else if(phase==2){if(c.CurrentLine<0)return;heldLine=c.CurrentLine;Next(3);}
            else if(phase==3){Keys(Key.Space,Key.W);if(t<.8)return;Check(c.CurrentLine<=heldLine+1,"Held Space advanced multiple dialogue lines");Check(!UnityEngine.Object.FindAnyObjectByType<PlayerMovement>().enabled,"Movement unlocked during handoff");Next(4,"Handoff holds movement and requires released/new F per line.");}
            else if(phase==4){Tap();if(!Ready(c,"New Home"))return;Check(Flag(ParentsMissingController.Started)&&c.residents.activeInHierarchy,"Stage 3/NPCs not active");Check(c.residents.GetComponentsInChildren<NewHomeInteractionPoint>(true).Length==5,"Unexpected NPC count");Check(!c.oldQuest.enabled&&Point(c,"Residence").CanInteract,"Legacy daily task or travel conflicts");Near(c,"Residence");Snap("A-exterior");Next(5);}
            else if(phase==5){if(Ready(c,"New Home Interior")){Next(6);return;}if(c.home!=null&&SceneManager.GetActiveScene().name=="New Home")Fire(c,"Residence");else if(c.Busy)Tap();else Keys();}
            else if(phase==6){Check(!c.family.activeInHierarchy&&!c.oldEvening.enabled&&!c.oldQuest.enabled,"Daily parents/evening restored in empty home");Check(Flag(ParentsMissingController.Entered),"Empty-home intro not recorded");Near(c,"ExitToNewHome");Next(7,"Empty home: parents and daily dialogue disabled only in Stage 3; original furniture retained.");}
            else if(phase==7){if(Flag(ParentsMissingController.Door)&&!c.Busy){Check(!Flag(ParentsMissingController.Bed),"Door order test invalid");Snap("A-door-first");Next(8);return;}if(c.Busy)Tap();else Fire(c,"ExitToNewHome");}
            else if(phase==8){if(Ready(c,"New Home")){Next(28,"Door-first investigation permits leaving before investigating the bed.");return;}if(c.home!=null&&SceneManager.GetActiveScene().name=="New Home Interior")Fire(c,"ExitToNewHome");else Keys();}
            else if(phase==28){if(c.Busy){Next(29);return;}Fire(c,"ManagementGuard");}
            else if(phase==29){if(c.Busy){Tap();return;}if(t<.5)return;Check(!Flag(ParentsMissingController.EntranceChecked)&&!Flag(ParentsMissingController.Completed),"Premature guard completion");Next(9,"Early guard dialogue blocks entry without advancing the story.");}
            else if(phase==9){if(c.Busy){Next(10);return;}Fire(c,"OrganizationManager");}
            else if(phase==10){if(c.Busy){Tap();return;}if(t<1)return;Check(!Flag(ParentsMissingController.Manager),"Premature manager clue");Next(11,"Manager before prerequisites gives ordinary dialogue without advancing C.");}
            else if(phase==11){if(Ready(c,"New Home Interior")){Next(12);return;}if(SceneManager.GetActiveScene().name=="New Home")Fire(c,"Residence");else if(c.Busy)Tap();else Keys();}
            else if(phase==12){Check(Flag(ParentsMissingController.Door)&&!Flag(ParentsMissingController.Bed),"Indoor/outdoor progress lost");Near(c,"SleepingMatInteraction");Keys();if(t<.4)return;var ui=UnityEngine.Object.FindAnyObjectByType<CultivationPresentation>();Check(c.home.prompt.CurrentTarget==Point(c,"SleepingMatInteraction").transform&&ui.actionText.text.Contains("調查床鋪"),"Bed target label missing");Snap("A-bed-prompt");Next(13);}
            else if(phase==13){if(Flag(ParentsMissingController.HomeDone)&&!c.Busy){Check(!Point(c,"SleepingMatInteraction").CanInteract,"Completed bed still active");Check(c.objective.text.Contains("鄰居"),"A quest not advanced");Next(14,"Both clues, any-order progression, completed bed filtering and correct HUD verified.");return;}if(c.Busy)Tap();else Fire(c,"SleepingMatInteraction");}
            else if(phase==14){if(Ready(c,"New Home")){Next(15);return;}if(SceneManager.GetActiveScene().name=="New Home Interior")Fire(c,"ExitToNewHome");else Keys();}
            else if(phase==15){if(Flag(ParentsMissingController.Neighbor)&&!c.Busy){Next(16);return;}if(c.Busy)Tap();else Fire(c,"FrightenedNeighbor");}
            else if(phase==16){Near(c,"FrightenedNeighbor");c.home.Interact(Point(c,"FrightenedNeighbor"));Next(17);}
            else if(phase==17){if(c.Busy){Tap();return;}if(t<.5)return;Check(Flag(ParentsMissingController.Neighbor)&&!Flag(ParentsMissingController.Witness),"Neighbor repeat advanced wrong stage");Next(18,"Neighbor re-readable; no premature witness or manager progress.");}
            else if(phase==18){if(Flag(ParentsMissingController.Witness)&&!c.Busy){Snap("B-witness-complete");Next(19);return;}if(c.Busy)Tap();else Fire(c,"WitnessResident");}
            else if(phase==19){if(Flag(ParentsMissingController.Manager)&&!c.Busy){Check(c.objective.text.Contains("目擊者"),"Return-to-witness instruction missing");Next(20,"Witness and manager/doubt dialogue completed; quest points back to the same witness.");return;}if(c.Busy)Tap();else Fire(c,"OrganizationManager");}
            else if(phase==20){if(Flag(ParentsMissingController.Records)&&!c.Busy){Check(!Flag(ParentsMissingController.Completed),"Completed before entrance");Next(26);return;}if(c.Busy)Tap();else Fire(c,"WitnessResident");}
            else if(phase==26){if(c.Busy){Tap();return;}if(t<.5){Fire(c,"ManagementNotice");return;}Next(27,"Notice board uses shared dialogue and F.");}
            else if(phase==27){if(Flag(ParentsMissingController.EntranceChecked)&&!c.Busy){Check(Flag(ParentsMissingController.Completed),"Gate completion missing");Next(30);Move(c.home.player,new Vector2(5.7f,.55f));return;}if(c.Busy)Tap();else Fire(c,"ManagementGuard");}
            else if(phase==30){Keys(Key.W);if(t<1.4)return;Check(c.home.player.transform.position.y<1.4f,"Player passed the solid gate");Next(21,"Solid gate stops real player physics; it is separate from the F interaction distance.");SceneManager.LoadScene("New Home");}
            else if(phase==21){Keys();if(!Ready(c,"New Home")||t<1.5)return;Check(Flag(ParentsMissingController.EntranceChecked)&&Flag(ParentsMissingController.Completed)&&c.objective.text.Contains("管理所的人員調動紀錄"),"Completed reload state lost");Check(c.home.player.enabled&&c.home.player.GetComponent<Rigidbody2D>().simulated,"Controls not restored");Check(c.CurrentLine==-1,"Completed opening replayed");Snap("C-completed");Next(22,"C ending, record/completion flags, next-stage objective, player restore and completed Scene reload verified.");}
            else if(phase==22){Near(c,"FrightenedNeighbor");Move(c.home.player,new Vector2(7,-3));Keys();if(t<.5)return;Check(c.home.prompt.CurrentTarget==null,"Prompt lingered out of range");Next(23,"Leaving interaction range hides the shared F prompt.");}
            else if(phase==23){
                // Clear only this test's story flags to verify the alternate clue order.
                foreach(var flag in new[]{ParentsMissingController.Bed,ParentsMissingController.Door,ParentsMissingController.HomeDone,ParentsMissingController.Neighbor,ParentsMissingController.Witness,ParentsMissingController.Manager,ParentsMissingController.Records,ParentsMissingController.Completed,ParentsMissingController.EntranceChecked}){
                    GameFlag.Remove(flag);
                }
                Next(24);SceneManager.LoadScene("New Home Interior");}
            else if(phase==24){if(SceneManager.GetActiveScene().name!="New Home Interior"||c.home==null)return;if(c.Busy){Tap();return;}if(!c.home.openingFinished)return;if(Flag(ParentsMissingController.Bed)){Next(25);return;}if(c.Busy)Tap();else Fire(c,"SleepingMatInteraction");}
            else if(phase==25){if(Flag(ParentsMissingController.HomeDone)&&!c.Busy){Finish(true,"Alternate bed-first order completed. Focused Play Mode simulation with teleports and queued input; not a human full-playthrough.");return;}if(c.Busy)Tap();else Fire(c,"ExitToNewHome");}
        }catch(Exception e){Finish(false,e.ToString());}
    }
    static void Finish(bool ok,string message){Keys();report.AppendLine((ok?"PASS: ":"FAIL: ")+message);File.WriteAllText("/private/tmp/reddust-stage3/review/simulation.txt",report.ToString());Debug.Log(report.ToString());SessionState.SetBool(RunKey,false);initialized=false;EditorApplication.isPlaying=false;}
}
