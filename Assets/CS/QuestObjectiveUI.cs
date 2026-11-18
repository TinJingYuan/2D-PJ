using UnityEngine;
using TMPro;

public class QuestObjectiveUI : MonoBehaviour
{
    [Header("任務設定")]
    public string questId = "BuyFoodQuest";
    public int targetAmount = 3;

    [Header("任務文字")]
    public TextMeshProUGUI questText;

    [Header("顯示文字")]
    public string questTitle = "Task: Buy some foods";
    public string progressFormat = "{0} ({1}/{2})";
    public string completeText = "Task Complete";

    private string QuestProgressKey => "Quest_Progress_" + questId;
    private string QuestCompleteKey => "Quest_Complete_" + questId;

    [SerializeField] private CanvasGroup questPanel;
    private ChapterEndingController[] transitions;

    private void Start()
    {
        transitions = FindObjectsByType<ChapterEndingController>();
        RefreshQuestUI();
    }

    private void LateUpdate()
    {
        if (questText == null) return;
        bool visible = !StoryInput.WorldBlocked;
        if (visible)
            foreach (var transition in transitions)
                if (transition != null && transition.IsCoveringWorld)
                {
                    visible = false;
                    break;
                }
        questText.enabled = visible;
        if (questPanel != null) questPanel.alpha = visible ? 1f : 0f;
    }

    public void RefreshQuestUI()
    {
        if (questText == null) return;

        int progress = StoryProgress.GetInt(QuestProgressKey);
        bool isComplete = StoryProgress.GetInt(QuestCompleteKey) == 1;

        if (progress >= targetAmount)
        {
            isComplete = true;
            StoryProgress.SetInt(QuestCompleteKey, 1);
            StoryProgress.Save();
        }

        if (isComplete)
        {
            questText.text = completeText;
        }
        else
        {
            questText.text = string.Format(
                progressFormat,
                questTitle,
                progress,
                targetAmount
            );
        }
    }

    public void UpdateQuestUI()
    {
        RefreshQuestUI();
    }

    public void RefreshFromPlayerPrefs()
    {
        RefreshQuestUI();
    }

    public void ResetQuest()
    {
        StoryProgress.Remove(QuestProgressKey);
        StoryProgress.Remove(QuestCompleteKey);
        StoryProgress.Save();

        RefreshQuestUI();
    }
}