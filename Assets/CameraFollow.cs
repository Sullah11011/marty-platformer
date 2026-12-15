using UnityEngine;

/// <summary>Side-scrolling camera that only moves forward (like the classic platformers).</summary>
[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    public static float LeftLimit;

    public Transform target;
    public float levelWidth = 150f;
    public float cameraY = 7f;
    public float smoothing = 12f;

    Camera cam;

    void Awake()
    {
        cam = GetComponent<Camera>();
        LeftLimit = -1000f;
    }

    void LateUpdate()
    {
        if (target == null) return;
        float half = cam.orthographicSize * cam.aspect;
        float desired = Mathf.Max(transform.position.x, target.position.x);
        desired = Mathf.Clamp(desired, half, Mathf.Max(half, levelWidth - half));
        float x = Mathf.Lerp(transform.position.x, desired, 1f - Mathf.Exp(-smoothing * Time.deltaTime));
        transform.position = new Vector3(x, cameraY, -10f);
        LeftLimit = x - half;
    }
}
