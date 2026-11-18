using UnityEngine;

public class ResetQuestOnStart : MonoBehaviour
{
    public string questId = "BuyFoodQuest";

    public void ResetTestQuest()
    {
        if (!StoryProgress.IsTestSession) return;
        StoryProgress.Remove("Quest_Progress_" + questId);
        StoryProgress.Remove("Quest_Complete_" + questId);
    }
}
