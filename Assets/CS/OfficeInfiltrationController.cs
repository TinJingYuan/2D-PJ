using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Stage-specific adapter; GameFlag owns progress, NewHome owns targeting/locking,
// DialogueTextController owns the existing dialogue UI, ChapterEndingController owns the ending.
[DefaultExecutionOrder(-150)]
public sealed class OfficeInfiltrationController : MonoBehaviour
{
    public enum Action { EnterOffice, Register, Cabinet, ExitOffice }
    public const string Started="OFFICE_INFILTRATION_STARTED", Entered="OFFICE_INFILTRATION_ENTERED", RegisterRead="OFFICE_REGISTER_ABSENT", TransferRead="OFFICE_TRANSFER_CLUE", Returned="OFFICE_ESCAPE_STARTED", Completed="OFFICE_INFILTRATION_COMPLETED";
    public static bool Active=>GameFlag.Has(Started);
    public static bool Eligible=>GameFlag.Has(ParentsMissingController.Completed)||Active;
    public NewHomeSceneController home;
    public ParentsMissingController previousStory;
    public OfficeInfiltrationStory story;
    public DialogueTextController dialogue;
    public ChapterEndingController transition;
    public TMP_Text objective, endingTitle;
    public GameObject stageWorld;
    public GameObject[] legacyPeople, closedGate;
    public NewHomeInteractionPoint[] stagePoints;
    public StealthPatrolGuard[] guards;
    public Transform approachCheckpoint, escapeCheckpoint, safeZone, indoorSpawn;
    public float safeRadius=.8f, retryGrace=2.5f;
    public Rect entranceApproach=new Rect(5.05f,.95f,1.2f,.7f);
    public CanvasGroup documentGroup;
    public Image documentImage;
    public bool interior;
    public string interiorScene="ManagementOfficeInterior", exteriorScene="New Home";
    public bool Busy{get;private set;}
    bool initialized; float protectedUntil;
    bool Escaping=>GameFlag.Has(Returned);
    public bool GuardsRunning=>initialized&&!interior&&!Busy&&!GameFlag.Has(Completed)&&home.openingFinished;
    public bool CanDetect=>GuardsRunning&&Time.unscaledTime>=protectedUntil&&(home.dialogueRoot==null||!home.dialogueRoot.activeInHierarchy);
    private Collider2D escapeSafeTrigger;

    void Awake()
    {
        if (safeZone != null) escapeSafeTrigger = safeZone.GetComponent<Collider2D>();
        if (stageWorld != null) stageWorld.SetActive(false);
        if (documentGroup != null) documentGroup.alpha = 0;
    }

    private bool IsInEscapeSafeZone()
    {
        Vector2 position = home.player.transform.position;
        if (escapeSafeTrigger != null)
            return escapeSafeTrigger.OverlapPoint(position);

        return safeZone != null && Vector2.Distance(position, safeZone.position) <= safeRadius;
    }
    internal bool PrepareIndoorArrival()
    {
        if (!interior || GameFlag.Has(WarehouseRevoltController.Revolt)) return false;
        if (!Eligible)
        {
            objective.text = "管理所\n請從第三階段主線進入，或使用第四階段預覽入口。";
            return false;
        }

        Busy = true;
        transition.fadePanel.alpha = 1f;
        transition.fadePanel.blocksRaycasts = true;
        Initialize();
        GameFlag.Set(Entered);
        Teleport(indoorSpawn);
        RefreshObjective();
        return true;
    }

    internal IEnumerator RevealIndoorArrival()
    {
        yield return Fade(0);
        Finish();
    }
    void Update()
    {
        if(!initialized&&!interior&&Eligible&&home.openingFinished&&(previousStory==null||!previousStory.Busy)){
            bool first=!Active;Initialize();StartCoroutine(EnterExterior(first));
        }
        if(!initialized)return;
        RefreshObjective();
        if(!interior&&Escaping&&!Busy&&!GameFlag.Has(Completed)&&home.openingFinished&&IsInEscapeSafeZone()){Busy=true;home.BeginCutscene();StartCoroutine(EndStage());}
    }
    void Initialize()
    {
        initialized=true;
        if(previousStory!=null)previousStory.enabled=false;
        if(stageWorld!=null)stageWorld.SetActive(true);
        foreach(var go in legacyPeople)if(go!=null)go.SetActive(false);
        foreach(var go in closedGate)if(go!=null)go.SetActive(false);
        home.interactionPoints=stagePoints;
        dialogue.enabled=false;
        transition.onEndingFinished.AddListener(FinishEnding);
        foreach(var guard in guards)if(guard!=null)guard.ResetRoute(Escaping);
        GameBroadcast.SendPending();
    }
    public bool PrepareEscapeArrival()
    {
        if (interior || !Escaping || initialized)
            return false;

        Busy = true;
        Initialize();
        Teleport(escapeCheckpoint);
        RefreshObjective();
        return true;
    }

    public IEnumerator CompleteEscapeArrival()
    {
        if (!GameFlag.Has("OFFICE_ESCAPE_INTRO"))
        {
            yield return Say(story.escapeIntro);
            GameFlag.Set("OFFICE_ESCAPE_INTRO");
        }

        protectedUntil = Time.unscaledTime + retryGrace;
        Finish();
    }

    IEnumerator EnterExterior(bool first)
    {
        Busy=true;home.BeginCutscene();
        if(first){GameFlag.Set(Started);yield return Say(story.intro);yield return Fade(1);Teleport(approachCheckpoint);yield return Fade(0);}
        else if (Escaping)
        {
            Teleport(escapeCheckpoint);
            yield return CompleteEscapeArrival();
            yield break;
        }
        else Teleport(approachCheckpoint);
        protectedUntil=Time.unscaledTime+retryGrace;Finish();
    }
    public bool CanUse(Action action)
    {
        if(!initialized||Busy||!home.openingFinished)return false;
        if(action==Action.EnterOffice)return !interior&&!Escaping&&!GameFlag.Has(Completed)&&entranceApproach.Contains(home.player.transform.position);
        return interior;
    }
    public string Label(Action a)=>a==Action.EnterOffice?"進入管理所":a==Action.Register?"調查調動登記簿":a==Action.Cabinet?"調查文件櫃":"離開管理所";
    public void Perform(Action action)
    {
        if(!CanUse(action))return;
        Busy=true;home.BeginCutscene();StartCoroutine(Interact(action));
    }
    IEnumerator Interact(Action action)
    {
        if(action==Action.EnterOffice){yield return Load(interiorScene,Entered);yield break;}
        if (action == Action.Register)
            yield return dialogue.InspectDocument(documentGroup, documentImage, story.registerCloseup,
                GameFlag.Has(RegisterRead) ? story.registerRepeat : story.register, () => GameFlag.Set(RegisterRead));
        else if(action==Action.Cabinet){
            if(!GameFlag.Has(RegisterRead))yield return Say(story.cabinetLocked);
            else yield return dialogue.InspectDocument(documentGroup, documentImage, story.transferCloseup,
                GameFlag.Has(TransferRead) ? story.transferRepeat : story.transfer, () => GameFlag.Set(TransferRead));
        }
        else if(action==Action.ExitOffice){
            if(!GameFlag.Has(TransferRead))yield return Say(story.exitLocked);
            else{yield return Load(exteriorScene,Returned);yield break;}
        }
        Finish();
    }
    IEnumerator Load(string destination,string flag)
    {
        if(!Application.CanStreamedLevelBeLoaded(destination)){Debug.LogError("第四階段場景未加入 Scene List："+destination,this);Finish();yield break;}
        yield return Fade(1);GameFlag.Set(flag);GameBroadcast.SetPending(flag);SceneManager.LoadScene(destination);
    }
    public void Caught(){if(!CanDetect)return;Busy=true;home.BeginCutscene();StartCoroutine(Retry());}
    IEnumerator Retry()
    {
        dialogue.ShowDialogue("",null,"被守衛發現了！"," ");yield return new WaitForSecondsRealtime(.8f);
        yield return Fade(1);dialogue.HideDialogue();Teleport(Escaping?escapeCheckpoint:approachCheckpoint);
        foreach(var guard in guards)if(guard!=null)guard.ResetRoute(Escaping);
        yield return Fade(0);protectedUntil=Time.unscaledTime+retryGrace;Finish();
    }
    IEnumerator EndStage()
    {
        yield return Say(story.ending);GameFlag.Set(Completed);GameBroadcast.Send(Completed);
        transition.PlayEnding(false);
    }
    void FinishEnding(){if(!initialized||!GameFlag.Has(Completed))return;StartCoroutine(RevealEnding());}
    IEnumerator RevealEnding()
    {
        var truth = GetComponent<TruthInvestigationController>();
        bool continued = truth != null && truth.isActiveAndEnabled && truth.PrepareArrival();
        yield return Fade(0);
        if (continued) home.FinishOpening();
        else Finish();
    }
    void Finish(){dialogue.HideDialogue();Busy=false;home.FinishOpening();RefreshObjective();}
    void Teleport(Transform anchor)
    {
        if(anchor==null)return;
        home.player.PlaceAt(anchor.position);
    }
    IEnumerator Say(DialogueTextController.DialogueLine[] lines)
    {
        foreach(var line in lines){
            dialogue.ShowDialogue(line.speakerName,line.speakerPortrait,line.content,StoryInput.ContinueHint);
            yield return StoryInput.WaitForAdvance();
        }
        dialogue.HideDialogue();yield return null;
    }
    IEnumerator Fade(float to)
    {
        var panel=transition.fadePanel;float from=panel.alpha;panel.blocksRaycasts=true;
        for(float t=0;t<.4f;t+=Time.unscaledDeltaTime){panel.alpha=Mathf.Lerp(from,to,t/.4f);yield return null;}
        panel.alpha=to;panel.blocksRaycasts=to>0;
    }
    void RefreshObjective()
    {
        objective.text=GameFlag.Has(Completed)?"尋找父母與糧食線索\n父母的去向與糧食存放地，仍有待查明。":
            !interior&&Escaping?"避開守衛，離開管理所\n沿小路返回聚落，再向北走到住處正右側、與房屋同一排的安全區。":
            GameFlag.Has(TransferRead)?"離開管理所\n走到下方出口按 F，小心室外守衛。":
            GameFlag.Has(RegisterRead)?"繼續調查管理所\n走到右上方文件櫃前，按 F 查看糧食文件。":
            interior?"調查管理所內的調動紀錄\n走到左上方辦公桌前，按 F 查看登記簿。":
            "尋找進入管理所的方法\n觀察巡邏，利用木料與圍籬遮擋視線，繞到入口按 F。";
    }
    void OnDestroy(){if(transition!=null)transition.onEndingFinished.RemoveListener(FinishEnding);}
}
