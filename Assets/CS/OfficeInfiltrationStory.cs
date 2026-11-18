using UnityEngine;
[CreateAssetMenu(menuName="RedDust/Office Infiltration Story")]
public sealed class OfficeInfiltrationStory : ScriptableObject
{
    public Sprite registerCloseup, transferCloseup;
    public DialogueTextController.DialogueLine[] intro, register, registerRepeat, cabinetLocked, transfer, transferRepeat, exitLocked, escapeIntro, ending;
}
