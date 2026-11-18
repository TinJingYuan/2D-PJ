using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class NewHomeTravelController : MonoBehaviour
{
    public bool interior;
    public string destination;
    [SerializeField] private Transform residenceArrival;
    private const string InsideResidence = "Spawn_ResidenceInside";
    private const string OutsideResidence = "Spawn_ResidenceOutside";
    public NewHomeSceneController sceneController;
    public NewHomeQuestController quest;
    public ChapterEndingController transition;
    public NewHomeEveningController evening;
    public GameObject residence, constructionSite, outdoorFamily;
    public NewHomeInteractionPoint[] woodPoints;
    public float revealDuration = 1f;
    private bool travelling;
    public bool CanTravel => !travelling && (ParentsMissingController.Active || !NewHomeProgress.Ended) && (interior || NewHomeProgress.Built);
    private void OnEnable()
    {
        GameBroadcast.OnBroadcast += Receive;
        transition.onBlackoutFinished.AddListener(LoadDestination);
    }
    private void OnDisable()
    {
        GameBroadcast.OnBroadcast -= Receive;
        if (transition != null) transition.onBlackoutFinished.RemoveListener(LoadDestination);
    }
    private void Receive(string message) { if (message == "NEW_HOME_BUILT") RestoreExterior(); }
    private void RestoreExterior()
    {
        if (interior) return;
        if (residence != null) residence.SetActive(NewHomeProgress.Built);
        if (constructionSite != null) constructionSite.SetActive(!NewHomeProgress.Built);
        if (outdoorFamily != null) outdoorFamily.SetActive(!NewHomeProgress.Built);
        foreach (var point in woodPoints ?? System.Array.Empty<NewHomeInteractionPoint>())
            if (point != null) point.gameObject.SetActive(!NewHomeProgress.Built && !NewHomeProgress.Wood.Contains(point.gameObject.name));
    }
    public IEnumerator EnterScene()
    {
        RestoreExterior();
        if (sceneController.TryPrepareWarehouseStory(out var warehouse))
        {
            yield return warehouse.RevealArrival();
            yield break;
        }

        // The destination is still black. Configure the escape world before revealing it.
        var office = interior ? null : sceneController.GetComponent<OfficeInfiltrationController>();
        var truth = interior ? null : sceneController.GetComponent<TruthInvestigationController>();
        bool continuingTruth = truth != null && truth.isActiveAndEnabled && truth.PrepareArrival();
        bool returningFromOffice = !continuingTruth && office != null && office.isActiveAndEnabled && office.PrepareEscapeArrival();
        if (!returningFromOffice && !continuingTruth)
        {
            var arrival = SceneDoorTrigger.TakeArrival(interior ? InsideResidence : OutsideResidence, residenceArrival);
            if (arrival == null && !interior && NewHomeProgress.Returning) arrival = residenceArrival;
            if (arrival != null) sceneController.player.PlaceAt(arrival.position);
        }
        NewHomeProgress.Returning = false;
        if (!returningFromOffice && !continuingTruth && !interior && !NewHomeProgress.Arrived)
        {
            sceneController.arrival.BeginAnnouncement();
            yield break;
        }
        if (!ParentsMissingController.Active && NewHomeProgress.Ended && interior && evening != null)
        {
            evening.RestoreDayEnd();
            yield break;
        }
        float elapsed = 0;
        transition.fadePanel.alpha = 1;
        while (elapsed < revealDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            transition.fadePanel.alpha = 1 - Mathf.Clamp01(elapsed / revealDuration);
            yield return null;
        }
        transition.fadePanel.alpha = 0;
        transition.fadePanel.blocksRaycasts = false;
        if (returningFromOffice)
            yield return office.CompleteEscapeArrival();
        else
        {
            sceneController.FinishOpening();
            if (!interior && !NewHomeProgress.Built && quest != null && quest.WoodDelivered) GameBroadcast.Send(quest.woodDeliveredEvent);
        }
    }
    public void Travel()
    {
        if (!CanTravel || !sceneController.openingFinished) return;
        if (!Application.CanStreamedLevelBeLoaded(destination))
        {
            Debug.LogError("找不到場景，請確認 Build Settings：" + destination, this);
            return;
        }
        travelling = true;
        sceneController.BeginCutscene();
        transition.PlayBlackoutOnly();
    }
    private void LoadDestination()
    {
        if (!travelling) return;
        NewHomeProgress.Returning = interior;
        SceneDoorTrigger.PendingArrivalDoor = interior ? OutsideResidence : InsideResidence;
        SceneManager.LoadScene(destination);
    }
}
