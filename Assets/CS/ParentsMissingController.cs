using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// Scene adapter for this story beat: existing GameFlag, nearest-point selection,
// dialogue UI, objective text and travel remain the owners of their respective systems.
[DefaultExecutionOrder(-175)]
public sealed class ParentsMissingController : MonoBehaviour
{
    public enum Action { None, Bed, Door, Neighbor, Witness, Manager, Notice, Guard }
    public const string Started = "PARENTS_MISSING_STARTED", Entered = "PARENTS_MISSING_HOME_ENTERED";
    public const string Bed = "PARENTS_MISSING_BED", Door = "PARENTS_MISSING_DOOR", HomeDone = "PARENTS_MISSING_HOME_DONE";
    public const string Neighbor = "PARENTS_MISSING_NEIGHBOR", Witness = "PARENTS_MISSING_WITNESS", Manager = "PARENTS_MISSING_MANAGER";
    public const string Records = "PARENTS_MISSING_RECORD_HINT", Completed = "PARENTS_MISSING_COMPLETED";
    public const string EntranceChecked = "PARENTS_MISSING_OFFICE_GATE";
    public static bool Active => GameFlag.Has(Started);
    public ParentsMissingStory story;
    public NewHomeSceneController home;
    public NewHomeQuestController oldQuest;
    public NewHomeEveningController oldEvening;
    public DialogueTextController dialogue;
    public ChapterEndingController transition;
    public TMP_Text objective;
    public GameObject family, residents;
    public AudioSource[] interiorMusic;
    public string exteriorScene = "New Home";
    public bool interior;
    public bool Busy { get; private set; }
    public int CurrentLine { get; private set; } = -1;
    public bool CanUse(Action action) => Active && !Busy && (action != Action.Bed || !GameFlag.Has(Bed));
    public string Label(Action action) => action == Action.Bed ? "調查床鋪" : action == Action.Door ?
        (GameFlag.Has(Door) ? "離開住處" : "調查門口") : action == Action.Manager ? "詢問管理員" : action == Action.Notice ? "閱讀公告" : action == Action.Guard ? "詢問守衛" : "打聽父母的下落";
    void Awake()
    {
        if (residents != null) residents.SetActive(Active);
        if (!Active || home == null) return;
        // Previous day systems and parent visuals stay intact for earlier story states.
        if (oldQuest != null) oldQuest.enabled = false;
        if (oldEvening != null) oldEvening.enabled = false;
        if (family != null) family.SetActive(false);
        foreach (var root in gameObject.scene.GetRootGameObjects())
            foreach (var d in root.GetComponentsInChildren<DialogueTextController>(true)) d.enabled = false;
        foreach (var music in interiorMusic ?? System.Array.Empty<AudioSource>())
            if (interior && music != null) music.volume *= .25f;
        NewHomeProgress.Initialized = NewHomeProgress.Arrived = NewHomeProgress.Built = NewHomeProgress.Delivered = true;
    }
    IEnumerator Start()
    {
        if (!Active || home == null) yield break;
        while (!home.openingFinished) yield return null;
        RefreshObjective();
        if (interior && !GameFlag.Has(Entered))
        {
            Busy = true; home.BeginCutscene();
            yield return Say(story.homeIntro); GameFlag.Set(Entered);
            yield return CompleteHomeIfReady(); Finish();
        }
        else if (interior && GameFlag.Has(Bed) && GameFlag.Has(Door) && !GameFlag.Has(HomeDone))
        { Busy = true; home.BeginCutscene(); yield return CompleteHomeIfReady(); Finish(); }
    }
    void LateUpdate() { if (Active && home != null) RefreshObjective(); }
    public void Perform(Action action, NewHomeTravelController travel)
    {
        if (!CanUse(action)) return;
        // First F investigates. Subsequent F retains the original, unrestricted exit.
        if (action == Action.Door && GameFlag.Has(Door)) { travel.Travel(); return; }
        Busy = true; home.BeginCutscene(); StartCoroutine(Interact(action));
    }
    IEnumerator Interact(Action action)
    {
        switch (action)
        {
            case Action.Bed: yield return Say(story.bed); GameFlag.Set(Bed); yield return CompleteHomeIfReady(); break;
            case Action.Door: yield return Say(story.door); GameFlag.Set(Door); yield return CompleteHomeIfReady(); break;
            case Action.Neighbor:
                if (!GameFlag.Has(HomeDone)) yield return Say(story.waitForInvestigation, story.neighborPortrait);
                else { yield return Say(story.neighbor); GameFlag.Set(Neighbor); }
                break;
            case Action.Witness:
                if (!GameFlag.Has(HomeDone)) yield return Say(story.waitForInvestigation, story.witnessPortrait);
                else if (!GameFlag.Has(Neighbor)) yield return Say(story.waitForNeighbor, story.witnessPortrait);
                else if (GameFlag.Has(Manager))
                {
                    yield return Say(story.records);
                    if (!GameFlag.Has(Records))
                    {
                        yield return Fade(.55f); yield return Say(story.ending);
                        GameFlag.Set(Records);
                        if (!story.requireOfficeEntrance) { GameFlag.Set(Completed); GameBroadcast.Send(Completed); }
                        yield return Fade(0);
                    }
                }
                else { yield return Say(story.witness); GameFlag.Set(Witness); }
                break;
            case Action.Notice: yield return Say(story.notice); break;
            case Action.Guard:
                if (!GameFlag.Has(Records) || GameFlag.Has(EntranceChecked)) yield return Say(story.guardWaiting);
                else
                {
                    yield return Say(story.guard);
                    GameFlag.Set(EntranceChecked);
                    if (!GameFlag.Has(Completed)) { GameFlag.Set(Completed); GameBroadcast.Send(Completed); }
                }
                break;
            case Action.Manager:
                if (!GameFlag.Has(Witness)) yield return Say(story.managerWaiting);
                else
                {
                    yield return Say(story.manager);
                    if (!GameFlag.Has(Manager)) { yield return Say(story.doubt); GameFlag.Set(Manager); }
                }
                break;
        }
        Finish();
    }
    IEnumerator CompleteHomeIfReady()
    {
        if (!GameFlag.Has(HomeDone) && GameFlag.Has(Bed) && GameFlag.Has(Door))
        { yield return Say(story.leaveHome); GameFlag.Set(HomeDone); }
    }
    void Finish() { dialogue.HideDialogue(); Busy = false; home.FinishOpening(); RefreshObjective(); }
    public IEnumerator BeginFromRation()
    {
        if (Busy) yield break;
        Busy = true;
        if (!Active) { yield return Fade(0); yield return Say(story.handoff); }
        yield return Fade(1);
        GameFlag.Set(Started);
        NewHomeProgress.Initialized = NewHomeProgress.Arrived = NewHomeProgress.Built = NewHomeProgress.Delivered = true;
        NewHomeProgress.Returning = false;
        SceneManager.LoadScene(exteriorScene);
    }
    IEnumerator Say(DialogueTextController.DialogueLine[] lines, Sprite portraitOverride = null)
    {
        foreach (var line in lines)
        {
            CurrentLine++;
            dialogue.ShowDialogue(line.speakerName, portraitOverride != null ? portraitOverride : line.speakerPortrait, line.content, StoryInput.ContinueHint);
            yield return StoryInput.WaitForAdvance();
        }
        dialogue.HideDialogue();
        yield return null;
    }
    IEnumerator Fade(float target)
    {
        var panel = transition.fadePanel; float start = panel.alpha;
        panel.blocksRaycasts = true;
        for (float t = 0; t < .5f; t += Time.unscaledDeltaTime)
        { panel.alpha = Mathf.Lerp(start, target, t / .5f); yield return null; }
        panel.alpha = target; panel.blocksRaycasts = target > 0;
    }
    public void RefreshObjective()
    {
        if (objective == null) return;
        objective.text = story.requireOfficeEntrance && GameFlag.Has(Records) && !GameFlag.Has(EntranceChecked) ? "前往管理所入口\n沿岔路右行，到管理所木柵門旁詢問守衛。" :
            GameFlag.Has(Completed) ? "尋找父母的下落\n調查管理所的人員調動紀錄。" :
            GameFlag.Has(Manager) ? "確認調動的說法\n返回路口，向目擊者詢問工作調動的紀錄。" :
            GameFlag.Has(Witness) ? "確認父母的去向\n向右側道路旁的組織管理員詢問。" :
            GameFlag.Has(Neighbor) ? "尋找父母\n到住處右側路口，向目擊者打聽。" :
            GameFlag.Has(HomeDone) ? "尋找父母\n向住處左側道路旁的鄰居打聽。" :
            interior ? $"尋找父母（{(GameFlag.Has(Bed) ? 1 : 0) + (GameFlag.Has(Door) ? 1 : 0)}/2）\n調查家裡的異常：床鋪與門口。" :
            "回到新家\n走到住處入口，按 F 進屋尋找父母。";
    }
}
