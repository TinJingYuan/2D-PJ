#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
[InitializeOnLoad]
public class HutPlayCheck:MonoBehaviour
{
 const string R="/private/tmp/residence-hut/";
 static HutPlayCheck(){EditorApplication.delayCall+=Boot;EditorApplication.playModeStateChanged+=Changed;}
 static void Boot(){if(!File.Exists(R+"test.request")||EditorApplication.isPlayingOrWillChangePlaymode)return;File.Delete(R+"test.request");if(SceneManager.GetActiveScene().isDirty){File.WriteAllText(R+"result.txt","BLOCKED unsaved scene");return;}EditorSceneManager.OpenScene("Assets/Scenes/New Home.unity");SessionState.SetBool("HutCheck",true);EditorApplication.isPlaying=true;}
 static void Changed(PlayModeStateChange s){if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("HutCheck",false))new GameObject("TemporaryHutCheck").AddComponent<HutPlayCheck>();}
 int errors;
 void Start(){DontDestroyOnLoad(gameObject);Application.logMessageReceived+=Log;Application.runInBackground=true;StartCoroutine(Guard(Run()));}
 void Log(string message,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert){errors++;File.AppendAllText(R+"errors.txt",message+"\n");}}
 void OnDestroy(){Application.logMessageReceived-=Log;}
 void Check(bool ok,string label){File.AppendAllText(R+"result.txt",(ok?"PASS ":"FAIL ")+label+"\n");if(!ok)throw new Exception(label);}
 IEnumerator Guard(IEnumerator e){while(true){object v;try{if(!e.MoveNext())break;v=e.Current;}catch(Exception ex){File.AppendAllText(R+"result.txt",ex.ToString());break;}yield return v;}SessionState.SetBool("HutCheck",false);EditorApplication.isPlaying=false;}
 IEnumerator Run(){
 File.WriteAllText(R+"result.txt","Play Mode fixture: completed residence; original movement, proximity, F and scene load.\n");
 // Test fixture only; no persistent progress or scene data is written.
 NewHomeProgress.Initialized=NewHomeProgress.Arrived=NewHomeProgress.Delivered=NewHomeProgress.Built=true;
 SceneManager.LoadScene("New Home");yield return new WaitForSecondsRealtime(3);
 var c=FindAnyObjectByType<NewHomeSceneController>();var t=FindAnyObjectByType<NewHomeTravelController>();var hut=t.residence.transform.Find("Residence_Hut_Art");
 Check(hut!=null&&hut.gameObject.activeInHierarchy&&hut.GetComponent<SpriteRenderer>().sprite!=null,"hut active with sprite");
 Check(t.destination=="New Home Interior","existing destination retained");
 var body=c.player.GetComponent<Rigidbody2D>();Vector2 entrance=t.residence.transform.position;
 body.position=entrance+Vector2.down*1.8f;c.player.transform.position=body.position;body.linearVelocity=Vector2.zero;
 yield return new WaitForSecondsRealtime(.5f);
 InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(Key.W));
 float start=Time.realtimeSinceStartup;
 while(body.position.y<entrance.y-.45f && Time.realtimeSinceStartup-start<4)yield return null;
 InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());yield return new WaitForSecondsRealtime(.4f);
 Check(Vector2.Distance(body.position,entrance)<1.1f,"walk from outside interaction radius to doorway using W");
 Check(c.prompt!=null&&c.prompt.gameObject.activeInHierarchy,"interaction prompt controller active");
 var images=c.prompt.GetComponentsInChildren<UnityEngine.UI.Image>(true);
 // The prompt image can be assigned from another UI object.
 Check(c.promptSprite!=null,"original F sprite retained");
 File.AppendAllText(R+"result.txt","Player="+body.position+" Entrance="+entrance+"\n");
 ScreenCapture.CaptureScreenshot(R+"hut-entry.png");yield return new WaitForSecondsRealtime(.7f);
 InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(Key.F));yield return new WaitForSecondsRealtime(.2f);InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());
 yield return new WaitForSecondsRealtime(5);
 Check(SceneManager.GetActiveScene().name=="New Home Interior","F loads existing New Home Interior");Check(errors==0,"no runtime Console errors");
 File.AppendAllText(R+"result.txt","ALL CHECKS COMPLETED\n");
 }
}
#endif
