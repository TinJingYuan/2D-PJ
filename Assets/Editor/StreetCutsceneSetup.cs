#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Editor-only helper: builds the agreed scene UI with Undo support.
public static class StreetCutsceneSetup
{
    const string ScenePath = "Assets/Scenes/Street_Day2.unity";
    const string Report = "/private/tmp/unity-cutscene-setup/verification.txt";

    static GameObject FindRoot(string name)
    {
        foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            if (root.name == name) return root;
        return null;
    }

    static GameObject UI(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(go, "Create cutscene UI");
        go.layer = LayerMask.NameToLayer("UI");
        go.transform.SetParent(parent, false);
        Rect(go, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        return go;
    }

    static void Rect(GameObject go, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
    {
        var rt = (RectTransform)go.transform;
        rt.anchorMin = min; rt.anchorMax = max;
        rt.offsetMin = offsetMin; rt.offsetMax = offsetMax;
    }

    static TextMeshProUGUI Text(string name, Transform parent, TMP_FontAsset font, float size)
    {
        var go = UI(name, parent);
        var t = Undo.AddComponent<TextMeshProUGUI>(go);
        t.font = font; t.fontSize = size; t.color = Color.white;
        t.raycastTarget = false;
        return t;
    }

    static UnityEvent Receive(BroadcastResponder r)
    {
        return (UnityEvent)typeof(BroadcastResponder).GetField("onReceive", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(r);
    }

    static void ConfigureResponder(BroadcastResponder r, string name)
    {
        var so = new SerializedObject(r);
        so.FindProperty("listenEventName").stringValue = name;
        so.FindProperty("targetObjects").arraySize = 0;
        so.FindProperty("autoStartDialogue").boolValue = false;
        so.FindProperty("triggerOnlyOnce").boolValue = true;
        so.FindProperty("triggerOnlyOnceAcrossScenes").boolValue = false;
        so.ApplyModifiedProperties();
    }

    [MenuItem("Tools/Street Cutscene/Build UI and connect events")]
    public static void Build()
    {
        if (EditorApplication.isPlaying || SceneManager.GetActiveScene().path != ScenePath)
            throw new InvalidOperationException("Open Street_Day2 in Edit mode first.");
        var canvasGo = FindRoot("CutsceneCanvas");
        var soldier = FindRoot("SoldierDialogueManager");
        if (canvasGo == null || soldier == null || FindRoot("CutsceneSystem") != null || canvasGo.transform.childCount != 0)
            throw new InvalidOperationException("Expected the existing empty CutsceneCanvas and SoldierDialogueManager; existing setup will not be overwritten.");
        var talk = soldier.GetComponent<DialogueTextController>();
        var talkSO = new SerializedObject(talk);
        var sourceText = talkSO.FindProperty("contentText").objectReferenceValue as TMP_Text;
        if (sourceText == null || sourceText.font == null) throw new InvalidOperationException("Missing existing Chinese font.");
        var responder = soldier.GetComponent<BroadcastResponder>();
        if (responder != null)
        {
            var rs = new SerializedObject(responder);
            if (!string.IsNullOrEmpty(rs.FindProperty("listenEventName").stringValue) ||
                rs.FindProperty("targetObjects").arraySize != 0 || Receive(responder).GetPersistentEventCount() != 0)
                throw new InvalidOperationException("Existing responder is configured; stop to avoid overwriting it.");
        }
        string broadcast = talkSO.FindProperty("onDialogueFinishedBroadcast").stringValue;
        if (string.IsNullOrWhiteSpace(broadcast)) throw new InvalidOperationException("Soldier completion broadcast is empty.");

        Directory.CreateDirectory("/private/tmp/unity-cutscene-setup");
        File.Copy(ScenePath, "/private/tmp/unity-cutscene-setup/Street_Day2.before.unity", false);
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Set up street picture cutscene");
        try
        {
            Undo.RecordObject(canvasGo.GetComponent<Canvas>(), "Configure cutscene canvas");
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            Undo.RecordObject(scaler, "Configure cutscene scaling");
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920,1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = .5f;

            var fadeGo = UI("FadePanel", canvasGo.transform);
            var fadeImage = Undo.AddComponent<Image>(fadeGo); fadeImage.color = Color.black;
            var fade = Undo.AddComponent<CanvasGroup>(fadeGo); fade.alpha = 0; fade.blocksRaycasts = false;
            var title = Undo.AddComponent<CanvasGroup>(UI("TitleGroup", canvasGo.transform)); title.alpha = 0;
            var root = UI("StoryRoot", canvasGo.transform);
            var picture = Undo.AddComponent<Image>(UI("StoryImage",root.transform));
            picture.preserveAspect = true; picture.raycastTarget = false;
            var bg = UI("TextBackground",root.transform);
            Rect(bg,Vector2.zero,new Vector2(1,.28f),Vector2.zero,Vector2.zero);
            Undo.AddComponent<Image>(bg).color = new Color(0,0,0,.8f);
            var text = Text("StoryText",root.transform,sourceText.font,36);
            Rect(text.gameObject,Vector2.zero,new Vector2(1,.28f),new Vector2(96,80),new Vector2(-96,-36));
            text.alignment = TextAlignmentOptions.TopLeft;
            var hint = Text("ContinueHint",root.transform,sourceText.font,24);
            Rect(hint.gameObject,Vector2.zero,new Vector2(1,0),new Vector2(96,24),new Vector2(-96,64));
            hint.alignment = TextAlignmentOptions.Right;

            var system = new GameObject("CutsceneSystem");
            Undo.RegisterCreatedObjectUndo(system,"Create cutscene controller");
            var ending = Undo.AddComponent<ChapterEndingController>(system);
            ending.fadePanel = fade; ending.titleGroup = title;
            ending.initialScreenState = ChapterEndingController.InitialScreenState.Clear;
            ending.fadeDuration = 1.5f; ending.blackPauseDuration = .3f;
            var story = Undo.AddComponent<DialogueTextController>(system);
            var ss = new SerializedObject(story);
            ss.FindProperty("dialogueRoot").objectReferenceValue = root;
            ss.FindProperty("portraitImage").objectReferenceValue = picture;
            ss.FindProperty("nameText").objectReferenceValue = null;
            ss.FindProperty("contentText").objectReferenceValue = text;
            ss.FindProperty("breathingText").objectReferenceValue = hint;
            ss.FindProperty("autoStartOnSceneLoad").boolValue = false;
            ss.FindProperty("playOnlyOnce").boolValue = false;
            ss.FindProperty("savePlayedStateToPlayerPrefs").boolValue = false;
            ss.FindProperty("onDialogueFinishedBroadcast").stringValue = "STORY_END";
            var lines = ss.FindProperty("dialogueLines"); lines.arraySize = 1;
            var line = lines.GetArrayElementAtIndex(0);
            line.FindPropertyRelative("speakerName").stringValue = "";
            line.FindPropertyRelative("speakerPortrait").objectReferenceValue = null;
            line.FindPropertyRelative("content").stringValue = "過場旁白：請設定。";
            line.FindPropertyRelative("breathingHint").stringValue = "按空白鍵關閉";
            ss.ApplyModifiedProperties();
            if (ending.onBlackoutFinished == null) ending.onBlackoutFinished = new UnityEvent();
            UnityEventTools.AddPersistentListener(ending.onBlackoutFinished,story.BeginDialogueFromBroadcast);

            if (responder == null) responder = Undo.AddComponent<BroadcastResponder>(soldier);
            Undo.RecordObject(responder,"Connect soldier completion");
            ConfigureResponder(responder,broadcast);
            UnityEventTools.AddPersistentListener(Receive(responder),ending.PlayBlackoutOnly);
            var finish = Undo.AddComponent<BroadcastResponder>(system);
            ConfigureResponder(finish,"STORY_END");
            UnityEventTools.AddPersistentListener(Receive(finish),ending.LoadNextScene);
            root.SetActive(false);
            EditorUtility.SetDirty(responder); EditorUtility.SetDirty(finish);
            EditorUtility.SetDirty(ending); EditorUtility.SetDirty(story);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Undo.CollapseUndoOperations(group);
            Selection.activeGameObject = system;
            Debug.Log("Street cutscene setup complete. Picture, narration and destination are pending. Scene changes can be undone.");
        }
        catch { Undo.RevertAllDownToGroup(group); throw; }
    }

    static double started;
    static bool sawFade;
    [MenuItem("Tools/Street Cutscene/Test blackout in Play mode")]
    public static void Test()
    {
        if (!EditorApplication.isPlaying || SceneManager.GetActiveScene().path != ScenePath)
            throw new InvalidOperationException("Run Street_Day2 in Play mode first.");
        var ending = FindRoot("CutsceneSystem").GetComponent<ChapterEndingController>();
        if (ending.fadePanel.alpha != 0) throw new InvalidOperationException("Blackout already started; restart Play mode.");
        var talk = FindRoot("SoldierDialogueManager").GetComponent<DialogueTextController>();
        var so = new SerializedObject(talk);
        started = EditorApplication.timeSinceStartup; sawFade = false;
        File.WriteAllText(Report,"RUNNING");
        GameBroadcast.Send(so.FindProperty("onDialogueFinishedBroadcast").stringValue);
        EditorApplication.update -= Check;
        EditorApplication.update += Check;
    }
    static void Check()
    {
        if (!EditorApplication.isPlaying) { EditorApplication.update -= Check; return; }
        var go = FindRoot("CutsceneSystem");
        var ending = go.GetComponent<ChapterEndingController>();
        var story = go.GetComponent<DialogueTextController>();
        var so = new SerializedObject(story);
        var root = (GameObject)so.FindProperty("dialogueRoot").objectReferenceValue;
        float a = ending.fadePanel.alpha;
        if (a > 0 && a < 1 && !root.activeSelf) sawFade = true;
        if (EditorApplication.timeSinceStartup-started < 2.5) return;
        EditorApplication.update -= Check;
        var content = (TMP_Text)so.FindProperty("contentText").objectReferenceValue;
        bool ok = sawFade && a == 1 && root.activeSelf && !string.IsNullOrWhiteSpace(content.text);
        File.WriteAllText(Report, $"{(ok ? "PASS" : "FAIL")}\nGradual blackout before story: {sawFade}\nFinal alpha: {a}\nStory visible: {root.activeSelf}\nText: {content.text}\n");
        Debug.Log("Street cutscene smoke test: " + (ok ? "PASS" : "FAIL"));
    }
}
#endif
