using TMPro;
using UnityEngine;

// First-scene foundation objective. Progress lasts for this scene visit only.
public class NewHomeQuestController : MonoBehaviour
{
    public TMP_Text questText;
    [Header("抵達後的主線提示")]
    public bool useArrivalObjective = false;
    [TextArea] public string arrivalObjective = "蒐集木材，準備搭建住處。";
    public string motherEvent = "NEW_HOME_MOTHER_DONE";
    public string fatherEvent = "NEW_HOME_FATHER_DONE";
    private bool motherDone, fatherDone;
    public int CompletedCount => (motherDone ? 1 : 0) + (fatherDone ? 1 : 0);
    private void OnEnable() { GameBroadcast.OnBroadcast += Receive; Refresh(); }
    private void OnDisable() { GameBroadcast.OnBroadcast -= Receive; }
    private void Receive(string eventName)
    {
        if (eventName == motherEvent) motherDone = true;
        else if (eventName == fatherEvent) fatherDone = true;
        else return;
        Refresh();
    }
    private void Refresh()
    {
        if (questText != null && useArrivalObjective)
        {
            questText.text = arrivalObjective;
            return;
        }
        if (questText != null)
            questText.text = CompletedCount == 2 ? "家人交談完成\n接下來的任務待設定" : $"安頓新家\n與父母交談（{CompletedCount}/2）";
    }
}
