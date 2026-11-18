using UnityEngine;

public class PickupItem : WorldInteractionTrigger
{
    [Header("拾取物品設定")]
    public string itemId = "";
    public string itemName = "食材";
    public int amount = 1;
    public Sprite itemIcon;

    [Header("任務紀錄設定")]
    public string questId = "BuyFoodQuest";
    public int questTargetAmount = 3;
    public bool savePickedState = true;

    [Header("浮動 +1 提示")]
    public GameObject floatingPopupPrefab;
    public Transform floatingPopupSpawnPoint;
    public Canvas popupCanvas;

    private bool hasPickedUp = false;

    private string PickedKey => "PickupItem_Picked_" + GetFinalItemId();
    private string QuestProgressKey => "Quest_Progress_" + questId;
    private string QuestCompleteKey => "Quest_Complete_" + questId;

    public bool IsPicked => savePickedState && StoryProgress.GetInt(PickedKey) == 1;

    private void Awake()
    {
        if (string.IsNullOrEmpty(itemId))
        {
            itemId = gameObject.scene.name + "_" + gameObject.name;
        }
    }

    private void Start()
    {
        if (savePickedState)
        {
            if (IsPicked)
            {
                gameObject.SetActive(false);
                return;
            }
        }
        else
        {
            // 不使用紀錄時，強制恢復顯示
            gameObject.SetActive(true);
        }
        NotifyQuestUI();
    }

    protected override bool Available => !hasPickedUp && !IsPicked;
    internal override void Interact() => PickUp();

    private void PickUp()
    {
        if (hasPickedUp) return;

        hasPickedUp = true;

        ShowFloatingPopup();
        if (savePickedState) StoryProgress.SetInt(PickedKey, 1);
        AddQuestProgress();

        Destroy(gameObject);
    }

    private void ShowFloatingPopup()
    {
        if (floatingPopupPrefab == null) return;

        Vector3 worldPosition = floatingPopupSpawnPoint != null
            ? floatingPopupSpawnPoint.position
            : transform.position + Vector3.up * 1.2f;

        GameObject popupObject;

        if (popupCanvas != null)
        {
            popupObject = Instantiate(floatingPopupPrefab, popupCanvas.transform);

            Camera cam = Camera.main;
            if (cam != null)
            {
                popupObject.transform.position = cam.WorldToScreenPoint(worldPosition);
            }
        }
        else
        {
            popupObject = Instantiate(floatingPopupPrefab, worldPosition, Quaternion.identity);
        }

        FloatingPickupPopup floatingPopup = popupObject.GetComponent<FloatingPickupPopup>();
        if (floatingPopup != null)
        {
            floatingPopup.Setup(amount, itemName, itemIcon, floatingPopupSpawnPoint, Vector3.up * 0.3f);
            return;
        }

        PickupPopup pickupPopup = popupObject.GetComponent<PickupPopup>();
        if (pickupPopup != null)
        {
            pickupPopup.Setup(itemName, amount, itemIcon);
        }
    }

    private void AddQuestProgress()
    {
        int currentProgress = StoryProgress.GetInt(QuestProgressKey);
        currentProgress += amount;

        StoryProgress.SetInt(QuestProgressKey, currentProgress);

        if (currentProgress >= questTargetAmount)
        {
            StoryProgress.SetInt(QuestCompleteKey, 1);
        }

        StoryProgress.Save();

        NotifyQuestUI();
    }

    private void NotifyQuestUI()
    {
        QuestObjectiveUI[] questUIs = FindObjectsOfType<QuestObjectiveUI>(true);

        foreach (QuestObjectiveUI questUI in questUIs)
        {
            if (questUI == null) continue;

            questUI.gameObject.SendMessage("RefreshQuestUI", SendMessageOptions.DontRequireReceiver);
            questUI.gameObject.SendMessage("UpdateQuestUI", SendMessageOptions.DontRequireReceiver);
            questUI.gameObject.SendMessage("RefreshFromPlayerPrefs", SendMessageOptions.DontRequireReceiver);
        }
    }

    private string GetFinalItemId()
    {
        if (!string.IsNullOrEmpty(itemId))
            return itemId;

        return gameObject.scene.name + "_" + gameObject.name;
    }

}
