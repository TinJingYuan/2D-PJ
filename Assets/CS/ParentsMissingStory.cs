using UnityEngine;

// Shared authored dialogue data, presented through the existing settlement dialogue UI.
[CreateAssetMenu(menuName = "RedDust/Parents Missing Story")]
public sealed class ParentsMissingStory : ScriptableObject
{
    public Sprite neighborPortrait, witnessPortrait;
    public bool requireOfficeEntrance;
    public DialogueTextController.DialogueLine[] notice, guard, guardWaiting;
    public DialogueTextController.DialogueLine[] handoff, homeIntro, bed, door, leaveHome;
    public DialogueTextController.DialogueLine[] neighbor, witness, manager, doubt, records, ending;
    public DialogueTextController.DialogueLine[] waitForInvestigation, waitForNeighbor, managerWaiting;
}
