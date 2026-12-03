using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// "Game feel" cho camera: rung màn hình, hit-stop, slow-motion và zoom nhấn mạnh.
/// Rung được cộng dồn dạng offset lên localPosition của Main Camera (camera là con của HoldCamera),
/// nên không phá logic bám theo người chơi của FollowPlayer.
/// </summary>
public class CameraJuice : MonoBehaviour
{
    private struct TimeRequest
    {
        public float scale;
        public float endRealtime;
    }

    private static CameraJuice instance;

    private readonly List<TimeRequest> timeRequests = new List<TimeRequest>();
    private float defaultFixedDelta = 0.02f;
    private bool ownsTimeScale;

    private float shakeAmplitude;
    private float shakeEndTime;
    private float shakeDuration;
    private Vector3 appliedShake;
    private Camera shakenCamera;

    private Camera zoomCamera;
    private float zoomBaseSize;
    private float zoomFactor = 1f;
    private float zoomStart;
    private float zoomDuration;
    private float zoomLastApplied = -1f;

    public static CameraJuice Instance
    {
        get
        {
            if (instance == null)
            {
                GameObject go = new GameObject("CameraJuice");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<CameraJuice>();
            }
            return instance;
        }
    }

    private void Awake()
    {
        this.defaultFixedDelta = Time.fixedDeltaTime;
    }

    public static void Shake(float amplitude, float duration)
    {
        CameraJuice juice = Instance;
        if (Time.unscaledTime < juice.shakeEndTime && amplitude < juice.shakeAmplitude) return;
        juice.shakeAmplitude = amplitude;
        juice.shakeDuration = Mathf.Max(0.01f, duration);
        juice.shakeEndTime = Time.unscaledTime + duration;
    }

    public static void HitStop(float realSeconds)
    {
        Instance.RequestTimeScale(0.05f, realSeconds);
    }

    public static void SlowMotion(float scale, float realSeconds)
    {
        Instance.RequestTimeScale(scale, realSeconds);
    }

    /// <summary>Zoom vào (factor &lt; 1) rồi trả về kích thước cũ trong duration giây thực.</summary>
    public static void ZoomPunch(float factor, float duration)
    {
        CameraJuice juice = Instance;
        Camera cam = Camera.main;
        if (cam == null || !cam.orthographic) return;
        if (juice.zoomCamera != cam || Time.unscaledTime > juice.zoomStart + juice.zoomDuration)
            juice.zoomBaseSize = cam.orthographicSize;
        juice.zoomCamera = cam;
        juice.zoomFactor = factor;
        juice.zoomStart = Time.unscaledTime;
        juice.zoomDuration = Mathf.Max(0.1f, duration);
        juice.zoomLastApplied = cam.orthographicSize;
    }

    private void RequestTimeScale(float scale, float realSeconds)
    {
        // Không can thiệp nếu game đang bị dừng bởi menu khác (timeScale = 0 mà không phải do mình).
        if (!this.ownsTimeScale && Time.timeScale < 0.99f) return;
        this.timeRequests.Add(new TimeRequest { scale = scale, endRealtime = Time.unscaledTime + realSeconds });
    }

    public static void ResetAll()
    {
        if (instance == null) return;
        instance.timeRequests.Clear();
        instance.RestoreTime();
        instance.shakeEndTime = 0f;
        instance.zoomDuration = 0f;
    }

    private void Update()
    {
        this.UpdateTimeScale();
    }

    private void LateUpdate()
    {
        this.UpdateShake();
        this.UpdateZoom();
    }

    private void UpdateTimeScale()
    {
        float now = Time.unscaledTime;
        float scale = 1f;
        for (int i = this.timeRequests.Count - 1; i >= 0; i--)
        {
            if (this.timeRequests[i].endRealtime <= now)
            {
                this.timeRequests.RemoveAt(i);
                continue;
            }
            scale = Mathf.Min(scale, this.timeRequests[i].scale);
        }

        if (this.timeRequests.Count == 0)
        {
            if (this.ownsTimeScale) this.RestoreTime();
            return;
        }

        this.ownsTimeScale = true;
        Time.timeScale = scale;
        Time.fixedDeltaTime = this.defaultFixedDelta * Mathf.Max(0.05f, scale);
    }

    private void RestoreTime()
    {
        if (!this.ownsTimeScale) return;
        this.ownsTimeScale = false;
        Time.timeScale = 1f;
        Time.fixedDeltaTime = this.defaultFixedDelta;
    }

    private void UpdateShake()
    {
        Camera cam = Camera.main;
        // Gỡ offset đã cộng ở frame trước trước khi tính offset mới.
        if (this.shakenCamera != null) this.shakenCamera.transform.localPosition -= this.appliedShake;
        this.appliedShake = Vector3.zero;
        this.shakenCamera = cam;
        if (cam == null) return;

        float remaining = this.shakeEndTime - Time.unscaledTime;
        if (remaining <= 0f) return;

        float strength = this.shakeAmplitude * (remaining / this.shakeDuration);
        float t = Time.unscaledTime * 38f;
        this.appliedShake = new Vector3(
            (Mathf.PerlinNoise(t, 0.3f) - 0.5f) * 2f * strength,
            (Mathf.PerlinNoise(0.7f, t) - 0.5f) * 2f * strength,
            0f);
        cam.transform.localPosition += this.appliedShake;
    }

    private void UpdateZoom()
    {
        if (this.zoomCamera == null || this.zoomDuration <= 0f) return;
        // Script khác (vd: MoveCam2War) vừa đổi kích thước camera → nhường quyền, huỷ zoom.
        if (Mathf.Abs(this.zoomCamera.orthographicSize - this.zoomLastApplied) > 0.001f)
        {
            this.zoomDuration = 0f;
            return;
        }
        float k = (Time.unscaledTime - this.zoomStart) / this.zoomDuration;
        if (k >= 1f)
        {
            this.zoomCamera.orthographicSize = this.zoomBaseSize;
            this.zoomDuration = 0f;
            return;
        }
        // Zoom nhanh vào (20% đầu) rồi nhả ra mượt.
        float curve = k < 0.2f ? Mathf.SmoothStep(0f, 1f, k / 0.2f) : 1f - Mathf.SmoothStep(0f, 1f, (k - 0.2f) / 0.8f);
        this.zoomCamera.orthographicSize = this.zoomBaseSize * Mathf.Lerp(1f, this.zoomFactor, curve);
        this.zoomLastApplied = this.zoomCamera.orthographicSize;
    }
}
