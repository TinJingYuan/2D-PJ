using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Fixed UI is authored in the Scene. The caller owns story progress and world interactions.
public class IllustratedStoryPlayer : MonoBehaviour
{
    public CanvasGroup surface;
    [SerializeField] private CanvasGroup pageContent;
    public Image illustration, speakerPortrait;
    public TMP_Text narration, hint;
    public PlayerMovement player;
    public UnityEvent onCompleted = new UnityEvent();
    [Min(0)] public float fadeDuration = .3f;
    private static IllustratedStoryPlayer activeStory;
    internal static bool HasActiveStory => activeStory != null && activeStory.IsPlaying;
    public bool IsPlaying { get; private set; }
    public int PageIndex { get; private set; }
    public int LineIndex { get; private set; }
    IllustratedStory story;
    Action finished;
    Action<int> pageChanged;
    bool movementWasEnabled, simulationWasEnabled, ready;
    Rigidbody2D body;
    int shownFrame, lastPage;
    float advanceAfter;
    RectTransform narrationPanel;
    Vector2 panelMin, panelMax, imageMin, imageMax, narrationAnchorMin;
    void RememberPanel()
    {
        if(narrationPanel!=null || narration==null)return;
        narrationAnchorMin = narration.rectTransform.anchorMin;
        narrationPanel=narration.transform.parent as RectTransform;
        if(narrationPanel!=null){panelMin=narrationPanel.anchorMin;panelMax=narrationPanel.anchorMax;}
        if(illustration!=null){imageMin=illustration.rectTransform.anchorMin;imageMax=illustration.rectTransform.anchorMax;}
    }

    void Awake()
    {
        if(surface!=null){surface.alpha=0;surface.blocksRaycasts=false;surface.interactable=false;}
    }
    public bool Play(IllustratedStory sequence, int startPage, Action<int> changed, Action done)
        => PlayRange(sequence, startPage, int.MaxValue, changed, done);

    public bool PlayRange(IllustratedStory sequence, int startPage, int endPage, Action<int> changed, Action done)
    {
        if(HasActiveStory)return false;
        if(sequence==null || sequence.pages==null || sequence.pages.Length==0 || surface==null || illustration==null || narration==null || hint==null)
        {Debug.LogError("[IllustratedStory] 圖文資料或固定 UI 引用不完整。",this);return false;}
        activeStory = this;
        story=sequence;finished=done;pageChanged=changed;IsPlaying=true;ready=false;
        movementWasEnabled=player!=null&&player.enabled;
        body=player!=null?player.GetComponent<Rigidbody2D>():null;
        simulationWasEnabled=body!=null&&body.simulated;
        if(player!=null)player.enabled=false;
        if(body!=null){body.linearVelocity=Vector2.zero;body.simulated=false;}
        surface.blocksRaycasts=true;surface.interactable=true;
        if (pageContent != null) pageContent.alpha = 1;
        PageIndex=Mathf.Clamp(startPage,0,story.pages.Length-1);
        lastPage=Mathf.Clamp(endPage,PageIndex,story.pages.Length-1);ShowPage();
        StartCoroutine(Reveal());return true;
    }
    void ShowPage()
    {
        var page=story.pages[PageIndex];
        RememberPanel();
        // Text-only pages use the same authored panel, enlarged for multiple speakers.
        if(narrationPanel!=null){bool textOnly=page==null||page.illustration==null;
            narrationPanel.anchorMin=textOnly?new Vector2(.12f,.16f):panelMin;
            narrationPanel.anchorMax=textOnly?new Vector2(.88f,.84f):panelMax;
            if(story.splitIllustrationLayout&&!textOnly){narrationPanel.anchorMin=Vector2.zero;narrationPanel.anchorMax=new Vector2(1,.3f);}}
        illustration.rectTransform.anchorMin=story.splitIllustrationLayout?new Vector2(0,.3f):imageMin;
        illustration.rectTransform.anchorMax=story.splitIllustrationLayout?Vector2.one:imageMax;
        illustration.sprite=page!=null?page.illustration:null;
        illustration.enabled=illustration.sprite!=null;
        LineIndex=0;ShowLine();shownFrame=Time.frameCount;pageChanged?.Invoke(PageIndex);
    }
    void ShowLine()
    {
        var page=story.pages[PageIndex];
        bool lines=page!=null&&page.dialogueLines!=null&&page.dialogueLines.Length>0;
        narration.text=lines?page.dialogueLines[LineIndex]:page!=null&&!string.IsNullOrWhiteSpace(page.narration)?page.narration:"（本頁旁白尚未設定）";
        Sprite portrait = lines && page.linePortraits != null && LineIndex < page.linePortraits.Length
            ? page.linePortraits[LineIndex] : null;
        ShowPortrait(portrait);
        float hold = page?.lineHoldSeconds != null && LineIndex < page.lineHoldSeconds.Length
            ? Mathf.Max(0f, page.lineHoldSeconds[LineIndex])
            : 0f;
        advanceAfter = Time.unscaledTime + hold;
        hint.text=lines?$"{StoryInput.ContinueHint}　{LineIndex+1} / {page.dialogueLines.Length}":StoryInput.ContinueHint;
    }
    private void ShowPortrait(Sprite portrait)
    {
        if (speakerPortrait == null) return;

        speakerPortrait.sprite = portrait;
        speakerPortrait.enabled = portrait != null;
        var textAnchor = narrationAnchorMin;
        if (portrait != null) textAnchor.x = speakerPortrait.rectTransform.anchorMax.x + .017f;
        narration.rectTransform.anchorMin = textAnchor;
    }

    IEnumerator NextLine()
    {
        // Dialogue advances without swapping or fading the illustration.
        LineIndex++;ShowLine();shownFrame=Time.frameCount;
        while(Keyboard.current!=null&&Keyboard.current.spaceKey.isPressed)yield return null;
        yield return null;ready=true;
    }
    IEnumerator Reveal()
    {
        yield return Fade(1);
        // Finish the opening before accepting a new Space press.
        while(Keyboard.current!=null&&Keyboard.current.spaceKey.isPressed)yield return null;
        yield return null;ready=true;
    }
    void Update()
    {
        if(!IsPlaying||!ready||Time.frameCount<=shownFrame||Time.unscaledTime<advanceAfter||!StoryInput.TryAdvance())return;
        var lines=story.pages[PageIndex].dialogueLines;
        if(lines!=null&&LineIndex+1<lines.Length){ready=false;StartCoroutine(NextLine());}
        else if(PageIndex<lastPage){ready=false;StartCoroutine(NextPage());}
        else{ready=false;StartCoroutine(Complete());}
    }
    IEnumerator NextPage()
    {
        // Keep the black backdrop opaque while swapping artwork and captions.
        var pages = pageContent != null ? pageContent : surface;
        yield return FadeGroup(pages, 0);
        PageIndex++;
        ShowPage();
        yield return FadeGroup(pages, 1);
        while(Keyboard.current!=null&&Keyboard.current.spaceKey.isPressed)yield return null;
        yield return null;ready=true;
    }
    IEnumerator Complete()
    {
        yield return Fade(0);
        while(Keyboard.current!=null&&Keyboard.current.spaceKey.isPressed)yield return null;
        yield return null;
        var callback=finished;finished=null;pageChanged=null;
        Restore();onCompleted.Invoke();callback?.Invoke();
    }
    IEnumerator Fade(float target) => FadeGroup(surface, target);

    IEnumerator FadeGroup(CanvasGroup group, float target)
    {
        float from = group.alpha;
        for (float t = 0; t < fadeDuration; t += Time.unscaledDeltaTime)
        {
            group.alpha = Mathf.Lerp(from, target, t / fadeDuration);
            yield return null;
        }
        group.alpha = target;
    }
    void Restore()
    {
        if(!IsPlaying)return;
        IsPlaying=false;ready=false;
        if (activeStory == this) activeStory = null;
        StoryInput.BlockWorldForFrame();
        if(surface!=null){surface.alpha=0;surface.blocksRaycasts=false;surface.interactable=false;}
        if (pageContent != null) pageContent.alpha = 1;
        if(player!=null)player.enabled=movementWasEnabled;
        if(body!=null){body.linearVelocity=Vector2.zero;body.simulated=simulationWasEnabled;}
        if(narrationPanel!=null){narrationPanel.anchorMin=panelMin;narrationPanel.anchorMax=panelMax;}
        if(illustration!=null){illustration.rectTransform.anchorMin=imageMin;illustration.rectTransform.anchorMax=imageMax;}
        ShowPortrait(null);
        story=null;
    }
    void OnDisable(){StopAllCoroutines();finished=null;pageChanged=null;Restore();}
}
