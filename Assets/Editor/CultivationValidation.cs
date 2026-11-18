using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
[InitializeOnLoad]
public static class CultivationValidation
{
 static bool running,reloaded,verifiedReload,clearingOnly;static int clearedVisuals;static double started,lastKey;static int phase;static Keyboard keyboard;
 static readonly BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Instance;
 static CultivationValidation(){EditorApplication.update+=Tick;}
 [MenuItem("Tools/RedDust/Validate Clearing UX")]
 static void RunClearing(){SessionState.SetBool("LaborClearingOnly",true);Run();}
 [MenuItem("Tools/RedDust/Validate Cultivation Flow")]
 static void Run(){if(EditorApplication.isPlayingOrWillChangePlaymode)return;if(SceneManager.GetActiveScene().name!="Cultivation Area" || SceneManager.GetActiveScene().isDirty){Debug.LogWarning("Open a saved Cultivation Area scene before validation; unsaved changes are not discarded.");return;}running=false;reloaded=false;verifiedReload=false;phase=0;SessionState.SetBool("LaborValidationActive",true);EditorApplication.isPlaying=true;}
 static void Send(params Key[] keys){if(keyboard!=null)InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));}
 static void Tick(){
  if(!EditorApplication.isPlaying || !SessionState.GetBool("LaborValidationActive",false))return;
  if(!running){clearingOnly=SessionState.GetBool("LaborClearingOnly",false);SessionState.SetBool("LaborClearingOnly",false);running=true;started=EditorApplication.timeSinceStartup;keyboard=Keyboard.current;}
  if(EditorApplication.timeSinceStartup-started>100){Finish(false,"Timed out");return;}
  if(phase==1 && SceneManager.GetActiveScene().name=="New Home Assembly"){Finish(true,"All work, both events, reload persistence, ration and return scene verified.");return;}
  var c=UnityEngine.Object.FindAnyObjectByType<LaborDayController>();if(c==null||c.workSite==null)return;var site=c.workSite;
  if(c.player==null)return;
  if(PrivateField(c,"speech")!=null){if(EditorApplication.timeSinceStartup-lastKey>.2){Send(Key.Space);lastKey=EditorApplication.timeSinceStartup;}else Send();return;}
  if (c.dialogue.IsChoosing)
  {
   if (EditorApplication.timeSinceStartup-lastKey > .2) { Send(Key.Digit1); lastKey=EditorApplication.timeSinceStartup; }
   else Send();
   return;
  }
  if((bool)PrivateField(c,"busy")){Send();return;}
  // Verify before any work can be repeated: otherwise lost progress can be silently rebuilt.
  if(reloaded && !verifiedReload){
   if(!LaborDayProgress.Briefed || !LaborDayProgress.ResidentHeard || !LaborDayProgress.PatrolHeard || LaborDayProgress.Count!=4 || LaborDayProgress.Total(LaborDayProgress.Tilled)!=6 || LaborDayProgress.Total(LaborDayProgress.Sown)!=6){Finish(false,"Progress lost on scene reload");return;}
   verifiedReload=true;
   Debug.Log("LABOR TEST: Reload state checked before further interaction.");
  }
  if(clearingOnly && LaborDayProgress.Briefed){
   for(int i=0;i<4;i++){
    var point=site.clearing[i];
    if(LaborDayProgress.Cleared[i] && ((point.before!=null && point.before.activeSelf) || (point.after!=null && !point.after.activeSelf))){Finish(false,"Clearing visual state mismatch");return;}
   }
   if(LaborDayProgress.Count==4){Finish(true,"Clearing 4/4 and all before/after visuals verified; later labor stages not run.");return;}
   clearedVisuals=LaborDayProgress.Count;
  }
  if(!LaborDayProgress.Briefed){Interact(c,LaborDayLayout.ForemanPoint,false);return;}
  if(LaborDayProgress.Count<4){for(int i=0;i<4;i++)if(!LaborDayProgress.Cleared[i]){Interact(c,site.clearing[i].anchor.position,false);return;}}
  if(!LaborDayProgress.ResidentHeard){Send();return;}
  if(LaborDayProgress.Total(LaborDayProgress.Tilled)<6){for(int i=0;i<6;i++)if(!LaborDayProgress.Tilled[i]){Interact(c,site.tilling[i].anchor.position,true);return;}}
  if(!LaborDayProgress.PatrolHeard){Send();return;}
  if(LaborDayProgress.Total(LaborDayProgress.Sown)<6){for(int i=0;i<6;i++)if(!LaborDayProgress.Sown[i]){Interact(c,site.sowing[i].anchor.position,false);return;}}
  if(!reloaded){reloaded=true;Send();SceneManager.LoadScene("Cultivation Area");Debug.Log("LABOR TEST: 4/4, 6/6, 6/6; reloading scene to verify restoration.");return;}
  if(!LaborDayProgress.ResidentHeard||!LaborDayProgress.PatrolHeard||LaborDayProgress.Count!=4||LaborDayProgress.Total(LaborDayProgress.Sown)!=6){Finish(false,"Progress lost on scene reload");return;}
  if(!LaborDayProgress.Reported){Interact(c,LaborDayLayout.ForemanPoint,false);return;}
  if(!LaborDayProgress.Ration){Interact(c,c.RationLocation+Vector2.down*.7f,false);return;}
  if(phase==0){phase=1;Interact(c,LaborDayLayout.ExitPoint,false);return;}
  Interact(c,LaborDayLayout.ExitPoint,false);
 }
 static object PrivateField(object c,string name)=>c.GetType().GetField(name,Private).GetValue(c);
 static void Interact(LaborDayController c,Vector2 point,bool hold){var rb=c.player.GetComponent<Rigidbody2D>();if(rb!=null)rb.position=point;c.player.transform.position=point;Physics2D.SyncTransforms();if(hold)Send(Key.F);else if(EditorApplication.timeSinceStartup-lastKey>.2){Send(Key.F);lastKey=EditorApplication.timeSinceStartup;}else Send();}
 static void Finish(bool success,string details){Send();Debug.Log((success?"LABOR TEST PASS: ":"LABOR TEST INCOMPLETE: ")+details);SessionState.SetBool("LaborValidationActive",false);clearingOnly=false;EditorApplication.isPlaying=false;}
}
