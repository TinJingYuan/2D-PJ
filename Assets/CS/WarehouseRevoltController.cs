using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// The shared ChapterEndingController initializes its panel first.
[DefaultExecutionOrder(100)]
public sealed class WarehouseRevoltController : MonoBehaviour
{
    public enum Area { Yard, Storage, Settlement, Office }
    public enum Action { Key, Door, Grain, Papers, Exit, Witness, ShowEvidence, GoHome, OfficeDoor, Radio, Preparation, WaitForLoading, BraceDoor, MoveCrate }

    public const string StorageScene = "GrainWarehouseInterior";
    private const string WarehouseInside = "Spawn_WarehouseInside";
    private const string WarehouseOutside = "Spawn_WarehouseOutside";
    private const string SettlementRoad = "Spawn_FromWarehouseRoad";
    private const string EndingOffice = "Spawn_EndingOffice";
    public const string PreparationSeen = "REVOLT_PREPARATION", PorterAgreed = "REVOLT_PORTER_AGREED",
        LoadingStarted = "REVOLT_LOADING", Unlocked = "REVOLT_OPEN", GrainSeen = "REVOLT_GRAIN",
        PapersRead = "REVOLT_PAPERS", WitnessReady = "REVOLT_WITNESS", Revolt = "REVOLT_RESOLVED", Ended = "REVOLT_END";

    public const string CrateMoved = "REVOLT_CRATE_MOVED";
    [SerializeField] private DialogueTextController.ReplyOption[] evidenceOptions;

    private const int FirstConfrontationPage = 4;
    private const int SuppressionIndex = 2;
    private const string SuppressionSeen = "REVOLT_FIRST_SUPPRESSION";
    public const string PorterReassured = "REVOLT_PORTER_REASSURED";
    private static readonly string[] ConfrontationProgress =
    {
        "REVOLT_EVIDENCE_PRESENTED", "REVOLT_WORK_PAUSED", SuppressionSeen,
        "REVOLT_PORTERS_REFUSED", "REVOLT_GUARDS_SPLIT", "REVOLT_WITHDRAWAL", Revolt
    };

    public Area area;
    public NewHomeSceneController home;
    public ChapterEndingController transition;
    public DialogueTextController dialogue;
    public Sprite playerPortrait, porterPortrait;
    [SerializeField] private Sprite witnessPortrait;
    public TMP_Text objective;
    public NewHomeInteractionPoint[] points;
    public GameObject stageWorld;
    public GameObject[] hideOnArrival;
    public Transform spawn, returnSpawn;
    public SpriteRenderer warehouse;
    public Sprite openWarehouse;
    public GameObject loadingCrew, looseCrate, doorStop;
    public IllustratedStoryPlayer storyPlayer;
    public IllustratedStory uprising;
    public CanvasGroup documentGroup;
    public UnityEngine.UI.Image documentImage;
    public Sprite transferDocument;

    private bool active, busy;
    private Sprite closedWarehouse;
    private static bool Has(string flag) => GameFlag.Has(flag);
    private static bool Evidence => Has(GrainSeen) && Has(PapersRead);

    private static bool NeedsPorter => Has(SuppressionSeen) && !Has(PorterReassured) && !Has(Revolt);

    private void Awake()
    {
        // These two rooms are normally clear at startup. For this story, keep them
        // covered until PrepareArrival has configured the world, player and HUD.
        if (area != Area.Storage && area != Area.Office) return;
        if (!CanEnterStory() || transition == null || transition.fadePanel == null) return;

        transition.fadePanel.alpha = 1;
        transition.fadePanel.blocksRaycasts = true;
    }

    private bool CanEnterStory() => area switch
    {
        Area.Yard => Has(TruthInvestigationController.Completed),
        Area.Storage => Has(Unlocked),
        _ => Has(Revolt)
    };

    // Called by the existing scene entry flow, while its fade panel still covers the world.
    public bool PrepareArrival()
    {
        if (active) return true;
        if (!CanEnterStory()) return false;
        active = true;
        if (warehouse != null) closedWarehouse = warehouse.sprite;
        foreach (var old in hideOnArrival)
            if (old != null) old.SetActive(false);
        var oldOffice = GetComponent<OfficeInfiltrationController>();
        if (oldOffice != null)
        {
            if (oldOffice.previousStory != null)
            {
                oldOffice.previousStory.StopAllCoroutines();
                oldOffice.previousStory.enabled = false;
            }
            if (area == Area.Office) oldOffice.stageWorld.SetActive(true);
            oldOffice.enabled = false;
        }
        if (area == Area.Yard)
            GetComponent<TruthInvestigationController>().world.SetActive(true);
        stageWorld.SetActive(true);
        home.interactionPoints = points;
        dialogue.enabled = false;
        var destination = area switch
        {
            Area.Yard => SceneDoorTrigger.TakeArrival(WarehouseOutside, returnSpawn) ?? (Has(Unlocked) ? returnSpawn : spawn),
            Area.Storage => SceneDoorTrigger.TakeArrival(WarehouseInside, spawn),
            Area.Settlement => SceneDoorTrigger.TakeArrival(SettlementRoad, returnSpawn),
            _ => SceneDoorTrigger.TakeArrival(EndingOffice, spawn)
        };
        home.player.PlaceAt((destination ?? spawn).position);
        Refresh();
        GameBroadcast.SendPending();
        return true;
    }

    public IEnumerator RevealArrival()
    {
        home.BeginCutscene();
        yield return Fade(Has(Ended) ? 1 : 0);
        if (!Has(Ended)) home.FinishOpening();
    }

    public bool CanUse(Action action)
    {
        if (!active || busy || Has(Ended)) return false;
        return action switch
        {
            Action.Preparation => area == Area.Yard && !Has(PreparationSeen),
            Action.Key => area == Area.Yard && (NeedsPorter || (Has(PreparationSeen) && !Has(PorterAgreed))),
            Action.WaitForLoading => area == Area.Yard && Has(PorterAgreed) && !Has(LoadingStarted),
            Action.MoveCrate => area == Area.Yard && Has(LoadingStarted) && !Has(CrateMoved) && !Has(Unlocked),
            Action.BraceDoor => area == Area.Yard && Has(LoadingStarted) && Has(CrateMoved) && !Has(Unlocked),
            Action.Door => area == Area.Yard && Has(Unlocked) && !Evidence && !Has(WitnessReady),
            Action.Grain => area == Area.Storage && !Has(GrainSeen),
            Action.Papers => area == Area.Storage && !Has(PapersRead),
            Action.Exit => area == Area.Storage && Evidence,
            Action.Witness => area == Area.Yard && Evidence && !Has(WitnessReady),
            Action.ShowEvidence => area == Area.Yard && Has(WitnessReady) && !NeedsPorter && !Has(Revolt),
            Action.GoHome => area == Area.Yard && Has(Revolt),
            Action.OfficeDoor => area == Area.Settlement && Has(Revolt),
            Action.Radio => area == Area.Office && Has(Revolt),
            _ => false
        };
    }

    public string Label(Action action) => action switch
    {
        Action.Preparation => "觀察清晨裝運", Action.Key => NeedsPorter ? "回到搬運工身邊" : "詢問搬運工",
        Action.WaitForLoading => "等候裝貨交接", Action.MoveCrate => "抬起空木箱", Action.BraceDoor => "用木箱卡住倉門",
        Action.Door => "進入糧倉",
        Action.Grain => "檢查糧袋", Action.Papers => "閱讀轉運文件", Action.Exit => "返回糧倉外",
        Action.Witness => "帶居民看糧倉", Action.ShowEvidence => Has(ConfrontationProgress[0]) ? "回到糧倉前" : "出示轉運證據",
        Action.GoHome => "返回聚落", Action.OfficeDoor => "進入管理所", Action.Radio => "打開收音機", _ => ""
    };

    public void Perform(Action action)
    {
        if (!CanUse(action)) return;
        busy = true;
        home.BeginCutscene();
        StartCoroutine(Interact(action));
    }

    private IEnumerator Interact(Action action)
    {
        switch (action)
        {
            case Action.Preparation:
                yield return ShowPages(0, 0, PreparationSeen);
                break;
            case Action.Key when NeedsPorter:
                yield return Say("搬運工|剛才那聲槍響……我又想起那天晚上。他們叫我挖坑，我照做了。",
                    "小明|有人受傷了，旁邊的人正在扶他。那袋米還要搬上車嗎？",
                    "搬運工|我怕他們記下我的名字。可是這次，送貨的人是我。我能決定這袋要不要搬。",
                    "小明|我會跟你回門口。");
                Record(PorterReassured);
                yield return ShowConfrontation();
                break;
            case Action.Key:
                yield return Say("搬運工|你真的打算這麼做？",
                    "小明|大家還在挨餓。他們卻準備把糧食運走。",
                    "搬運工|你知道那些人會怎麼對付我們。",
                    "小明|我知道。可是如果現在什麼都不做，這些東西就會消失。",
                    "搬運工|……裝貨的時候，大門會暫時打開。",
                    "搬運工|我會讓他們以為我還缺一個空箱。我能幫你的，只有這一次。");
                Record(PorterAgreed);
                break;
            case Action.WaitForLoading:
                yield return Say("旁白|過了一會兒，路上傳來車輪聲。守衛拉開門，叫搬運工清點第一批貨。",
                    "搬運工|就是現在。門邊那口空箱，能卡住門板。");
                Record(LoadingStarted);
                break;
            case Action.MoveCrate:
                Record(CrateMoved);
                break;
            case Action.BraceDoor:
                if (looseCrate != null) looseCrate.SetActive(false);
                if (doorStop != null) doorStop.SetActive(true);
                yield return ShowPages(1, 1, Unlocked);
                break;
            case Action.Door:
                yield return Travel(StorageScene);
                yield break;
            case Action.Grain:
                yield return ShowPages(2, 2, GrainSeen);
                break;
            case Action.Papers:
                yield return dialogue.InspectDocument(documentGroup, documentImage, transferDocument, new[]
                {
                    new DialogueTextController.DialogueLine { speakerName = "旁白", content = "裝運清單寫著，第一批麻袋在清晨點交，沿運輸小路送出聚落。" },
                    new DialogueTextController.DialogueLine { speakerName = "旁白", content = "清單上沒有居民的配給，只有待運的數量與出發時間。" },
                    new DialogueTextController.DialogueLine { speakerName = "小明", speakerPortrait = playerPortrait, content = "等車一到，大家就再也看不到這些糧食了。" }
                }, () => Record(PapersRead));
                break;
            case Action.Exit:
                yield return Travel(TruthInvestigationController.WarehouseScene);
                yield break;
            case Action.Witness:
                yield return Say("居民|搬貨的人說，門後都是糧袋。路邊還有人在等消息。",
                    "小明|請他們到門口。讓大家先自己看看。");
                yield return ShowPages(3, 3, WitnessReady);
                break;
            case Action.ShowEvidence:
                if (!Has(ConfrontationProgress[0]))
                {
                    int choice = -1;
                    if (documentImage != null) documentImage.sprite = transferDocument;
                    if (documentGroup != null) documentGroup.alpha = transferDocument != null ? 1f : 0f;
                    yield return dialogue.SelectReply("小明", playerPortrait, "大家已經看見門後的糧袋。現在要把清單交給他們看嗎？",
                        evidenceOptions, selected => choice = selected);
                    dialogue.HideDialogue();
                    if (documentGroup != null) documentGroup.alpha = 0;
                    if (choice != 0) break;
                }
                yield return ShowConfrontation();
                break;
            case Action.GoHome:
                yield return Travel("New Home");
                yield break;
            case Action.OfficeDoor:
                yield return Travel("ManagementOfficeInterior");
                yield break;
            case Action.Radio:
                yield return Say("旁白|小明轉動收音機的旋鈕。雜訊裡慢慢浮出人聲。",
                    "旁白|桌上的文件沒有人收走。門外，有人在照看傷者，也有人問起沒回來的家人。",
                    "廣播|各地陸續傳來消息……",
                    "廣播|一些聚落的居民已經拒絕繼續服從當地管理組織的命令。",
                    "廣播|一些地區的管理機構已經失去控制。",
                    "廣播|但仍有許多地方處於封鎖與衝突之中。",
                    "小明|我們終於可以離開這裡了。",
                    "小明|可是爸爸、媽媽……",
                    "小明|你們再也回不來了。");
                Record(Ended);
                yield return Fade(1);
                yield break;
        }
        Finish();
    }

    private IEnumerator ShowConfrontation()
    {
        int first = System.Array.FindIndex(ConfrontationProgress, flag => !Has(flag));
        if (first < 0 || storyPlayer == null) yield break;
        int last = Has(PorterReassured) ? ConfrontationProgress.Length - 1 : SuppressionIndex;
        if (first > last) yield break;
        bool finished = false;

        if (!storyPlayer.PlayRange(uprising, FirstConfrontationPage + first, FirstConfrontationPage + last,
            page =>
            {
                int completed = page - FirstConfrontationPage - 1;
                if (completed >= first && !Has(ConfrontationProgress[completed]))
                    Record(ConfrontationProgress[completed]);
            },
            () => finished = true))
            yield break;

        while (!finished) yield return null;
        Record(ConfrontationProgress[last]);
    }

    private IEnumerator ShowPages(int first, int last, string completed)
    {
        bool finished = false;
        if (storyPlayer == null || !storyPlayer.PlayRange(uprising, first, last, null, () => finished = true))
            yield break;
        while (!finished) yield return null;
        Record(completed);
    }

    private IEnumerator Travel(string scene)
    {
        if (!Application.CanStreamedLevelBeLoaded(scene))
        {
            Debug.LogError("找不到糧倉劇情場景：" + scene, this);
            Finish();
            yield break;
        }
        yield return Fade(1);
        SceneDoorTrigger.PendingArrivalDoor = area switch
        {
            Area.Storage => WarehouseOutside,
            Area.Settlement => EndingOffice,
            _ => scene == StorageScene ? WarehouseInside : SettlementRoad
        };
        SceneManager.LoadScene(scene);
    }

    private static void Record(string flag)
    {
        GameFlag.Set(flag);
        GameBroadcast.Send(flag);
    }

    private IEnumerator Say(params string[] lines)
    {
        foreach (string line in lines)
        {
            int separator = line.IndexOf('|');
            string speaker = line.Substring(0, separator);
            Sprite portrait = speaker switch
            {
                "小明" => playerPortrait,
                "搬運工" => porterPortrait,
                "居民" => witnessPortrait,
                _ => null
            };
            dialogue.ShowDialogue(speaker, portrait, line.Substring(separator + 1), StoryInput.ContinueHint);
            yield return StoryInput.WaitForAdvance();
        }
        dialogue.HideDialogue();
        yield return null;
    }

    private IEnumerator Fade(float target)
    {
        var panel = transition.fadePanel;
        float from = panel.alpha;
        panel.blocksRaycasts = true;
        for (float t = 0; t < .5f; t += Time.unscaledDeltaTime)
        {
            panel.alpha = Mathf.Lerp(from, target, t / .5f);
            yield return null;
        }
        panel.alpha = target;
        panel.blocksRaycasts = target > 0;
    }

    private void Finish()
    {
        busy = false;
        Refresh();
        home.FinishOpening();
    }

    private void Refresh()
    {
        if (warehouse != null)
            warehouse.sprite = !Has(Revolt) && (Has(LoadingStarted) || Has(Unlocked)) ? openWarehouse : closedWarehouse;
        if (loadingCrew != null) loadingCrew.SetActive(!Has(Revolt));
        if (looseCrate != null) looseCrate.SetActive(!Has(CrateMoved) && !Has(Unlocked));
        if (doorStop != null) doorStop.SetActive(Has(Unlocked) && !Has(Revolt));
        objective.text = area switch
        {
            Area.Storage => Evidence ? "返回糧倉外\n從下方出口按 F 離開，帶居民過來確認。" :
                "確認糧食存量與轉運計畫\n" + (Has(GrainSeen) ? "糧食已確認" : "檢查左上糧袋") + " ／ " +
                (Has(PapersRead) ? "文件已讀" : "閱讀右上桌面的文件"),
            Area.Settlement => "前往管理所\n沿右側道路走到管理所門前。",
            Area.Office => "打開收音機\n到左上方辦公桌前按 F。",
            _ when Has(Revolt) => "返回聚落\n從西南側路標回到聚落。",
            _ when NeedsPorter => "回到搬運工身邊\n槍響後先到西側貨堆旁找他。",
            _ when Has(ConfrontationProgress[0]) => "回到糧倉門口\n繼續查看居民與管理員的對峙。",
            _ when Has(WitnessReady) => "揭露秘密轉運計畫\n到糧倉門口，按 F 向居民出示轉運文件。",
            _ when Evidence => "讓居民親眼看見糧食\n到告示牌南側，與穿紅衣的居民交談。",
            _ when Has(Unlocked) => "確認糧倉內的物資\n倉門已用木箱卡住。走到門前按 F 進入。",
            _ when Has(CrateMoved) => "阻止倉門重新關閉\n把空箱帶到倉門前，按 F 抵住門板。",
            _ when Has(LoadingStarted) => "拿起空木箱\n到倉門右前方的空箱旁按 F。",
            _ when Has(PorterAgreed) => "等待糧倉裝運時機\n走到西側貨堆旁，按 F 等候交接。",
            _ when Has(PreparationSeen) => "與搬運工對話\n找西側貨堆旁的搬運工。",
            _ => "調查清晨的糧倉動向\n到貨堆旁觀察守衛和裝貨準備。"
        };
    }
}
