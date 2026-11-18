using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class PickupPopup : MonoBehaviour
{
    [SerializeField] private TMP_Text itemText;
    [SerializeField] private Image itemImage;

    [SerializeField] private float floatSpeed = 60f;
    [SerializeField] private float lifeTime = 1.2f;

    private CanvasGroup canvasGroup;
    private RectTransform rectTransform;
    private float timer;

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        rectTransform = GetComponent<RectTransform>();

        if (canvasGroup == null)
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
    }

    public void Setup(string itemName, int amount, Sprite icon)
    {
        if (itemText != null)
            itemText.text = $"+{amount} {itemName}";

        if (itemImage != null)
        {
            itemImage.sprite = icon;
            itemImage.enabled = icon != null;
        }
    }

    private void Update()
    {
        timer += Time.deltaTime;

        if (rectTransform != null)
            rectTransform.anchoredPosition += Vector2.up * floatSpeed * Time.deltaTime;

        canvasGroup.alpha = Mathf.Lerp(1f, 0f, timer / lifeTime);

        if (timer >= lifeTime)
            Destroy(gameObject);
    }
}