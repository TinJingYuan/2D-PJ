using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneDoorTrigger : WorldInteractionTrigger
{
    [Header("目前的門 ID (用來接收傳送)")]
    [SerializeField] private string currentDoorID;

    [Header("目標門的 ID (傳送過去的目標)")]
    [SerializeField] private string targetDoorID;

    [Header("要切換的場景名稱")]
    [SerializeField] private string targetSceneName;

    [Header("預設跨場景廣播")]
    [SerializeField] private string pendingBroadcastAfterLoad = "";

    [Header("條件式跨場景廣播")]
    [SerializeField] private bool useConditionalBroadcast = false;

    [SerializeField] private string conditionFlagName = "FOOD_ALL_BOUGHT";

    [SerializeField] private string pendingBroadcastWhenConditionTrue = "RETURN_HOME_WITH_FOOD";

    [SerializeField] private Transform arrivalAnchor;
    [SerializeField] private bool arriveFacingLeft;
    [SerializeField] private ChapterEndingController transition;
    [SerializeField] private string activateAfterProgressKey;

    internal static string PendingArrivalDoor { get; set; }

    internal static Transform TakeArrival(string id, Transform anchor)
    {
        if (anchor == null || PendingArrivalDoor != id) return null;
        PendingArrivalDoor = null;
        return anchor;
    }

    internal static void ResolvePendingArrival()
    {
        var scene = SceneManager.GetActiveScene();
        foreach (var root in scene.GetRootGameObjects())
        foreach (var door in root.GetComponentsInChildren<SceneDoorTrigger>(true))
        {
            if (!door.gameObject.activeSelf && !string.IsNullOrEmpty(door.activateAfterProgressKey) &&
                StoryProgress.GetInt(door.activateAfterProgressKey) == 1)
                door.gameObject.SetActive(true);

            if (!string.IsNullOrEmpty(PendingArrivalDoor) && door.currentDoorID == PendingArrivalDoor)
                door.PlaceArrivingPlayer();
        }
    }

    private void PlaceArrivingPlayer()
    {
        var player = GameObject.FindGameObjectWithTag(playerTag)?.GetComponent<PlayerMovement>();
        if (player == null) return;

        PendingArrivalDoor = null;
        player.PlaceAt(arrivalAnchor != null ? arrivalAnchor.position : transform.position, arriveFacingLeft);
        if (transition != null) transition.RevealDoorArrival();
    }

    private void Awake()
    {
        if (transition != null && PendingArrivalDoor == currentDoorID)
            transition.CoverDoorArrival();
    }

    protected override bool Available => !string.IsNullOrWhiteSpace(targetSceneName) &&
        Application.CanStreamedLevelBeLoaded(targetSceneName);

    internal override void Interact()
    {
        if (transition != null)
            transition.PlayDoorDeparture(LoadDestination);
        else
            LoadDestination();
    }

    private void LoadDestination()
    {
        PendingArrivalDoor = targetDoorID;
        string broadcastToSend = GetBroadcastToSend();

        if (!string.IsNullOrWhiteSpace(broadcastToSend))
        {
            GameBroadcast.SetPending(broadcastToSend);
        }

        SceneManager.LoadScene(targetSceneName);
    }

    private string GetBroadcastToSend()
    {
        if (useConditionalBroadcast && GameFlag.Has(conditionFlagName))
        {
            return pendingBroadcastWhenConditionTrue;
        }

        return pendingBroadcastAfterLoad;
    }

}
