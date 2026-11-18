using System.Collections;
using UnityEngine;

// Reuses New Home's existing fade panel and story UI after wood delivery.
public class NewHomeCompletionCutscene : MonoBehaviour
{
    public NewHomeSceneController sceneController;
    public NewHomeQuestController quest;
    public ChapterEndingController transition;
    public DialogueTextController story;
    public GameObject gameplayUI;
    [Header("過場後的居住地")]
    public GameObject constructionSite;
    public GameObject residence;

    public string startBroadcast = "NEW_HOME_WOOD_DELIVERED";
    public string finishedBroadcast = "NEW_HOME_BUILD_STORY_DONE";
    [Min(0f)] public float completionPause = 1f;
    [Min(0f)] public float revealDuration = 1.5f;
    private enum Phase { Idle, FadingOut, Reading, Revealing, Done }
    private Phase phase;
    private bool gameplayWasActive;

    private void OnEnable()
    {
        GameBroadcast.OnBroadcast += Receive;
        if (transition != null) transition.onBlackoutFinished.AddListener(ShowStory);
    }

    private void OnDisable()
    {
        GameBroadcast.OnBroadcast -= Receive;
        if (transition != null) transition.onBlackoutFinished.RemoveListener(ShowStory);
    }

    private void Receive(string eventName)
    {
        if (eventName == startBroadcast && phase == Phase.Idle && quest != null && quest.WoodDelivered)
            BeginCutscene();
        else if (eventName == finishedBroadcast && phase == Phase.Reading)
        {
            phase = Phase.Revealing;
            StartCoroutine(RevealScene());
        }
    }

    private void BeginCutscene()
    {
        if (sceneController == null || !sceneController.openingFinished || transition == null ||
            transition.fadePanel == null || story == null)
        {
            Debug.LogError("[NewHomeCompletionCutscene] 任務過場引用或場景狀態尚未準備好。", this);
            return;
        }
        phase = Phase.FadingOut;
        sceneController.BeginCutscene();
        gameplayWasActive = gameplayUI != null && gameplayUI.activeSelf;
        StartCoroutine(FadeOut());
    }

    private IEnumerator FadeOut()
    {
        // Leave the completion message visible briefly before covering the scene.
        if (completionPause > 0f) yield return new WaitForSecondsRealtime(completionPause);
        if (gameplayUI != null) gameplayUI.SetActive(false);
        transition.PlayBlackoutOnly();
    }

    private void ShowStory()
    {
        if (phase != Phase.FadingOut) return;
        phase = Phase.Reading;
        story.BeginDialogueFromBroadcast();
    }

    private IEnumerator RevealScene()
    {
        // Replace the construction marker while the screen is still fully black.
        if (residence != null)
        {
            residence.SetActive(true);
            if (constructionSite != null) constructionSite.SetActive(false);
            if (quest != null) quest.MarkHomeBuilt();
        }
        story.HideDialogue();
        float elapsed = 0f;
        while (elapsed < revealDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            transition.fadePanel.alpha = 1f - Mathf.Clamp01(elapsed / revealDuration);
            yield return null;
        }
        transition.fadePanel.alpha = 0f;
        transition.fadePanel.blocksRaycasts = false;
        if (gameplayUI != null) gameplayUI.SetActive(gameplayWasActive);
        phase = Phase.Done;
        sceneController.FinishOpening();
    }
}
