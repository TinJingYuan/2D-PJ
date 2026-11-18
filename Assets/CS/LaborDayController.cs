using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DefaultExecutionOrder(-150)]
public class LaborDayController : MonoBehaviour
{
    public int area; // 0 home, 1 assembly square, 2 cultivation area
    public PlayerMovement player;
    public ChapterEndingController transition;
    public DialogueTextController dialogue;
    public TMP_Text objective;
    public LaborDayLayout layout;
    [SerializeField] private Transform homeArrival, fieldArrival;
    private const string MorningDoor = "Spawn_MorningDoor";
    private const string AssemblyHome = "Spawn_AssemblyHome";
    private const string AssemblyField = "Spawn_AssemblyField";
    private const string FieldEntrance = "Spawn_FieldEntrance";
    public Sprite childPortrait, soldierPortrait, residentPortrait, fieldResidentPortrait;
    public string homeScene = "New Home Morning", squareScene = "New Home Assembly", fieldScene = "Cultivation Area";
    [TextArea] public string[] announcement = {
        "所有人到這裡集合！從今天起，每個人都必須接受組織的工作分配。",
        "各組到指定的地方工作，聽從帶隊人的安排，不准擅自離隊。",
        "小明，你到清理田地的工作組。先到右側土路會合，再跟著隊伍前往耕作區。",
        "其他人依照分組出發。現在開始行動！"
    };
    public CultivationWorkSite workSite;
    [SerializeField] private Collider2D rationInteractionArea;
    [SerializeField] private TMP_Text rationWorldLabel;
    [SerializeField] private DialogueTextController.ReplyOption[] foremanReplies;
    [Header("已保存的聚落提示 UI（農地沿用 WorkSite）")]
    public TMP_Text savedPrompt;
    public CultivationPresentation settlementPresentation;
    [Header("勞動日結束後圖文（僅 Morning 配置）")]
    public IllustratedStoryPlayer illustratedStory;
    public IllustratedStory weeksLaterStory;
    public IllustratedStory rationQuestionStory;
    public ParentsMissingController parentsMissing;
    public const string RationQuestionCompletedFlag = "PARENTS_RATION_QUESTION_DONE";
    public string weeksLaterCompletedBroadcast = "WEEKS_LATER_HOME_DONE";
    public bool InteractionBlocked => busy || speech != null || StoryInput.WorldBlocked;
    private NewHomePhysicsPolish physicsPolish;
    private bool busy = true, originalMovement, originalSimulation;
    private Rigidbody2D body;
    private Animator animator;
    private string[] speech;
    private string speaker;
    private Sprite portrait;
    private int line, openedFrame;
    private Action afterSpeech;
    private TMP_Text prompt;
    private GameObject promptCanvas;

    private void Awake()
    {
        physicsPolish = GetComponent<NewHomePhysicsPolish>();
        if(player==null)player=FindAnyObjectByType<PlayerMovement>();
        originalMovement=player!=null&&player.enabled;
        if(player!=null){body=player.GetComponent<Rigidbody2D>();animator=player.GetComponent<Animator>();}
        originalSimulation=body!=null&&body.simulated;
        Lock(true);
    }
    private IEnumerator Start()
    {
        yield return null;
        dialogue.HideDialogue();
        if(transition.titleGroup!=null)transition.titleGroup.alpha=0;
        var arrival = SceneDoorTrigger.TakeArrival(area == 0 ? MorningDoor : AssemblyHome, homeArrival)
            ?? SceneDoorTrigger.TakeArrival(area == 1 ? AssemblyField : FieldEntrance, fieldArrival);
        if (arrival == null)
            arrival = area == 0 ? null : area == 1 && !LaborDayProgress.Ration ? homeArrival : fieldArrival;
        if (player != null)
            player.PlaceAt(arrival != null ? arrival.position : new Vector3(0, -1.5f));
        BuildPrompt();layout.RefreshProgress();
        if(workSite!=null)workSite.Refresh();
        if(area!=0 && Camera.main!=null)Camera.main.orthographicSize=Mathf.Max(5,9/Camera.main.aspect);
        if(!(area==0 && LaborDayProgress.Finished && !LaborDayProgress.WeeksLaterCompleted)) yield return Fade(0);
        if(area==0 && LaborDayProgress.Finished)
        {
            if(!LaborDayProgress.WeeksLaterCompleted) yield return EndDay();
            else if(rationQuestionStory!=null && !GameFlag.Has(RationQuestionCompletedFlag)) yield return PlayRationQuestion();
            else if(parentsMissing!=null && GameFlag.Has(RationQuestionCompletedFlag)) yield return parentsMissing.BeginFromRation();
            else { busy=false; RefreshObjective(); }
        }
        else if(area==0&&!LaborDayProgress.Woke)
            Talk("屋外的喊聲",null,new[]{"所有人到外面集合！到中央空地，等候工作分配！"},()=>{LaborDayProgress.Woke=true;StoryProgress.Save();});
        else busy=false;
    }
    private void Update()
    {
        if (rationWorldLabel != null)
            rationWorldLabel.enabled = !InteractionBlocked && !IsAtRationTable();
        if (IllustratedStoryPlayer.HasActiveStory) return;
        if(speech!=null)
        {
            Lock(true);
            if(Time.frameCount!=openedFrame&&StoryInput.TryAdvance())
            {
                if(++line<speech.Length)ShowLine();
                else {speech=null;dialogue.HideDialogue();busy=false;var completion=afterSpeech;afterSpeech=null;completion?.Invoke();}
            }
            return;
        }
        Lock(busy);
        if(busy)return;
        RefreshObjective();
        // Authored stage-one endpoint: movement resumes, old rest/travel cannot loop.
        if(area==0 && LaborDayProgress.Finished && LaborDayProgress.WeeksLaterCompleted){prompt.text="";return;}
        if(area==2 && workSite!=null && workSite.Handle(this, player, prompt, Time.deltaTime))return;
        Vector2 target;string label;Action action;
        ChooseInteraction(out target,out label,out action);
        bool near=player!=null&&Vector2.Distance(player.transform.position,target)<=1.2f;
        if (area == 2 && LaborDayProgress.Reported && !LaborDayProgress.Ration)
            near = IsAtRationTable();
        if (!near && ShowRationRestriction()) return;
        string message = near ? "按 F " + label : "";
        if (area == 2 && workSite?.presentation != null)
            workSite.presentation.PromptAt(message, target);
        else
            prompt.text = message;
        if (settlementPresentation != null) settlementPresentation.PromptAt(message, target);
        if(near&&StoryInput.TryInteract())action?.Invoke();
    }
    public Vector2 RationLocation => rationInteractionArea != null
        ? (Vector2)rationInteractionArea.bounds.center : LaborDayLayout.RationPoint;

    private bool IsAtRationTable()
    {
        if (player == null || Vector2.Distance(player.transform.position, RationLocation) > 1.2f)
            return false;
        var range = rationInteractionArea != null ? rationInteractionArea : physicsPolish?.RationInteractionArea;
        return range == null || range.OverlapPoint(player.transform.position);
    }

    internal bool ShowRationRestriction()
    {
        if (area != 2 || LaborDayProgress.Reported || !IsAtRationTable() || workSite?.presentation == null)
            return false;

        bool needsReport = LaborDayProgress.Briefed && LaborDayProgress.Total(LaborDayProgress.Sown) == 6;
        workSite.presentation.NoticeAt(needsReport ? "先向帶隊居民回報工作。" : "完成今日工作後才能領取配給。",
            RationLocation);
        return true;
    }

    private void ChooseInteraction(out Vector2 target,out string label,out Action action)
    {
        if(area==0)
        {
            if(LaborDayProgress.Ration){target=new Vector2(3,1.2f);label="休息，結束今天";action=()=>Talk("小明",childPortrait,new[]{"今天的工作總算結束了。明天，還得再去集合……"},()=>StartCoroutine(EndDay()));}
            else{target=new Vector2(0,-2.8f);label="出門參加集合";action=()=>Travel(squareScene);}
            return;
        }
        if(area==1)
        {
            if(!LaborDayProgress.Assembled){target=LaborDayLayout.AssemblyPoint;label="參加集合";action=()=>Talk("組織幹部",soldierPortrait,announcement,()=>StartCoroutine(Disperse()));}
            else if(LaborDayProgress.Ration){target=LaborDayLayout.HomePoint;label="返回住所";action=()=>Travel(homeScene);}
            else{target=LaborDayLayout.TeamPoint;label="與工作組會合";action=()=>Talk("帶隊居民",residentPortrait,new[]{"分到清理田地的人跟我來。沿著這條土路，前面就是耕作區。"},()=>Travel(fieldScene));}
            return;
        }
        if(!LaborDayProgress.Briefed){target=LaborDayLayout.ForemanPoint;label="報到";action=()=>Talk("帶隊居民",residentPortrait,new[]{"先清理四處雜草與石塊，再完成六段翻土和播種。工作完成後回來報告。","食物由管理處的糧食儲備配給，今天播下的種子還需要很久才能收成。"},()=>StartCoroutine(FinishBriefing()));}
        else if(LaborDayProgress.Count<3)
        {
            int nearest=-1;float best=float.MaxValue;
            for(int i=0;i<3;i++)if(!LaborDayProgress.Cleared[i]){float d=Vector2.Distance(player.transform.position,LaborDayLayout.WorkPoints[i]);if(d<best){best=d;nearest=i;}}
            int index=nearest;target=LaborDayLayout.WorkPoints[index];label="清理雜草";action=()=>StartCoroutine(ClearWeeds(index));
        }
        else if(!LaborDayProgress.Reported){target=LaborDayLayout.ForemanPoint;label="回報工作";action=()=>Talk("帶隊居民",residentPortrait,new[]{"清理、翻土和播種都完成了。到配給桌領取管理處儲糧，再返回住處。"},()=>{LaborDayProgress.TryReport();});}
        else if(!LaborDayProgress.Ration){target=RationLocation;label="領取配給";action=()=>Talk("小明",childPortrait,new[]{"忙了這麼久，只有這些嗎……先帶回去吧。"},()=>{LaborDayProgress.TryTakeRation();});}
        else{target=LaborDayLayout.ExitPoint;label="返回聚落";action=()=>Travel(squareScene);}
    }
    private void RefreshObjective()
    {
        if(area==0 && GameFlag.Has(RationQuestionCompletedFlag)){objective.text="父母質疑糧食配給\n本段劇情結束｜可自由移動，後續事件尚未開始。";return;}
        if(area==0 && LaborDayProgress.WeeksLaterCompleted){objective.text="數週後——逐漸安定的新家\n本階段結束｜下一段劇情尚未製作。";return;}
        if(area==2 && workSite!=null && LaborDayProgress.Briefed && !LaborDayProgress.Reported){objective.text=workSite.Objective;return;}
        objective.text=area==0?(LaborDayProgress.Ration?"返回住所完成\n到右側睡鋪按 F 休息。":"前往集合廣場\n走到下方門口，按 F 出門。"):
            area==1?(!LaborDayProgress.Assembled?"前往集合廣場\n走到人群後方，靠近集合位置按 F 參加集合。":LaborDayProgress.Ration?"返回住所\n回到左上方的居住地，按 F 進屋。":"與工作組會合\n前往右側土路，靠近隊伍後按 F。"):
            !LaborDayProgress.Briefed?"向帶隊居民報到\n前往左側的帶隊居民，按 F 交談。":LaborDayProgress.Count<3?$"清理田地（{LaborDayProgress.Count}/3）\n靠近中央的雜草，按 F 清理。":!LaborDayProgress.Reported?"清理完成\n返回左側帶隊居民，按 F 回報。":!LaborDayProgress.Ration?"領取配給\n今日工作已完成。到左下方木桌按 F 領取糧食。":"返回住所\n走到配給桌左側的離場路牌，按 F 返回聚落。";
    }
    public void Talk(string name,Sprite image,string[] lines,Action done)
    {
        busy=true;Lock(true);prompt.text="";objective.text="";
        speaker=name;portrait=image;speech=lines;line=0;afterSpeech=done;openedFrame=Time.frameCount;ShowLine();
    }
    private void ShowLine(){dialogue.ShowDialogue(speaker,portrait,speech[line],line==speech.Length-1?"Space 繼續行動":StoryInput.ContinueHint);}
    private IEnumerator FinishBriefing()
    {
        busy = true;
        yield return dialogue.ChooseReply("帶隊居民", residentPortrait, "開始前，你還想問什麼？", foremanReplies);
        LaborDayProgress.Briefed = true;
        StoryProgress.Save();
        busy = false;
    }

    private IEnumerator Disperse()
    {
        busy=true;Lock(true);yield return Fade(1);
        LaborDayProgress.Assembled=true;StoryProgress.Save();layout.RefreshProgress();
        yield return new WaitForSecondsRealtime(.4f);yield return Fade(0);busy=false;
    }
    private IEnumerator ClearWeeds(int index)
    {
        if(LaborDayProgress.Cleared[index])yield break;
        busy=true;Lock(true);prompt.text="";
        float elapsed=0;
        while(elapsed<1.5f){elapsed+=Time.deltaTime;objective.text=$"正在清理雜草…… {Mathf.Min(100,Mathf.FloorToInt(elapsed/1.5f*100))}%";yield return null;}
        LaborDayProgress.TryClear(index);layout.RefreshProgress();busy=false;
    }
    private void Travel(string destination)
    {
        if(!Application.CanStreamedLevelBeLoaded(destination)){Debug.LogError("場景未加入建置清單："+destination,this);busy=false;return;}
        StartCoroutine(Load(destination));
    }
    private IEnumerator Load(string destination)
    {
        busy=true;Lock(true);prompt.text="";objective.text="";
        yield return Fade(1);
        SceneDoorTrigger.PendingArrivalDoor = destination == homeScene ? MorningDoor :
            destination == fieldScene ? FieldEntrance : area == 0 ? AssemblyHome : AssemblyField;
        SceneManager.LoadScene(destination);
    }
    private IEnumerator EndDay()
    {
        busy=true;Lock(true);prompt.text="";objective.text="";
        yield return Fade(1);
        LaborDayProgress.Finished=true;
        StoryProgress.Save();
        if(illustratedStory==null || !illustratedStory.Play(weeksLaterStory,LaborDayProgress.WeeksLaterPage,
            page=>{LaborDayProgress.WeeksLaterPage=page;StoryProgress.Save();},
            ()=>StartCoroutine(FinishWeeksLater())))
        {
            Debug.LogError("[LaborDay] 數週後圖文尚未正確配置；保留進度，恢復控制。",this);
            yield return Fade(0);busy=false;Lock(false);
            objective.text="圖文尚未配置完成；請檢查 Morning 的圖文引用。";
        }
    }
    private IEnumerator FinishWeeksLater()
    {
        LaborDayProgress.WeeksLaterCompleted=true;
        StoryProgress.Save();
        // Preserve the existing completion broadcast before the next authored sequence.
        GameBroadcast.Send(weeksLaterCompletedBroadcast);
        if(rationQuestionStory!=null && !GameFlag.Has(RationQuestionCompletedFlag))
        {yield return PlayRationQuestion();yield break;}
        yield return Fade(0);
        busy=false;Lock(false);RefreshObjective();
    }
    private IEnumerator PlayRationQuestion()
    {
        busy=true;Lock(true);prompt.text="";objective.text="";
        yield return Fade(1);
        if(illustratedStory==null || !illustratedStory.Play(rationQuestionStory,LaborDayProgress.RationQuestionPage,
            page=>{LaborDayProgress.RationQuestionPage=page;StoryProgress.Save();},
            ()=>StartCoroutine(FinishRationQuestion())))
        {
            Debug.LogError("[LaborDay] 父母配給圖文引用不完整；保留進度。",this);
            yield return Fade(0);busy=false;Lock(false);
        }
    }
    private IEnumerator FinishRationQuestion()
    {
        GameFlag.Set(RationQuestionCompletedFlag);
        GameBroadcast.Send(RationQuestionCompletedFlag);
        if(parentsMissing!=null) { yield return parentsMissing.BeginFromRation(); yield break; }
        yield return Fade(0);busy=false;Lock(false);RefreshObjective();
    }
    private IEnumerator Fade(float target)
    {
        var panel=transition.fadePanel;float start=panel.alpha;
        panel.blocksRaycasts=true;
        for(float t=0;t<1;t+=Time.unscaledDeltaTime){panel.alpha=Mathf.Lerp(start,target,t);yield return null;}
        panel.alpha=target;panel.blocksRaycasts=target>0;
    }
    private void Lock(bool value)
    {
        if(player!=null)player.enabled=!value&&originalMovement;
        if(body!=null){if(value)body.linearVelocity=Vector2.zero;body.simulated=!value&&originalSimulation;}
        if(value&&animator!=null)animator.SetBool("IsMoving",false);
    }
    private void BuildPrompt()
    {
        if(savedPrompt!=null){prompt=savedPrompt;promptCanvas=prompt.canvas.gameObject;return;}
        if(workSite!=null && workSite.prompt!=null){prompt=workSite.prompt;promptCanvas=prompt.canvas.gameObject;return;}
        promptCanvas=new GameObject("LaborInteractionPrompt",typeof(Canvas));
        var canvas=promptCanvas.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=80;
        var go=new GameObject("Prompt",typeof(RectTransform),typeof(TextMeshProUGUI));go.transform.SetParent(promptCanvas.transform,false);
        prompt=go.GetComponent<TextMeshProUGUI>();prompt.font=layout.font;prompt.fontSize=28;prompt.alignment=TextAlignmentOptions.Center;
        prompt.rectTransform.anchorMin=new Vector2(.1f,.22f);prompt.rectTransform.anchorMax=new Vector2(.9f,.3f);prompt.rectTransform.offsetMin=prompt.rectTransform.offsetMax=Vector2.zero;prompt.raycastTarget=false;
    }
    private void OnDisable(){Lock(false);}
    private void OnDestroy(){if(promptCanvas!=null && workSite==null && savedPrompt==null)Destroy(promptCanvas);}
}
