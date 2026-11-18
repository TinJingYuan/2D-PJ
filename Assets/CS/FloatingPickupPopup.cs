using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class FloatingPickupPopup : MonoBehaviour
{
    [Header("文字")]
    [SerializeField] private TextMeshProUGUI popupText;

    [Header("圖片")]
    [SerializeField] private Image iconImage;

    [Header("往上飄速度")]
    [SerializeField] private float floatSpeed = 1.2f;

    [Header("存在時間")]
    [SerializeField] private float lifeTime = 1.2f;

    [Header("淡出開始比例")]
    [SerializeField] [Range(0f, 1f)] private float fadeStartPercent = 0.35f;

    private float timer = 0f;
    private Color textColor = Color.white;
    private Color iconColor = Color.white;

    private Transform followTarget;
    private Vector3 currentOffset;
    private Camera mainCam;

    private void Awake()
    {
        mainCam = Camera.main;

        if (popupText != null)
            textColor = popupText.color;

        if (iconImage != null)
            iconColor = iconImage.color;
    }

    public void Setup(int amount, string itemName, Sprite itemIcon, Transform target = null, Vector3 initialOffset = default)
    {
        timer = 0f;
        followTarget = target;
        currentOffset = initialOffset;

        if (popupText != null)
        {
            popupText.text = "+" + amount + " " + itemName;
            textColor = popupText.color;
            textColor.a = 1f;
            popupText.color = textColor;
        }

        if (iconImage != null)
        {
            iconImage.sprite = itemIcon;
            iconImage.gameObject.SetActive(itemIcon != null);
            iconColor = iconImage.color;
            iconColor.a = 1f;
            iconImage.color = iconColor;
        }
    }

    private void Update()
    {
        timer += Time.deltaTime;

        if (mainCam == null)
            mainCam = Camera.main;

        if (followTarget != null && mainCam != null)
        {
            currentOffset += Vector3.up * floatSpeed * Time.deltaTime;
            Vector3 worldPos = followTarget.position + currentOffset;
            transform.position = mainCam.WorldToScreenPoint(worldPos);
        }
        else
        {
            transform.position += Vector3.up * (floatSpeed * 50f) * Time.deltaTime;
        }

        float fadeStartTime = lifeTime * fadeStartPercent;

        if (timer >= fadeStartTime)
        {
            float fadeT = Mathf.InverseLerp(fadeStartTime, lifeTime, timer);
            float alpha = Mathf.Lerp(1f, 0f, fadeT);

            if (popupText != null)
            {
                Color c = textColor;
                c.a = alpha;
                popupText.color = c;
            }

            if (iconImage != null)
            {
                Color c = iconColor;
                c.a = alpha;
                iconImage.color = c;
            }
        }

        if (timer >= lifeTime)
        {
            Destroy(gameObject);
        }
    }
}