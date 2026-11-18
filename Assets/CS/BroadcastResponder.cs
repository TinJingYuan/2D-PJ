using UnityEngine;
using UnityEngine.Events;
using System.Collections;
public class BroadcastResponder : MonoBehaviour
{
    [Header("要監聽的廣播名稱")]
    [SerializeField] private string listenEventName = "MOVE_DONE";

    [Header("收到後要顯示的物件(可多個)")]
    [SerializeField] private GameObject[] targetObjects;

    [Header("收到後是否自動啟動 DialogueTextController")]
    [SerializeField] private bool autoStartDialogue = true;

    [Header("是否只觸發一次（只限制目前這個場景物件生命週期）")]
    [SerializeField] private bool triggerOnlyOnce = true;

    [Header("是否跨場景也只觸發一次")]
    [SerializeField] private bool triggerOnlyOnceAcrossScenes = false;

    [Header("跨場景觸發紀錄ID，可留空自動使用廣播名稱")]
    [SerializeField] private string responderUniqueID = "";

    [Header("收到廣播後的額外事件")]
    [SerializeField] private UnityEvent onReceive;

    private bool hasTriggered = false;

    private void OnEnable()
    {
        GameBroadcast.OnBroadcast += HandleBroadcast;
    }
    private IEnumerator Start()
    {
        yield return null;
        GameBroadcast.SendPending();
    }
    private void OnDisable()
    {
        GameBroadcast.OnBroadcast -= HandleBroadcast;
    }

    private string GetResponderFlagKey()
    {
        if (!string.IsNullOrWhiteSpace(responderUniqueID))
            return responderUniqueID;

        return $"BroadcastResponder::{listenEventName}";
    }

    private void HandleBroadcast(string eventName)
    {
        if (eventName != listenEventName)
            return;

        if (triggerOnlyOnce && hasTriggered)
            return;

        if (triggerOnlyOnceAcrossScenes && GameFlag.Has(GetResponderFlagKey()))
            return;

        hasTriggered = true;

        if (triggerOnlyOnceAcrossScenes)
            GameFlag.Set(GetResponderFlagKey());

        if (targetObjects != null)
        {
            foreach (GameObject obj in targetObjects)
            {
                if (obj != null)
                {
                    obj.SetActive(true);

                    if (autoStartDialogue)
                    {
                        DialogueTextController dialogue =
                            obj.GetComponent<DialogueTextController>();

                        if (dialogue != null)
                        {
                            dialogue.BeginDialogueFromBroadcast();
                        }
                    }
                }
            }
        }

        onReceive?.Invoke();
    }
}