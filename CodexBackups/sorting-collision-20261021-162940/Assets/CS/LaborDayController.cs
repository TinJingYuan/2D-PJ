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
    public Sprite childPortrait, soldierPortrait, residentPortrait;
    public string homeScene = "New Home Morning", squareScene = "New Home Assembly", fieldScene = "Cultivation Area";
    [TextArea] public string[] announcement = {
        "所有人到這裡集合！從今天起，每個人都必須接受組織的工作分配。",
        "各組到指定的地方工作，聽從帶隊人的安排，不准擅自離隊。",
        "小明，你到清理田地的工作組。先到右側土路會合，再跟著隊伍前往耕作區。",
        "其他人依照分組出發。現在開始行動！"
    };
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
        if(player!=null)player.transform.position=area==0?new Vector2(0,-1.5f):area==1?(LaborDayProgress.Ration?LaborDayLayout.TeamPoint:LaborDayLayout.HomePoint):LaborDayLayout.ExitPoint;
        BuildPrompt();layout.RefreshProgress();
        if(area!=0 && Camera.main!=null)Camera.main.orthographicSize=Mathf.Max(5,9/Camera.main.aspect);
        yield return Fade(0);
        if(area==0&&!LaborDayProgress.Woke)
            Talk("屋外的喊聲",soldierPortrait,new[]{"所有人到外面集合！到中央空地，等候工作分配！"},()=>{LaborDayProgress.Woke=true;});
        else busy=false;
    }
    private void Update()
    {
        if(speech!=null)
        {
            Lock(true);
            if(Time.frameCount!=openedFrame&&Keyboard.current!=null&&Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                if(++line<speech.Length)ShowLine();
                else {speech=null;dialogue.HideDialogue();busy=false;var completion=afterSpeech;afterSpeech=null;completion?.Invoke();}
            }
            return;
        }
        Lock(busy);
        if(busy)return;
        RefreshObjective();
        Vector2 target;string label;Action action;
        ChooseInteraction(out target,out label,out action);
        bool near=player!=null&&Vector2.Distance(player.transform.position,target)<=1.2f;
        prompt.text=near?"按 F "+label:"";
        if(near&&Keyboard.current!=null&&Keyboard.current.fKey.wasPressedThisFrame)action?.Invoke();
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
        if(!LaborDayProgress.Briefed){target=LaborDayLayout.ForemanPoint;label="報到";action=()=>Talk("帶隊居民",residentPortrait,new[]{"先把這三處雜草清乾淨。靠近雜草按 F，清理完再回來找我。"},()=>LaborDayProgress.Briefed=true);}
        else if(LaborDayProgress.Count<3)
        {
            int nearest=-1;float best=float.MaxValue;
            for(int i=0;i<3;i++)if(!LaborDayProgress.Cleared[i]){float d=Vector2.Distance(player.transform.position,LaborDayLayout.WorkPoints[i]);if(d<best){best=d;nearest=i;}}
            int index=nearest;target=LaborDayLayout.WorkPoints[index];label="清理雜草";action=()=>StartCoroutine(ClearWeeds(index));
        }
        else if(!LaborDayProgress.Reported){target=LaborDayLayout.ForemanPoint;label="回報工作";action=()=>Talk("帶隊居民",residentPortrait,new[]{"這一塊清好了。去出口旁的配給桌領食物，然後回住處。"},()=>{LaborDayProgress.TryReport();});}
        else if(!LaborDayProgress.Ration){target=LaborDayLayout.RationPoint;label="領取配給";action=()=>Talk("小明",childPortrait,new[]{"忙了這麼久，只有這些嗎……先帶回去吧。"},()=>{LaborDayProgress.TryTakeRation();});}
        else{target=LaborDayLayout.ExitPoint;label="返回聚落";action=()=>Travel(squareScene);}
    }
    private void RefreshObjective()
    {
        objective.text=area==0?(LaborDayProgress.Ration?"返回住所完成\n到右側睡鋪按 F 休息。":"前往集合廣場\n走到下方門口，按 F 出門。"):
            area==1?(!LaborDayProgress.Assembled?"前往集合廣場\n走到人群後方，靠近集合位置按 F 參加集合。":LaborDayProgress.Ration?"返回住所\n回到左上方的居住地，按 F 進屋。":"與工作組會合\n前往右側土路，靠近隊伍後按 F。"):
            !LaborDayProgress.Briefed?"向帶隊居民報到\n前往左側的帶隊居民，按 F 交談。":LaborDayProgress.Count<3?$"清理田地（{LaborDayProgress.Count}/3）\n靠近中央的雜草，按 F 清理。":!LaborDayProgress.Reported?"清理完成\n返回左側帶隊居民，按 F 回報。":!LaborDayProgress.Ration?"領取配給\n到左下方配給桌按 F。":"返回住所\n從左下方出口按 F 返回聚落。";
    }
    private void Talk(string name,Sprite image,string[] lines,Action done)
    {
        busy=true;Lock(true);prompt.text="";objective.text="";
        speaker=name;portrait=image;speech=lines;line=0;afterSpeech=done;openedFrame=Time.frameCount;ShowLine();
    }
    private void ShowLine(){dialogue.ShowDialogue(speaker,portrait,speech[line],line==speech.Length-1?"按空白鍵繼續行動":"按空白鍵繼續");}
    private IEnumerator Disperse()
    {
        busy=true;Lock(true);yield return Fade(1);
        LaborDayProgress.Assembled=true;layout.RefreshProgress();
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
        yield return Fade(1);SceneManager.LoadScene(destination);
    }
    private IEnumerator EndDay()
    {
        busy=true;Lock(true);yield return Fade(1);LaborDayProgress.Finished=true;
        // Deliberate endpoint until the following chapter is authored.
        objective.text = "";
        var cover = new GameObject("DayEndBlack", typeof(RectTransform), typeof(Image));
        cover.transform.SetParent(promptCanvas.transform, false);
        cover.transform.SetAsFirstSibling();
        var rect = cover.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        cover.GetComponent<Image>().color = Color.black;
        prompt.rectTransform.anchorMin = new Vector2(.15f,.35f);
        prompt.rectTransform.anchorMax = new Vector2(.85f,.65f);
        prompt.text = "本日結束\n\n勞動的一天結束了。\n我們回到簡陋的住所，等待下一次集合。";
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
        promptCanvas=new GameObject("LaborInteractionPrompt",typeof(Canvas));
        var canvas=promptCanvas.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=80;
        var go=new GameObject("Prompt",typeof(RectTransform),typeof(TextMeshProUGUI));go.transform.SetParent(promptCanvas.transform,false);
        prompt=go.GetComponent<TextMeshProUGUI>();prompt.font=layout.font;prompt.fontSize=28;prompt.alignment=TextAlignmentOptions.Center;
        prompt.rectTransform.anchorMin=new Vector2(.1f,.22f);prompt.rectTransform.anchorMax=new Vector2(.9f,.3f);prompt.rectTransform.offsetMin=prompt.rectTransform.offsetMax=Vector2.zero;prompt.raycastTarget=false;
    }
    private void OnDisable(){Lock(false);}
    private void OnDestroy(){if(promptCanvas!=null)Destroy(promptCanvas);}
}
