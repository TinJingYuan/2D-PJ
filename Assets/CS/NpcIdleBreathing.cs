using UnityEngine;

// Each resident retains their own authored sprite set and ground pivot.
[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer))]
public sealed class NpcIdleBreathing : MonoBehaviour
{
    [SerializeField] private Sprite[] frames;
    [SerializeField, Min(.1f)] private float period = 2.4f;
    [SerializeField, Range(0f, 1f)] private float phase;

    private SpriteRenderer artwork;

    private void Awake() => artwork = GetComponent<SpriteRenderer>();

    private void Update()
    {
        if (frames == null || frames.Length == 0) return;
        int frame = Mathf.FloorToInt(Mathf.Repeat(Time.time / period + phase, 1f) * frames.Length);
        Sprite sprite = frames[frame];
        if (artwork.sprite != sprite) artwork.sprite = sprite;
    }
}
