using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Shared progress survives travel between the exterior and interior during this session.
public class NewHomeQuestController : MonoBehaviour
{
    public TMP_Text questText;
    [Header("抵達後的主線提示")]
    public bool useArrivalObjective = false;
    [TextArea] public string arrivalObjective = "蒐集木材，準備搭建住處。";
    [Min(1)] public int requiredWood = 3;
    public TMP_Text deliveryLabel;
    public string woodDeliveredEvent = "NEW_HOME_WOOD_DELIVERED";
    public string motherEvent = "NEW_HOME_MOTHER_DONE";
    public string fatherEvent = "NEW_HOME_FATHER_DONE";
    public bool isInterior;
    private HashSet<string> collectedWood => NewHomeProgress.Wood;
    private void Awake()
    {
        // Direct editor entry into the interior starts at the completed-building stage.
        if (!NewHomeProgress.Initialized && isInterior)
            NewHomeProgress.Built = NewHomeProgress.Delivered = NewHomeProgress.Arrived = true;
        NewHomeProgress.Initialized = true;
    }
    private bool motherDone, fatherDone;
    public int CompletedCount => (motherDone ? 1 : 0) + (fatherDone ? 1 : 0);
    public int RequiredWood => Mathf.Max(1, requiredWood);
    public int WoodCount => WoodDelivered ? RequiredWood : collectedWood.Count;
    public bool WoodDelivered { get => NewHomeProgress.Delivered; private set => NewHomeProgress.Delivered = value; }
    public bool HomeBuilt { get => NewHomeProgress.Built; private set => NewHomeProgress.Built = value; }
    public bool DayEnded { get => NewHomeProgress.Ended; private set => NewHomeProgress.Ended = value; }
    public int EveningCount => (NewHomeProgress.Mother ? 1 : 0) + (NewHomeProgress.Father ? 1 : 0);
    public bool CanRest => HomeBuilt && EveningCount == 2 && !DayEnded;
    public void MarkDayEnded()
    {
        if (!CanRest) return;
        DayEnded = true;
        StoryProgress.Save();
        Refresh();
    }

    public void MarkHomeBuilt()
    {
        if (!WoodDelivered || HomeBuilt) return;
        HomeBuilt = true;
        StoryProgress.Save();
        Refresh();
        GameBroadcast.Send("NEW_HOME_BUILT");
    }

    private void OnEnable() { GameBroadcast.OnBroadcast += Receive; Refresh(); }
    private void OnDisable() { GameBroadcast.OnBroadcast -= Receive; }

    public bool TryCollectWood(NewHomeInteractionPoint source)
    {
        if (!useArrivalObjective || WoodDelivered || WoodCount >= RequiredWood || source == null ||
            source.quest != this || source.kind != NewHomeInteractionPoint.InteractionKind.CollectWood ||
            !source.isActiveAndEnabled || !collectedWood.Add(source.gameObject.name)) return false;
        StoryProgress.Save();
        Refresh();
        return true;
    }

    public bool TryDeliverWood()
    {
        if (!useArrivalObjective || WoodDelivered) return false;
        if (WoodCount < RequiredWood)
        {
            if (questText != null)
                questText.text = $"木材還不足（{WoodCount}/{RequiredWood}）\n再找 {RequiredWood - WoodCount} 份木材，靠近按 F 拾取。";
            return false;
        }
        WoodDelivered = true;
        StoryProgress.Save();
        Refresh();
        if (!string.IsNullOrWhiteSpace(woodDeliveredEvent)) GameBroadcast.Send(woodDeliveredEvent);
        return true;
    }

    private void Receive(string eventName)
    {
        if (HomeBuilt && eventName == "NEW_HOME_EVENING_MOTHER_DONE") NewHomeProgress.Mother = true;
        else if (HomeBuilt && eventName == "NEW_HOME_EVENING_FATHER_DONE") NewHomeProgress.Father = true;
        else if (eventName == motherEvent) motherDone = true;
        else if (eventName == fatherEvent) fatherDone = true;
        else return;
        StoryProgress.Save();
        Refresh();
    }

    private void Refresh()
    {
        if (useArrivalObjective)
        {
            if (deliveryLabel != null) deliveryLabel.text = WoodDelivered ? "木材已備齊" : "搭建位置\n交付木材";
            if (questText != null)
                questText.text = DayEnded ? "本日結束"
                    : HomeBuilt && !isInterior ? "進入住處\n靠近居住地，按 F 進屋。"
                    : CanRest ? "與家人交談完成\n到睡鋪按 F 休息。"
                    : HomeBuilt ? $"回到家人身邊（{EveningCount}/2）\n與爸爸、媽媽交談。"
                    : WoodDelivered ? "蒐集木材完成\n木材已送到搭建位置。"
                    : WoodCount >= RequiredWood ? $"木材已備齊（{WoodCount}/{RequiredWood}）\n回到搭建位置，按 F 交付。"
                    : $"{arrivalObjective}（{WoodCount}/{RequiredWood}）\n靠近木材，按 F 拾取。";
            return;
        }
        if (questText != null)
            questText.text = CompletedCount == 2 ? "家人交談完成\n接下來的任務待設定" : $"安頓新家\n與父母交談（{CompletedCount}/2）";
    }
}
