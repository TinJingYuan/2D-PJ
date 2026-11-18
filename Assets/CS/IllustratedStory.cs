using UnityEngine;

[CreateAssetMenu(menuName = "RedDust/Illustrated Story")]
public class IllustratedStory : ScriptableObject
{
    [System.Serializable]
    public class Page
    {
        public Sprite illustration;
        [TextArea(3, 8)] public string narration;
        [TextArea(2, 5)] public string[] dialogueLines;
        public Sprite[] linePortraits;
        [Min(0)] public float[] lineHoldSeconds;
    }
    public string storyId;
    public bool splitIllustrationLayout;
    public Page[] pages;
}
