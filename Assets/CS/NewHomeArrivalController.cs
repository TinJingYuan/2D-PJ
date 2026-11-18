using System.Collections;
using UnityEngine;

// New Home only: keep the map covered until the announcement has been read.
public class NewHomeArrivalController : MonoBehaviour
{
    public NewHomeSceneController sceneController;
    public ChapterEndingController opening;
    public DialogueTextController announcement;
    public GameObject announcementRoot;
    public GameObject gameplayUI;
    public string finishedBroadcast = "NEW_HOME_ANNOUNCEMENT_DONE";
    [Min(0f)] public float revealDuration = 1.5f;
    private bool begun, revealing, completed;
    private bool gameplayWasActive;

    private void OnEnable() { GameBroadcast.OnBroadcast += OnBroadcast; }
    private void OnDisable() { GameBroadcast.OnBroadcast -= OnBroadcast; }

    public void BeginAnnouncement()
    {
        if (begun || completed) return;
        if (opening == null || opening.fadePanel == null || announcement == null || announcementRoot == null || sceneController == null)
        {
            Debug.LogError("[NewHomeArrivalController] 圖文過場引用尚未設定完整。", this);
            return;
        }
        begun = true;
        sceneController.openingFinished = false;
        opening.fadePanel.alpha = 1f;
        opening.fadePanel.blocksRaycasts = true;
        if (opening.titleGroup != null) opening.titleGroup.alpha = 0f;
        if (gameplayUI != null)
        {
            gameplayWasActive = gameplayUI.activeSelf;
            gameplayUI.SetActive(false);
        }
        announcement.BeginDialogueFromBroadcast();
    }

    private void OnBroadcast(string eventName)
    {
        if (eventName == finishedBroadcast && begun && !revealing && !completed)
        {
            revealing = true;
            StartCoroutine(RevealMap());
        }
    }

    private IEnumerator RevealMap()
    {
        announcementRoot.SetActive(false);
        float elapsed = 0f;
        while (elapsed < revealDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            opening.fadePanel.alpha = 1f - Mathf.Clamp01(elapsed / revealDuration);
            yield return null;
        }
        opening.fadePanel.alpha = 0f;
        opening.fadePanel.blocksRaycasts = false;
        if (gameplayUI != null) gameplayUI.SetActive(gameplayWasActive);
        completed = true;
        NewHomeProgress.Arrived = true;
        StoryProgress.Save();
        sceneController.FinishOpening();
    }
}
