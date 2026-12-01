// 职责：固定俯视角相机，平滑跟随玩家，支持屏幕微震
// 依赖：GameManager / GameBalance
// 调用者：场景主相机挂载；FeedbackManager 调用 Shake
using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    public static CameraFollow Instance { get; private set; }

    [Tooltip("跟随目标（玩家）")] public Transform target;

    Camera cam;
    float shakeTime, shakeDuration, shakeAmp;

    void Awake()
    {
        Instance = this;
        cam = GetComponent<Camera>();
    }

    void Start()
    {
        var b = GameManager.Instance.Balance;
        cam.fieldOfView = b.cameraFov;
        float pitch = Mathf.Atan2(b.cameraHeight, b.cameraBackDistance) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(pitch, 0f, 0f);
        if (target != null) transform.position = Desired(b);
    }

    Vector3 Desired(GameBalance b)
    {
        return target.position + new Vector3(0f, b.cameraHeight, -b.cameraBackDistance);
    }

    void LateUpdate()
    {
        if (target == null) return;
        var b = GameManager.Instance.Balance;
        float k = 1f - Mathf.Exp(-b.cameraFollowSmooth * Time.deltaTime);
        Vector3 basePos = Vector3.Lerp(transform.position - ShakeOffsetCache, Desired(b), k);

        Vector3 shake = Vector3.zero;
        if (shakeTime > 0f)
        {
            shakeTime -= Time.deltaTime;
            float t = Mathf.Clamp01(shakeTime / Mathf.Max(0.0001f, shakeDuration));
            shake = Random.insideUnitSphere * shakeAmp * t;
        }
        ShakeOffsetCache = shake;
        transform.position = basePos + shake;
    }

    Vector3 ShakeOffsetCache;

    /// <summary>触发屏幕微震。</summary>
    public void Shake(float amplitude, float duration)
    {
        shakeAmp = amplitude;
        shakeDuration = duration;
        shakeTime = duration;
    }
}
