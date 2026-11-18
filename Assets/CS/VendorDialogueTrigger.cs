using UnityEngine;

public class VendorDialogueTrigger : WorldInteractionTrigger
{
    [Header("要啟動的對話控制器")]
    [SerializeField] private DialogueTextController dialogueController;

    [Header("對話結束後要出現的物品")]
    [SerializeField] private GameObject rewardItem;

    [Header("是否只觸發一次")]
    [SerializeField] private bool triggerOnlyOnce = true;

    private bool hasTriggered = false;

    private void Start()
    {
        if (rewardItem == null) return;
        var pickup = rewardItem.GetComponent<PickupItem>();
        if (pickup == null || !pickup.savePickedState)
        {
            rewardItem.SetActive(false);
            return;
        }

        hasTriggered = pickup.IsPicked || (dialogueController != null && dialogueController.HasPlayed);
        rewardItem.SetActive(hasTriggered && !pickup.IsPicked);
    }

    protected override bool Available => dialogueController != null && (!triggerOnlyOnce || !hasTriggered);

    internal override void Interact()
    {
        hasTriggered = true;
        dialogueController.BeginDialogueFromBroadcast();
    }

    public void SpawnRewardItem()
    {
        if (rewardItem != null)
            rewardItem.SetActive(true);
    }
}
