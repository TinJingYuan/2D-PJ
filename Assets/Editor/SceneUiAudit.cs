using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class SceneUiAudit
{
    public static readonly string[] Names={"Cultivation Area","New Home","New Home Assembly","New Home Interior","New Home Morning"};
    public static bool Safe(){if(EditorApplication.isPlayingOrWillChangePlaymode)return false;for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty){Debug.LogWarning("UI tools stopped: save current edits first.");return false;}return true;}
    public static string PathOf(Component c)=>c==null?"null":PathOf(c.transform);
    public static string PathOf(Transform t)=>t==null?"null":(t.parent!=null?PathOf(t.parent)+"/":"")+t.name;
    [MenuItem("Tools/RedDust/UI/Audit Five Scene UI")]
    public static void Audit()
    {
        if(!Safe())return;string start=SceneManager.GetActiveScene().path;var log=new StringBuilder();
        foreach(var name in Names){var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity",OpenSceneMode.Single);log.AppendLine("\n## "+name);
            foreach(var root in scene.GetRootGameObjects()){
                foreach(var c in root.GetComponentsInChildren<Canvas>(true)){var s=c.GetComponent<CanvasScaler>();log.AppendLine($"Canvas {PathOf(c)} active={c.gameObject.activeInHierarchy} mode={c.renderMode} order={c.sortingOrder} scaler={(s==null?"none":s.uiScaleMode+" / "+s.referenceResolution+" / "+s.matchWidthOrHeight)}");}
                foreach(var d in root.GetComponentsInChildren<DialogueTextController>(true)){var so=new SerializedObject(d);log.AppendLine($"Dialogue {PathOf(d)} enabled={d.enabled}");foreach(var f in new[]{"dialogueRoot","portraitImage","nameText","contentText","breathingText"}){var o=so.FindProperty(f).objectReferenceValue;var comp=o as Component;var go=o as GameObject;log.AppendLine($"  {f}={(comp!=null?PathOf(comp):go!=null?PathOf(go.transform):"null")}");if(comp is TMP_Text text)log.AppendLine($"    font={text.font.name} size={text.fontSize} color={text.color} anchors={text.rectTransform.anchorMin}/{text.rectTransform.anchorMax} sizeDelta={text.rectTransform.sizeDelta}");}}
                foreach(var c in root.GetComponentsInChildren<NewHomeSceneController>(true))log.AppendLine($"NewHome {PathOf(c)} enabled={c.enabled} prompt={PathOf(c.prompt)} dialog={c.dialogueRoot?.name}");
                foreach(var c in root.GetComponentsInChildren<NewHomeQuestController>(true))log.AppendLine($"Quest {PathOf(c)} enabled={c.enabled} text={PathOf(c.questText)} active={c.gameObject.activeInHierarchy}");
                foreach(var c in root.GetComponentsInChildren<LaborDayController>(true))log.AppendLine($"Labor {PathOf(c)} enabled={c.enabled} area={c.area} objective={PathOf(c.objective)}");
                foreach(var c in root.GetComponentsInChildren<NewHomeEveningController>(true))log.AppendLine($"Evening {PathOf(c)} enabled={c.enabled} uiParent={PathOf(c.uiParent)}");
                foreach(var c in root.GetComponentsInChildren<UnityEngine.EventSystems.EventSystem>(true))log.AppendLine($"EventSystem {PathOf(c)} enabled={c.enabled} modules={string.Join(",",System.Array.ConvertAll(c.GetComponents<UnityEngine.EventSystems.BaseInputModule>(),m=>m.GetType().Name))}");
            }
        }
        File.WriteAllText("/private/tmp/reddust-ui-audit.txt",log.ToString());EditorSceneManager.OpenScene(start,OpenSceneMode.Single);Debug.Log("UI AUDIT SAVED /private/tmp/reddust-ui-audit.txt (no Scene saved)");
    }
}
