using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class TruthInvestigationController : MonoBehaviour
{
    public enum Area { Settlement, Clearing, Warehouse }
    public enum Action { Porter, ForestPath, Mounds, WarehousePath, Door, Notice, Back, GuidePorter, MotherMound }

    public const string ForestScene = "ForestEdgeClearing";
    public const string WarehouseScene = "GrainWarehouseExterior";
    public const string PorterClue = "TRUTH_PORTER_CLUE";
    public const string GuideStarted = "TRUTH_PORTER_GUIDE_STARTED";
    public const string GuideArrived = "TRUTH_PORTER_GUIDE_ARRIVED";
    public const string WitnessHeard = "TRUTH_WITNESS_HEARD";
    public const string FatherRemembered = "TRUTH_FATHER_MOUND_EXAMINED";
    public const string MotherRemembered = "TRUTH_MOTHER_MOUND_EXAMINED";
    public const string Confirmed = "TRUTH_PARENTS_CONFIRMED";
    public const string DoorChecked = "TRUTH_WAREHOUSE_DOOR";
    public const string NoticeChecked = "TRUTH_WAREHOUSE_NOTICE";
    public const string Completed = "TRUTH_STAGE_COMPLETED";

    public Area area;
    public NewHomeSceneController home;
    public OfficeInfiltrationController office;
    public DialogueTextController dialogue;
    public Sprite playerPortrait, porterPortrait;
    public ChapterEndingController transition;
    public TMP_Text objective, endingTitle;
    public GameObject world;
    public Transform spawn;
    [SerializeField] private Transform returnAnchor;
    private const string FromForest = "Spawn_FromForestPath";
    private const string FromWarehouse = "Spawn_FromWarehousePath";
    private const string ForestEntrance = "Spawn_ForestEntrance";
    private const string WarehouseRoad = "Spawn_WarehouseRoad";
    public NewHomeInteractionPoint[] points;
    public ForestPorterGuide porterGuide;

    private bool active, busy, guiding;
    private int lastGraveGuidanceCount;
    private float graveGuidanceBegan, graveGuidanceDuration;
    private bool GuideComplete => Has(GuideArrived) || Has(WitnessHeard) || Has(Confirmed);
    // Confirmed also preserves the old save path, where the two graves were one interaction.
    private bool BothGravesSeen => Has(Confirmed) || (Has(FatherRemembered) && Has(MotherRemembered));
    private bool QuietAtGraves => area == Area.Clearing && Has(WitnessHeard) && !Has(Confirmed);
    private static bool Has(string flag) => GameFlag.Has(flag);

    internal bool PrepareStandaloneArrival()
    {
        if (area == Area.Settlement || Has(Completed)) return false;
        if (PrepareArrival()) return true;
        objective.text = "消失的真相\n請從前一階段的任務路線進入。";
        return false;
    }

    internal IEnumerator RevealArrival()
    {
        home.BeginCutscene();
        yield return Fade(0);
        Finish();
    }

    public bool PrepareArrival()
    {
        if (!Has(OfficeInfiltrationController.Completed)) return false;
        if (area == Area.Clearing && !Has(PorterClue)) return false;
        if (area == Area.Warehouse && !Has(Confirmed)) return false;

        if (office != null)
        {
            if (office.previousStory != null) office.previousStory.enabled = false;
            foreach (var person in office.legacyPeople)
                if (person != null) person.SetActive(false);
            office.stageWorld.SetActive(false);
            office.enabled = false;
        }

        world.SetActive(true);
        home.interactionPoints = points;
        dialogue.enabled = false;
        active = true;
        if (porterGuide != null) porterGuide.Prepare(home.player.transform, GuideComplete);
        var arrival = SceneDoorTrigger.TakeArrival(area == Area.Settlement ? FromForest : FromWarehouse, returnAnchor)
            ?? SceneDoorTrigger.TakeArrival(area == Area.Clearing ? ForestEntrance : WarehouseRoad, spawn)
            ?? spawn;
        home.player.PlaceAt(arrival.position);
        RefreshObjective();
        GameBroadcast.SendPending();
        return true;
    }

    public bool CanUse(Action action)
    {
        if (!active || busy || Has(Completed)) return false;
        switch (action)
        {
            case Action.Porter: return area == Area.Settlement;
            case Action.ForestPath: return area == Area.Settlement && Has(PorterClue);
            case Action.GuidePorter: return area == Area.Clearing && porterGuide != null && !guiding;
            case Action.Mounds:
            case Action.MotherMound: return area == Area.Clearing && (porterGuide == null || Has(WitnessHeard) || Has(Confirmed));
            case Action.WarehousePath: return area == Area.Clearing && BothGravesSeen;
            case Action.Door:
            case Action.Notice: return area == Area.Warehouse;
            case Action.Back: return area != Area.Settlement;
            default: return false;
        }
    }

    public string Label(Action action)
    {
        switch (action)
        {
            case Action.Porter: return "詢問搬運工";
            case Action.ForestPath: return "前往林邊荒地";
            case Action.GuidePorter: return GuideComplete || !Has(GuideStarted) ? "與搬運工交談" : "繼續跟隨搬運工";
            case Action.Mounds: return Has(FatherRemembered) ? "再看看父親的墳墓" : "查看父親的墳墓";
            case Action.MotherMound: return Has(MotherRemembered) ? "再看看母親的墳墓" : "查看母親的墳墓";
            case Action.WarehousePath: return Has(Confirmed) ? "沿運輸小路前進" : "離開林邊";
            case Action.Door: return "調查糧倉大門";
            case Action.Notice: return "閱讀轉運告示";
            case Action.Back: return area == Area.Warehouse ? "返回林邊荒地" : "返回聚落";
            default: return "";
        }
    }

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
            case Action.Porter:
                if (Has(PorterClue))
                    yield return Say("搬運工|沿農路走到林邊，我會在那裡等你。");
                else
                {
                    yield return Say(
                        "小明|管理員說我的父母被調走了，可是名冊上沒有他們。",
                        "搬運工|……你真的去查了？",
                        "小明|那天你是不是看見了什麼？",
                        "搬運工|那晚的車，根本沒有開出聚落。",
                        "小明|什麼意思？",
                        "搬運工|我被叫去幫忙搬運東西。車子去了林邊的荒地。",
                        "小明|你知道他們在哪裡？",
                        "搬運工|……我知道。到林邊路口等我，我帶你去。");
                    Record(PorterClue);
                }
                break;
            case Action.ForestPath:
                yield return Travel(ForestScene);
                yield break;
            case Action.GuidePorter:
                if (GuideComplete)
                {
                    if (!Has(WitnessHeard) && !Has(Confirmed)) yield return TellWitnessAccount();
                    else yield return Say("搬運工|你想在這裡待一會兒也行。我就在路旁。");
                    break;
                }
                if (!Has(GuideStarted))
                {
                    yield return Say("搬運工|那輛車……就是從這裡進去的。",
                        "小明|你知道他們在哪裡？",
                        "搬運工|我知道。跟我來。");
                    Record(GuideStarted);
                }
                guiding = true;
                porterGuide.Begin();
                Finish();
                yield break;
            case Action.Mounds:
            case Action.MotherMound:
                yield return RememberParent(action == Action.MotherMound);
                break;
            case Action.WarehousePath:
                if (!Has(Confirmed)) yield return LeaveGraves();
                yield return Travel(WarehouseScene);
                yield break;
            case Action.Back:
                if (area == Area.Clearing && BothGravesSeen && !Has(Confirmed))
                    yield return LeaveGraves();
                yield return Travel(area == Area.Warehouse ? ForestScene : "New Home");
                yield break;
            case Action.Door:
                if (Has(DoorChecked))
                    yield return Say("旁白|大門仍然緊閉。");
                else
                {
                    yield return Say("小明|這裡就是文件上提到的地方……",
                        "旁白|大門緊閉，無法直接進入。", "小明|裡面到底放了什麼？");
                    Record(DoorChecked);
                }
                break;
            case Action.Notice:
                if (Has(NoticeChecked))
                    yield return Say("旁白|轉運時間是隔日清晨。");
                else
                {
                    yield return Say("旁白|告示記載，隔日清晨將進行一批物資轉運。",
                        "小明|明天早上？", "小明|那些糧食還沒運出去……",
                        "小明|可是現在沒有證據，就算告訴大家，他們也不一定相信。",
                        "小明|我得先知道裡面到底藏著什麼。");
                    Record(NoticeChecked);
                }
                break;
        }

        if (area == Area.Warehouse && Has(DoorChecked) && Has(NoticeChecked))
        {
            yield return Say("小明|不能再讓他們把東西偷偷運走了。",
                "小明|明天之前……我一定要打開那扇門。");
            Record(Completed);
            RefreshObjective();
            var next = GetComponent<WarehouseRevoltController>();
            if (next != null)
            {
                yield return Fade(1);
                if (next.PrepareArrival())
                {
                    yield return next.RevealArrival();
                    yield break;
                }
            }
            transition.PlayEnding(false);
            yield break;
        }
        Finish();
    }

    private void Update()
    {
        if (!guiding || busy || !home.openingFinished || !porterGuide.ReachedEnd) return;

        guiding = false;
        busy = true;
        porterGuide.Stop();
        home.BeginCutscene();
        StartCoroutine(RevealAtMounds());
    }

    private IEnumerator RevealAtMounds()
    {
        Record(GuideArrived);
        if (!Has(WitnessHeard)) yield return TellWitnessAccount();
        Finish();
    }

    private IEnumerator TellWitnessAccount()
    {
        yield return Say("小明|這裡……是什麼地方？", "搬運工|那天晚上，他們把人帶到這裡。",
            "小明|我爸爸媽媽呢？", "搬運工|……我親眼看見了。",
            "搬運工|他們在這裡殺了你父親和母親。", "小明|……",
            "搬運工|後來，他們命令我們挖了兩個坑。", "搬運工|我當時什麼也不敢做。",
            "小明|所以……他們根本沒有被調走。", "搬運工|對不起。");
        Record(WitnessHeard);
    }

    private IEnumerator RememberParent(bool mother)
    {
        if (!Has(WitnessHeard) && !Has(Confirmed))
        {
            yield return TellWitnessAccount(); // Recovery for legacy clearing scenes without a guide.
            yield break;
        }

        string flag = mother ? MotherRemembered : FatherRemembered;
        if (Has(flag))
        {
            yield return Say(mother ? "小明|媽媽，我再陪妳一會兒。" : "小明|爸，我還在這裡。");
            yield break;
        }

        if (mother)
            yield return Say("旁白|小明蹲下來，撥開墳土上的一根枯草。",
                "小明|媽，妳那天叫我去市場買點菜回家。",
                "小明|我還記得提著菜走回去的路。那時候我總以為，推開門，妳就會在。");
        else
            yield return Say("旁白|小明把手停在土堆旁，沒有碰那片新翻過的土。",
                "小明|爸，以前你坐在沙發上看報紙，我常常只聽見翻頁的聲音。",
                "小明|我還以為找到調動紀錄，就能帶你回家。");
        Record(flag);
    }

    private IEnumerator LeaveGraves()
    {
        yield return Say("小明|我還想再待一會兒。可是聚落裡的人，今天還是得拿著空袋子回家。",
            "小明|爸、媽，你們當初只是想知道糧食去了哪裡。",
            "小明|管理所那張文件有一個地址。我去看看，然後再回來陪你們。");
        Record(Confirmed);
    }

    private IEnumerator Travel(string destination)
    {
        if (!Application.CanStreamedLevelBeLoaded(destination))
        {
            Debug.LogError("第五階段場景未加入 Scene List：" + destination, this);
            Finish();
            yield break;
        }
        yield return Fade(1);
        SceneDoorTrigger.PendingArrivalDoor = area switch
        {
            Area.Settlement => ForestEntrance,
            Area.Clearing => destination == WarehouseScene ? WarehouseRoad : FromForest,
            _ => FromWarehouse
        };
        SceneManager.LoadScene(destination);
    }

    private void Record(string flag)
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
        float start = panel.alpha;
        panel.blocksRaycasts = true;
        for (float time = 0; time < .4f; time += Time.unscaledDeltaTime)
        {
            panel.alpha = Mathf.Lerp(start, target, time / .4f);
            yield return null;
        }
        panel.alpha = target;
        panel.blocksRaycasts = target > 0;
    }

    private void Finish()
    {
        busy = false;
        home.FinishOpening();
        RefreshObjective();
        OfferGraveGuidance();
    }

    private void OfferGraveGuidance()
    {
        if (!QuietAtGraves) return;
        int visited = (Has(FatherRemembered) ? 1 : 0) + (Has(MotherRemembered) ? 1 : 0);
        if (visited <= lastGraveGuidanceCount) return;
        lastGraveGuidanceCount = visited;
        graveGuidanceDuration = visited == 2 ? 6.5f : 3.5f;
        graveGuidanceBegan = Time.unscaledTime;
    }

    internal bool TryGetGraveGuidance(out string title, out string detail, out float alpha)
    {
        title = detail = "";
        alpha = 0f;
        float elapsed = Time.unscaledTime - graveGuidanceBegan;
        if (!QuietAtGraves || lastGraveGuidanceCount == 0 || elapsed >= graveGuidanceDuration) return false;

        bool both = lastGraveGuidanceCount == 2;
        title = both ? "可以在這裡稍作停留" : "附近還有一座墳墓";
        detail = both ? "準備好後，沿東側小路離開。" : "想查看時，靠近後按 F。";
        alpha = .82f * Mathf.Min(Mathf.Clamp01(elapsed / .25f), Mathf.Clamp01((graveGuidanceDuration - elapsed) / 1f));
        return true;
    }

    private void RefreshObjective()
    {
        if (Has(Completed))
            objective.text = "糧倉與反抗\n糧食即將轉運。";
        else if (area == Area.Warehouse)
            objective.text = "調查糧倉入口與轉運告示\n大門 " + (Has(DoorChecked) ? "已調查" : "待調查") +
                " ／ 告示 " + (Has(NoticeChecked) ? "已調查" : "待調查");
        else if (QuietAtGraves)
            objective.text = "";
        else if (Has(Confirmed))
            objective.text = area == Area.Settlement ? "尋找糧食存放地點\n沿原路返回林邊，再走東側的運輸小路。" :
                "尋找糧食存放地點\n沿荒地東側的運輸小路前進。";
        else if (area == Area.Clearing && porterGuide != null && !GuideComplete)
        {
            if (guiding) objective.text = "跟隨搬運工前往埋葬地\n沿林邊小路跟上。他停下時，走近就會繼續。";
            else if (Has(GuideStarted))
                objective.text = "繼續跟隨搬運工\n沿林邊小路找到他，按 F 與他會合。";
            else objective.text = "在林邊與搬運工會合\n走到路口旁，按 F 交談。";
        }
        else if (area == Area.Clearing)
            objective.text = porterGuide != null
                ? "聽搬運工說完\n走近等候的搬運工，按 F 聽他說完。"
                : "調查林邊荒地\n走到兩座無名土堆旁，按 F 調查。";
        else if (Has(PorterClue))
            objective.text = "前往林邊荒地\n沿農路向左走，在路標旁按 F。";
        else
            objective.text = "尋找知道父母被帶走當晚情況的人\n去左側農路旁的木料堆找搬運工。";
    }
}
