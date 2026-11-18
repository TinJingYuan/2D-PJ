using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;

    [Header("Map Bounds")]
    public float minX;
    public float maxX;
    public float minY;
    public float maxY;

    [Header("Follow")]
    public float smoothSpeed = 10f;

    private Camera cam;
    private float halfHeight;
    private float halfWidth;

    void Awake()
    {
        cam = GetComponent<Camera>();
    }

    internal void SnapToTarget()
    {
        if (target != null && cam != null) transform.position = FollowPosition();
    }

    void LateUpdate()
    {
        if (target == null || cam == null) return;
        transform.position = Vector3.Lerp(transform.position, FollowPosition(), smoothSpeed * Time.deltaTime);
    }

    private Vector3 FollowPosition()
    {

        // 計算鏡頭可視範圍的一半
        halfHeight = cam.orthographicSize;
        halfWidth = halfHeight * cam.aspect;

        // 讓鏡頭中心點不要超出地圖可容許範圍
        float clampedX = Mathf.Clamp(target.position.x, minX + halfWidth, maxX - halfWidth);
        float clampedY = Mathf.Clamp(target.position.y, minY + halfHeight, maxY - halfHeight);

        return new Vector3(clampedX, clampedY, transform.position.z);
    }
}