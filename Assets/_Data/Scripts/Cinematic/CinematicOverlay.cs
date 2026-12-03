using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Lớp phủ điện ảnh trên màn hình:
/// - Letterbox (2 dải đen trên/dưới) + thẻ tiêu đề vùng đất / tên Boss.
/// - Phụ đề "lời thì thầm" chữ chạy ở cuối màn hình.
/// - Chớp sáng toàn màn hình (nhặt mảnh chìa khóa, Boss gục ngã).
/// - Viền đỏ đập theo nhịp tim + tiếng tim đập khi máu thấp.
/// </summary>
public class CinematicOverlay : MonoBehaviour
{
    private const float LetterboxHeight = 110f;
    private const float LowHpRatio = 0.35f;

    private static CinematicOverlay instance;
    public static CinematicOverlay Instance => instance;

    private RectTransform topBar;
    private RectTransform bottomBar;
    private CanvasGroup titleGroup;
    private TextMeshProUGUI chapterText;
    private TextMeshProUGUI titleText;
    private TextMeshProUGUI subtitleText;
    private Image titleRuleLeft;
    private Image titleRuleRight;
    private CanvasGroup whisperGroup;
    private TextMeshProUGUI whisperText;
    private Image flashImage;
    private Image dangerImage;
    private Image hurtImage;
    private AudioSource heartbeatSource;

    private float letterboxTarget;
    private float letterboxCurrent;
    private int letterboxRequests;
    private Coroutine titleRoutine;
    private Coroutine flashRoutine;
    private readonly Queue<string> whisperQueue = new Queue<string>();
    private bool whisperRunning;
    private float hurtAlpha;
    private float lastHp = -1f;

    public static CinematicOverlay Create()
    {
        GameObject go = new GameObject("CinematicOverlay");
        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        // Dưới HUD kho báu (95) để không che thanh mảnh chìa khóa.
        canvas.sortingOrder = 88;
        CanvasScaler scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        CinematicOverlay overlay = go.AddComponent<CinematicOverlay>();
        overlay.Build();
        return overlay;
    }

    private void Awake()
    {
        instance = this;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private void Build()
    {
        TMP_FontAsset font = TMP_Settings.defaultFontAsset;

        this.dangerImage = CreateImage("DangerVignette", new Color(0.85f, 0f, 0.04f, 0f));
        this.dangerImage.sprite = AtmosphereSprites.EdgeVignette;
        Stretch(this.dangerImage.rectTransform);
        this.hurtImage = CreateImage("HurtFlash", new Color(1f, 0.1f, 0.08f, 0f));
        this.hurtImage.sprite = AtmosphereSprites.EdgeVignette;
        Stretch(this.hurtImage.rectTransform);

        this.flashImage = CreateImage("ScreenFlash", new Color(1f, 1f, 1f, 0f));
        Stretch(this.flashImage.rectTransform);

        this.topBar = CreateImage("LetterboxTop", Color.black).rectTransform;
        this.topBar.anchorMin = new Vector2(0f, 1f);
        this.topBar.anchorMax = new Vector2(1f, 1f);
        this.topBar.pivot = new Vector2(0.5f, 0f);
        this.topBar.sizeDelta = new Vector2(0f, LetterboxHeight);
        this.bottomBar = CreateImage("LetterboxBottom", Color.black).rectTransform;
        this.bottomBar.anchorMin = new Vector2(0f, 0f);
        this.bottomBar.anchorMax = new Vector2(1f, 0f);
        this.bottomBar.pivot = new Vector2(0.5f, 1f);
        this.bottomBar.sizeDelta = new Vector2(0f, LetterboxHeight);

        // Thẻ tiêu đề ngay dưới giữa màn hình: tránh HUD chìa khóa (trên cùng) và bảng thông báo cốt truyện (58% chiều cao).
        GameObject titleRoot = new GameObject("TitleCard", typeof(RectTransform));
        titleRoot.transform.SetParent(transform, false);
        RectTransform titleRect = (RectTransform)titleRoot.transform;
        titleRect.anchorMin = titleRect.anchorMax = new Vector2(0.5f, 0.4f);
        titleRect.sizeDelta = new Vector2(1200f, 220f);
        this.titleGroup = titleRoot.AddComponent<CanvasGroup>();
        this.titleGroup.alpha = 0f;
        this.titleGroup.blocksRaycasts = false;

        this.chapterText = CreateText(titleRect, "Chapter", font, 24f, new Color(1f, 0.85f, 0.45f), new Vector2(0f, 72f));
        this.chapterText.characterSpacing = 18f;
        this.titleText = CreateText(titleRect, "Title", font, 64f, Color.white, new Vector2(0f, 14f));
        this.titleText.fontStyle = FontStyles.Bold;
        this.titleText.characterSpacing = 6f;
        this.titleText.outlineWidth = 0.18f;
        this.titleText.outlineColor = new Color32(20, 10, 2, 255);
        this.subtitleText = CreateText(titleRect, "Subtitle", font, 26f, new Color(0.92f, 0.88f, 0.8f), new Vector2(0f, -52f));
        this.subtitleText.fontStyle = FontStyles.Italic;

        this.titleRuleLeft = CreateImage("RuleLeft", new Color(1f, 0.82f, 0.4f, 0.9f), titleRect);
        this.titleRuleLeft.rectTransform.sizeDelta = new Vector2(260f, 3f);
        this.titleRuleLeft.rectTransform.anchoredPosition = new Vector2(-330f, 72f);
        this.titleRuleRight = CreateImage("RuleRight", new Color(1f, 0.82f, 0.4f, 0.9f), titleRect);
        this.titleRuleRight.rectTransform.sizeDelta = new Vector2(260f, 3f);
        this.titleRuleRight.rectTransform.anchoredPosition = new Vector2(330f, 72f);

        GameObject whisperRoot = new GameObject("Whisper", typeof(RectTransform));
        whisperRoot.transform.SetParent(transform, false);
        RectTransform whisperRect = (RectTransform)whisperRoot.transform;
        whisperRect.anchorMin = whisperRect.anchorMax = new Vector2(0.5f, 0f);
        // Đặt cao hơn ô kỹ năng Resonance ở góc phải dưới.
        whisperRect.anchoredPosition = new Vector2(0f, 290f);
        whisperRect.sizeDelta = new Vector2(1050f, 90f);
        this.whisperGroup = whisperRoot.AddComponent<CanvasGroup>();
        this.whisperGroup.alpha = 0f;
        this.whisperGroup.blocksRaycasts = false;
        Image whisperBack = CreateImage("WhisperBack", new Color(0f, 0f, 0f, 0.45f), whisperRect);
        whisperBack.sprite = AtmosphereSprites.SoftCircle;
        whisperBack.rectTransform.sizeDelta = new Vector2(1100f, 110f);
        this.whisperText = CreateText(whisperRect, "WhisperText", font, 25f, new Color(1f, 0.95f, 0.82f), Vector2.zero);
        this.whisperText.rectTransform.sizeDelta = new Vector2(1000f, 90f);
        this.whisperText.fontStyle = FontStyles.Italic;
        this.whisperText.textWrappingMode = TextWrappingModes.Normal;
        this.whisperText.outlineWidth = 0.2f;
        this.whisperText.outlineColor = new Color32(0, 0, 0, 220);

        this.heartbeatSource = gameObject.AddComponent<AudioSource>();
        this.heartbeatSource.clip = ProceduralAmbience.Heartbeat;
        this.heartbeatSource.loop = true;
        this.heartbeatSource.playOnAwake = false;
        this.heartbeatSource.volume = 0f;
    }

    private void Update()
    {
        // Letterbox trượt vào/ra
        this.letterboxTarget = this.letterboxRequests > 0 ? 1f : 0f;
        this.letterboxCurrent = Mathf.MoveTowards(this.letterboxCurrent, this.letterboxTarget, Time.unscaledDeltaTime * 2.2f);
        float eased = Mathf.SmoothStep(0f, 1f, this.letterboxCurrent);
        this.topBar.anchoredPosition = new Vector2(0f, -LetterboxHeight * eased);
        this.bottomBar.anchoredPosition = new Vector2(0f, LetterboxHeight * eased);

        this.UpdateDanger();
    }

    private void UpdateDanger()
    {
        PlayerCtrl player = PlayerCtrl.Instance;
        float danger = 0f;
        if (player != null && player.PlayerDamReceive != null && !player.PlayerDamReceive.IsDead)
        {
            DamageReceiver hp = player.PlayerDamReceive;
            float ratio = hp.HPMax > 0 ? (float)hp.Hp / hp.HPMax : 1f;
            if (ratio < LowHpRatio) danger = 1f - ratio / LowHpRatio * 0.6f;

            if (this.lastHp >= 0f && hp.Hp < this.lastHp)
            {
                this.hurtAlpha = 0.55f;
                CameraJuice.Shake(0.16f, 0.25f);
            }
            this.lastHp = hp.Hp;
        }

        // Nhịp đập: 2 cú đập gần nhau rồi nghỉ, khớp với tiếng tim.
        float beat = Mathf.Repeat(Time.unscaledTime, 0.85f);
        float pulse = Mathf.Exp(-beat * 9f) + 0.7f * Mathf.Exp(-Mathf.Max(0f, beat - 0.2f) * 9f) * (beat > 0.2f ? 1f : 0f);
        Color d = this.dangerImage.color;
        d.a = danger * (0.55f + 0.45f * Mathf.Clamp01(pulse));
        this.dangerImage.color = d;

        this.hurtAlpha = Mathf.MoveTowards(this.hurtAlpha, 0f, Time.unscaledDeltaTime * 1.6f);
        Color h = this.hurtImage.color;
        h.a = this.hurtAlpha;
        this.hurtImage.color = h;

        float targetVolume = danger * 0.7f;
        this.heartbeatSource.volume = Mathf.MoveTowards(this.heartbeatSource.volume, targetVolume, Time.unscaledDeltaTime);
        if (targetVolume > 0.01f && !this.heartbeatSource.isPlaying) this.heartbeatSource.Play();
        else if (targetVolume <= 0.01f && this.heartbeatSource.volume <= 0.01f && this.heartbeatSource.isPlaying) this.heartbeatSource.Stop();
    }

    public void PushLetterbox() { this.letterboxRequests++; }
    public void PopLetterbox() { this.letterboxRequests = Mathf.Max(0, this.letterboxRequests - 1); }

    public void ShowTitle(string chapter, string title, string subtitle, Color accent, float holdSeconds)
    {
        if (this.titleRoutine != null)
        {
            StopCoroutine(this.titleRoutine);
            this.PopLetterbox();
        }
        this.titleRoutine = StartCoroutine(this.TitleRoutine(chapter, title, subtitle, accent, holdSeconds));
    }

    private IEnumerator TitleRoutine(string chapter, string title, string subtitle, Color accent, float holdSeconds)
    {
        this.PushLetterbox();
        this.chapterText.text = chapter;
        this.chapterText.color = accent;
        this.titleRuleLeft.color = accent;
        this.titleRuleRight.color = accent;
        this.titleText.text = title;
        this.subtitleText.text = subtitle;

        yield return new WaitForSecondsRealtime(0.35f);
        // Chữ tiêu đề giãn dần ra kiểu điện ảnh.
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.9f)
        {
            this.titleGroup.alpha = t;
            this.titleText.characterSpacing = Mathf.Lerp(-8f, 6f, Mathf.SmoothStep(0f, 1f, t));
            float rule = Mathf.SmoothStep(0f, 1f, t);
            this.titleRuleLeft.rectTransform.localScale = new Vector3(rule, 1f, 1f);
            this.titleRuleRight.rectTransform.localScale = new Vector3(rule, 1f, 1f);
            yield return null;
        }
        this.titleGroup.alpha = 1f;
        yield return new WaitForSecondsRealtime(holdSeconds);
        for (float t = 1f; t > 0f; t -= Time.unscaledDeltaTime / 0.7f)
        {
            this.titleGroup.alpha = t;
            yield return null;
        }
        this.titleGroup.alpha = 0f;
        this.PopLetterbox();
        this.titleRoutine = null;
    }

    public void Whisper(string text)
    {
        if (string.IsNullOrEmpty(text)) return;
        this.whisperQueue.Enqueue(text);
        if (!this.whisperRunning) StartCoroutine(this.WhisperRoutine());
    }

    private IEnumerator WhisperRoutine()
    {
        this.whisperRunning = true;
        while (this.whisperQueue.Count > 0)
        {
            string line = this.whisperQueue.Dequeue();
            this.whisperText.text = line;
            this.whisperText.maxVisibleCharacters = 0;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.35f)
            {
                this.whisperGroup.alpha = t;
                yield return null;
            }
            this.whisperGroup.alpha = 1f;
            // Hiệu ứng chữ chạy
            for (int i = 0; i <= line.Length; i++)
            {
                this.whisperText.maxVisibleCharacters = i;
                yield return new WaitForSecondsRealtime(0.025f);
            }
            yield return new WaitForSecondsRealtime(Mathf.Clamp(line.Length * 0.045f, 2f, 4.5f));
            for (float t = 1f; t > 0f; t -= Time.unscaledDeltaTime / 0.5f)
            {
                this.whisperGroup.alpha = t;
                yield return null;
            }
            this.whisperGroup.alpha = 0f;
        }
        this.whisperRunning = false;
    }

    public void Flash(Color color, float duration)
    {
        if (this.flashRoutine != null) StopCoroutine(this.flashRoutine);
        this.flashRoutine = StartCoroutine(this.FlashRoutine(color, duration));
    }

    private IEnumerator FlashRoutine(Color color, float duration)
    {
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / Mathf.Max(0.05f, duration))
        {
            Color c = color;
            c.a = color.a * (1f - t) * (1f - t);
            this.flashImage.color = c;
            yield return null;
        }
        this.flashImage.color = new Color(color.r, color.g, color.b, 0f);
        this.flashRoutine = null;
    }

    private Image CreateImage(string objectName, Color color, Transform parent = null)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent != null ? parent : transform, false);
        Image image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static TextMeshProUGUI CreateText(Transform parent, string objectName, TMP_FontAsset font, float size, Color color, Vector2 position)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI text = go.GetComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.rectTransform.sizeDelta = new Vector2(1200f, size * 1.6f);
        text.rectTransform.anchoredPosition = position;
        return text;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
