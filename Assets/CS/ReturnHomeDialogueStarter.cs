using System.Collections;
using UnityEngine;

public class ReturnHomeDialogueStarter : MonoBehaviour
{
    [Header("要檢查的任務完成旗標")]
    [SerializeField] private string requiredFlag = "FOOD_ALL_BOUGHT";

    [Header("要啟動的對話控制器")]
    [SerializeField] private DialogueTextController dialogueController;

    [Header("是否只啟動一次")]
    [SerializeField] private bool triggerOnlyOnce = true;

    [SerializeField] private string triggerFlag = "RETURN_HOME_ENDING_STARTED";

    private IEnumerator Start()
    {
        yield return null;
        yield return new WaitForSeconds(0.2f);

        if (!GameFlag.Has(requiredFlag))
            yield break;

        if (triggerOnlyOnce && GameFlag.Has(triggerFlag))
            yield break;

        if (dialogueController == null)
            dialogueController = GetComponent<DialogueTextController>();

        if (dialogueController == null)
        {
            Debug.LogWarning("[ReturnHomeDialogueStarter] 沒有指定 DialogueTextController");
            yield break;
        }

        GameFlag.Set(triggerFlag);

        Debug.Log("[ReturnHomeDialogueStarter] 食材已買齊，啟動回家結尾對話");
        dialogueController.BeginDialogueFromBroadcast();
    }
}