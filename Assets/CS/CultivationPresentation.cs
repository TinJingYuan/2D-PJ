using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Presentation only. All task state and target selection remain in LaborDay / WorkSite.
public sealed class CultivationPresentation : MonoBehaviour
{
    public LaborDayController controller;
    public CultivationWorkSite site;
    public Canvas canvas;
    public CanvasGroup hudGroup, promptGroup, completionGroup;
    public RectTransform promptPanel, completionPanel, progressGroup, keyBox;
    public TMP_Text chapter, title, description, count, actionText, keyText, completionText;
    public Image objectiveFill;
    [Min(.01f)] public float promptFadeSeconds = .15f;
    public Vector2 promptOffset = new Vector2(0, 68);
    [Header("其他聚落場景：只讀既有 UI，無任務判定")]
    public TMP_Text sourceObjective;
    public NewHomeSceneController homeController;
    [SerializeField] private TruthInvestigationController graveGuidance;
    public string sceneChapter = "聚落生活";
    string requested = "";
    Vector3 target, completedAt;
    float completionUntil, completionDuration;
    bool informationalPrompt, stageCompletion;

    public bool ShowingStageCompletion => stageCompletion && Time.unscaledTime < completionUntil;

    public void PromptAt(string text, Vector3 position)
    {
        requested = text ?? "";
        target = position;
        informationalPrompt = false;
    }

    public void NoticeAt(string text, Vector3 position)
    {
        PromptAt(text, position);
        informationalPrompt = true;
    }

    public void HidePrompt() { requested = ""; }

    public void CompleteAt(Vector3 position, string message = null)
    {
        completedAt = position;
        stageCompletion = !string.IsNullOrEmpty(message);
        completionDuration = stageCompletion ? 1.05f : .65f;
        completionUntil = Time.unscaledTime + completionDuration;
        completionText.text = stageCompletion ? message : "+1";
        completionPanel.sizeDelta = new Vector2(stageCompletion ? 260 : 90, 34);
    }

    void LateUpdate()
    {
        if (canvas == null) return;
        if (site == null && sourceObjective != null) { UpdateSettlement(); return; }
        if (controller == null || site == null) return;
        bool blocked = controller.InteractionBlocked;
        RefreshHud();
        hudGroup.alpha = blocked || ShowingStageCompletion ? 0 : 1;
        bool visible = !blocked && !site.FeedbackActive && !string.IsNullOrEmpty(requested);
        if (visible)
        {
            bool hold = !informationalPrompt && requested.StartsWith("[按住 F]");
            keyBox.gameObject.SetActive(!informationalPrompt);
            keyText.text = hold ? "按住 F" : "F";
            keyBox.sizeDelta = new Vector2(hold ? 82 : 40, 34);
            promptPanel.sizeDelta = new Vector2(informationalPrompt ? 425 : 330, 50);
            actionText.text = requested.Replace("[按住 F]", "").Replace("[F]", "").Replace("按 F ", "").Trim();
            actionText.rectTransform.offsetMin = new Vector2(informationalPrompt ? 20 : hold ? 106 : 64, 0);
            Place(promptPanel, target, promptOffset);
        }
        // Dialogue / scene transitions hide immediately; proximity changes use a short fade.
        promptGroup.alpha = blocked ? 0 : Mathf.MoveTowards(promptGroup.alpha, visible ? 1 : 0, Time.unscaledDeltaTime / promptFadeSeconds);
        if (promptGroup.alpha <= 0) actionText.text = "";
        float remaining = completionUntil - Time.unscaledTime;
        completionGroup.alpha = blocked ? 0 : Mathf.Clamp01(remaining / .22f);
        if (remaining > 0) Place(completionPanel, completedAt, new Vector2(0, 46 + (completionDuration - remaining) * 16));
    }

    public void RefreshHud()
    {
        if (site == null && sourceObjective != null) { RefreshSettlementHud(); return; }
        int n = 0, total = 0;
        string heading, detail;
        if (!LaborDayProgress.Briefed) { heading = "向帶隊居民報到"; detail = "到田地左側，靠近帶隊居民按 F 交談。"; }
        else if (LaborDayProgress.Count < 4) { heading = "清理荒地"; detail = "靠近田畦裡的雜草或石塊，按 F 清理。"; n = LaborDayProgress.Count; total = 4; }
        else if (!LaborDayProgress.ResidentHeard) { heading = "聽居民說話"; detail = "暫停片刻，聽聽居民的心聲。"; }
        else if (LaborDayProgress.Total(LaborDayProgress.Tilled) >= 3 && !LaborDayProgress.PatrolHeard) { heading = "軍人巡查"; detail = "等候巡查結束，再繼續工作。"; }
        else if (LaborDayProgress.Total(LaborDayProgress.Tilled) < 6) { heading = "翻土作業"; detail = "靠近土塊，按住 F 直到進度條滿。"; n = LaborDayProgress.Total(LaborDayProgress.Tilled); total = 6; }
        else if (LaborDayProgress.Total(LaborDayProgress.Sown) < 6) { heading = "播種作業"; detail = "靠近翻好的小土穴，按 F 播種。"; n = LaborDayProgress.Total(LaborDayProgress.Sown); total = 6; }
        else if (!LaborDayProgress.Reported) { heading = "回報工作"; detail = "到田地左側找帶隊居民，按 F 回報。"; }
        else if (!LaborDayProgress.Ration) { heading = "領取配給"; detail = "到左下方配給桌，按 F 領取糧食。"; }
        else { heading = "返回聚落"; detail = "到左側離場路牌，按 F 返回聚落。"; }
        chapter.text = "聚落生活／集體勞動";
        title.text = heading;
        description.text = detail;
        progressGroup.gameObject.SetActive(total > 0);
        count.text = total > 0 ? $"{n} / {total}" : "";
        objectiveFill.fillAmount = total > 0 ? (float)n / total : 0;
    }

    // Adapter for existing NewHome/Labor controllers; no input or target selection here.
    bool SettlementBlocked => StoryInput.WorldBlocked || !sourceObjective.gameObject.activeInHierarchy ||
        (controller != null && controller.InteractionBlocked) ||
        (homeController != null && (!homeController.openingFinished ||
            (homeController.dialogueRoot != null && homeController.dialogueRoot.activeInHierarchy)));
    void UpdateSettlement()
    {
        bool blocked=SettlementBlocked;
        RefreshSettlementHud();
        float objectiveAlpha = string.IsNullOrWhiteSpace(sourceObjective.text) ? 0f : 1f;
        if (!blocked && objectiveAlpha == 0f && graveGuidance != null &&
            graveGuidance.TryGetGraveGuidance(out var heading, out var detail, out var alpha))
        {
            title.text = heading;
            description.text = detail;
            objectiveAlpha = alpha;
        }
        hudGroup.alpha = blocked ? 0f : objectiveAlpha;
        if(homeController!=null){
            var point=homeController.prompt!=null?homeController.prompt.CurrentTarget:null;
            if(point==null)HidePrompt();
            else {var work=point.GetComponent<NewHomeInteractionPoint>();
                string label=work!=null&&!string.IsNullOrEmpty(work.StoryPrompt)?work.StoryPrompt:work==null?"互動":work.kind==NewHomeInteractionPoint.InteractionKind.CollectWood?"拾取木材":
                    work.kind==NewHomeInteractionPoint.InteractionKind.DeliverWood?"交付木材":
                    work.kind==NewHomeInteractionPoint.InteractionKind.Rest?"休息":
                    work.kind==NewHomeInteractionPoint.InteractionKind.Travel?(work.travel!=null&&work.travel.interior?"離開住處":"進入住處"):
                    work.name.Contains("Mother")?"與媽媽交談":work.name.Contains("Father")?"與爸爸交談":"交談";
                PromptAt(label,point.position);
            }
        }
        bool visible=!blocked&&!string.IsNullOrWhiteSpace(requested);
        if(visible){keyText.text="F";keyBox.sizeDelta=new Vector2(40,34);
            actionText.text=requested.Replace("按 F ","").Replace("[F]","").Trim();
            actionText.rectTransform.offsetMin=new Vector2(64,0);Place(promptPanel,target,promptOffset);}
        promptGroup.alpha=blocked?0:Mathf.MoveTowards(promptGroup.alpha,visible?1:0,Time.unscaledDeltaTime/promptFadeSeconds);
        if(promptGroup.alpha<=0)actionText.text="";
        completionGroup.alpha=0;
    }
    void RefreshSettlementHud()
    {
        string raw=sourceObjective.text??"";int split=raw.IndexOf('\n');
        string heading=split>=0?raw.Substring(0,split):raw;
        var match=System.Text.RegularExpressions.Regex.Match(raw,@"[（(](\d+)\s*/\s*(\d+)[）)]");
        if(match.Success){count.text=match.Groups[1].Value+" / "+match.Groups[2].Value;
            int total=int.Parse(match.Groups[2].Value);objectiveFill.fillAmount=total>0?(float)int.Parse(match.Groups[1].Value)/total:0;
            heading=System.Text.RegularExpressions.Regex.Replace(heading,@"[（(]\d+\s*/\s*\d+[）)]","");}
        else{count.text="";objectiveFill.fillAmount=0;}
        chapter.text=sceneChapter;title.text=heading;
        description.text=split>=0?raw.Substring(split+1):"";progressGroup.gameObject.SetActive(match.Success);
    }

    void Place(RectTransform rect, Vector3 world, Vector2 offset)
    {
        var camera = Camera.main;
        if (camera == null) return;
        var screen = camera.WorldToScreenPoint(world);
        var root = (RectTransform)canvas.transform;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out var point);
        point += offset;
        var size = rect.rect.size;
        point.x = Mathf.Clamp(point.x, root.rect.xMin + size.x / 2 + 16, root.rect.xMax - size.x / 2 - 16);
        point.y = Mathf.Clamp(point.y, root.rect.yMin + size.y / 2 + 16, root.rect.yMax - size.y / 2 - 16);
        rect.anchoredPosition = point;
    }
    void OnDisable()
    {
        requested = "";
        if (promptGroup != null) promptGroup.alpha = 0;
        if (completionGroup != null) completionGroup.alpha = 0;
    }
}
