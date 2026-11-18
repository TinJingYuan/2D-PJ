using UnityEngine;

public class QuestCompleteDialogueTrigger : MonoBehaviour
{
    [Header("要檢查的任務 ID")]
    public string questId = "BuyFoodQuest";

    [Header("任務完成後要設定的 Flag")]
    public string completeFlag = "FOOD_ALL_BOUGHT";

    [Header("任務完成後要發送的廣播")]
    public string broadcastEventName = "RETURN_HOME_WITH_FOOD";

    [Header("是否只觸發一次")]
    public bool triggerOnlyOnce = false;

    [Header("進場後延遲幾秒檢查")]
    public float delayBeforeTrigger = 0.3f;

    private string QuestCompleteKey => "Quest_Complete_" + questId;
    private string TriggeredKey => "QuestDialogueTriggered_" + questId;

    private void Start()
    {
        Invoke(nameof(CheckAndTrigger), delayBeforeTrigger);
    }

    private void CheckAndTrigger()
    {
        bool questComplete = StoryProgress.GetInt(QuestCompleteKey) == 1;
        bool alreadyTriggered = StoryProgress.GetInt(TriggeredKey) == 1;

        Debug.Log("[QuestCompleteDialogueTrigger] 檢查任務：" + QuestCompleteKey + " = " + StoryProgress.GetInt(QuestCompleteKey));

        if (!questComplete)
        {
            Debug.Log("[QuestCompleteDialogueTrigger] 任務尚未完成，不觸發回家結局。");
            return;
        }

        if (triggerOnlyOnce && alreadyTriggered)
        {
            Debug.Log("[QuestCompleteDialogueTrigger] 回家結局已觸發過，不重複觸發。");
            return;
        }

        GameFlag.Set(completeFlag);
        GameBroadcast.Send(broadcastEventName);
        ReturnHomeDialogueStarter starter = FindObjectOfType<ReturnHomeDialogueStarter>(true);

        if (starter != null)
        {
            starter.SendMessage("TryStartDialogue", SendMessageOptions.DontRequireReceiver);
            starter.SendMessage("CheckAndStartDialogue", SendMessageOptions.DontRequireReceiver);
            starter.SendMessage("StartReturnHomeDialogue", SendMessageOptions.DontRequireReceiver);
        }
        Debug.Log("[QuestCompleteDialogueTrigger] 已設定 Flag：" + completeFlag);
        Debug.Log("[QuestCompleteDialogueTrigger] 已發送廣播：" + broadcastEventName);

        if (triggerOnlyOnce)
        {
            StoryProgress.SetInt(TriggeredKey, 1);
            StoryProgress.Save();
        }
    }
}