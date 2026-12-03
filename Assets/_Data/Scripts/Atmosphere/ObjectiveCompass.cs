using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// La bàn chỉ đường: mũi tên vàng nằm ở mép màn hình chỉ về mục tiêu tiếp theo của hành trình
/// (Bản đồ → Mảnh chìa khóa → Bia đá cổ ngữ → Hộ vệ → Bàn thờ / Cổng sang vùng mới → Rương kho báu).
/// Khi mục tiêu đã nằm trong khung hình, mũi tên chuyển thành dấu chỉ nhấp nhô ngay trên mục tiêu.
/// </summary>
public class ObjectiveCompass : MonoBehaviour
{
    private const float RefreshInterval = 0.35f;
    private const float EdgePadding = 70f;

    private RectTransform arrow;
    private Image arrowImage;
    private TextMeshProUGUI label;
    private CanvasGroup group;
    private Transform target;
    private Vector3 targetOffset;
    private string targetLabel;
    private float nextRefresh;

    public static ObjectiveCompass Create()
    {
        GameObject canvasObject = new GameObject("ObjectiveCompassCanvas");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 40;
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        ObjectiveCompass compass = canvasObject.AddComponent<ObjectiveCompass>();
        compass.BuildUi();
        return compass;
    }

    private void BuildUi()
    {
        GameObject arrowObject = new GameObject("CompassArrow");
        arrowObject.transform.SetParent(transform, false);
        this.arrow = arrowObject.AddComponent<RectTransform>();
        this.arrow.sizeDelta = new Vector2(58f, 58f);
        this.arrowImage = arrowObject.AddComponent<Image>();
        this.arrowImage.sprite = AtmosphereSprites.CompassArrow;
        this.arrowImage.color = new Color(1f, 0.84f, 0.3f, 1f);
        this.arrowImage.raycastTarget = false;
        this.group = arrowObject.AddComponent<CanvasGroup>();
        this.group.blocksRaycasts = false;
        this.group.alpha = 0f;

        GameObject labelObject = new GameObject("CompassLabel");
        labelObject.transform.SetParent(transform, false);
        RectTransform labelRect = labelObject.AddComponent<RectTransform>();
        labelRect.sizeDelta = new Vector2(360f, 60f);
        this.label = labelObject.AddComponent<TextMeshProUGUI>();
        if (TMP_Settings.defaultFontAsset != null) this.label.font = TMP_Settings.defaultFontAsset;
        this.label.fontSize = 22f;
        this.label.alignment = TextAlignmentOptions.Center;
        this.label.color = new Color(1f, 0.93f, 0.7f, 1f);
        this.label.outlineWidth = 0.25f;
        this.label.outlineColor = new Color32(30, 16, 4, 230);
        this.label.raycastTarget = false;
        this.label.text = string.Empty;
    }

    private void Update()
    {
        if (Time.unscaledTime >= this.nextRefresh)
        {
            this.nextRefresh = Time.unscaledTime + RefreshInterval;
            this.ResolveTarget();
        }

        Camera cam = Camera.main;
        PlayerCtrl player = PlayerCtrl.Instance;
        bool visible = cam != null && player != null && this.target != null && this.target.gameObject.activeInHierarchy && Time.timeScale > 0f;
        this.group.alpha = Mathf.MoveTowards(this.group.alpha, visible ? 1f : 0f, Time.unscaledDeltaTime * 4f);
        this.label.alpha = this.group.alpha;
        if (!visible) return;

        Vector3 worldTarget = this.target.position + this.targetOffset;
        Vector3 viewport = cam.WorldToViewportPoint(worldTarget);
        RectTransform canvasRect = (RectTransform)transform;
        Vector2 canvasSize = canvasRect.rect.size;
        float distance = Vector2.Distance(player.transform.position, this.target.position);
        float bob = Mathf.Sin(Time.unscaledTime * 5f);

        bool onScreen = viewport.z > 0f && viewport.x > 0.06f && viewport.x < 0.94f && viewport.y > 0.08f && viewport.y < 0.92f;
        if (onScreen)
        {
            // Dấu chỉ nhấp nhô ngay trên mục tiêu, mũi tên chúc xuống.
            Vector2 screen = new Vector2((viewport.x - 0.5f) * canvasSize.x, (viewport.y - 0.5f) * canvasSize.y);
            this.arrow.anchoredPosition = screen + new Vector2(0f, 70f + bob * 10f);
            this.arrow.localRotation = Quaternion.Euler(0f, 0f, -90f);
            this.arrow.localScale = Vector3.one * 0.8f;
            this.label.rectTransform.anchoredPosition = this.arrow.anchoredPosition + new Vector2(0f, 48f);
            this.label.text = this.targetLabel;
            return;
        }

        Vector2 direction = new Vector2(viewport.x - 0.5f, viewport.y - 0.5f);
        if (viewport.z < 0f) direction = -direction;
        if (direction.sqrMagnitude < 0.0001f) direction = Vector2.up;
        direction.Normalize();

        Vector2 half = canvasSize * 0.5f - new Vector2(EdgePadding, EdgePadding);
        float scale = Mathf.Min(half.x / Mathf.Max(0.0001f, Mathf.Abs(direction.x)), half.y / Mathf.Max(0.0001f, Mathf.Abs(direction.y)));
        Vector2 edge = direction * scale;
        this.arrow.anchoredPosition = edge - direction * (bob * 6f);
        this.arrow.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        this.arrow.localScale = Vector3.one;
        this.label.rectTransform.anchoredPosition = edge - direction * 70f;
        this.label.text = $"{this.targetLabel}\n<size=18>{Mathf.RoundToInt(distance)} m</size>";
    }

    private void SetTarget(Component component, string text, float offsetY = 0.6f)
    {
        this.target = component != null ? component.transform : null;
        this.targetLabel = text;
        this.targetOffset = new Vector3(0f, offsetY, 0f);
    }

    private void ResolveTarget()
    {
        LandTheme theme = LandThemeResolver.Current;
        LostTreasureManager manager = LostTreasureManager.Instance;

        if (theme == LandTheme.CursedTemple && this.ResolveTempleTarget(manager)) return;
        if (theme == LandTheme.TreasureSanctum)
        {
            this.ResolveSanctumTarget(manager);
            return;
        }

        MapPieceTrigger mapPiece = FindAnyObjectByType<MapPieceTrigger>();
        if (mapPiece != null && mapPiece.gameObject.activeInHierarchy && theme == LandTheme.ForestStart)
        {
            this.SetTarget(mapPiece, "Tấm Bản Đồ Cổ");
            return;
        }

        KeyFragmentPickup fragment = this.FindPendingFragment(manager);
        if (fragment != null)
        {
            this.SetTarget(fragment, "Mảnh Chìa Khóa", 0.9f);
            return;
        }

        SceneTransition exit = this.FindExit();
        this.SetTarget(exit, exit != null ? "Cổng sang vùng đất mới" : null, 1.2f);
    }

    private bool ResolveTempleTarget(LostTreasureManager manager)
    {
        AncientRunePillar pillar = FindAnyObjectByType<AncientRunePillar>();
        if (pillar != null && !pillar.IsActivated && (manager == null || !manager.HasFragment(3)))
        {
            this.SetTarget(pillar, "Bia Đá Cổ Ngữ", 1.6f);
            return true;
        }

        CursedTempleGuardian guardian = FindAnyObjectByType<CursedTempleGuardian>();
        if (guardian != null && !guardian.IsDead)
        {
            this.SetTarget(guardian, "Hộ Vệ Đền Cổ", 2.4f);
            return true;
        }

        KeyFragmentPickup fragment = this.FindPendingFragment(manager);
        if (fragment != null)
        {
            this.SetTarget(fragment, "Mảnh Chìa Khóa Cuối Cùng", 0.9f);
            return true;
        }

        RescuePrincessStory altar = FindAnyObjectByType<RescuePrincessStory>();
        if (altar != null)
        {
            this.SetTarget(altar, "Bàn Thờ Cổ Đại", 1.4f);
            return true;
        }
        return false;
    }

    private void ResolveSanctumTarget(LostTreasureManager manager)
    {
        SpecialBattleFlow battle = FindAnyObjectByType<SpecialBattleFlow>();
        bool battleDone = battle == null || battle.IsBattleFinished;
        bool chestOpened = manager != null && manager.IsChestOpened;
        if (!battleDone || chestOpened)
        {
            this.SetTarget(null, null);
            return;
        }

        MysteryTreasureChest chest = FindAnyObjectByType<MysteryTreasureChest>();
        this.SetTarget(chest, "Rương Kho Báu", 0.4f);
    }

    private KeyFragmentPickup FindPendingFragment(LostTreasureManager manager)
    {
        KeyFragmentPickup[] fragments = FindObjectsByType<KeyFragmentPickup>(FindObjectsSortMode.None);
        for (int i = 0; i < fragments.Length; i++)
        {
            KeyFragmentPickup f = fragments[i];
            if (f == null || !f.gameObject.activeInHierarchy) continue;
            if (manager != null && manager.HasFragment(f.FragmentIndex)) continue;
            return f;
        }
        return null;
    }

    private SceneTransition FindExit()
    {
        SceneTransition[] exits = FindObjectsByType<SceneTransition>(FindObjectsSortMode.None);
        SceneTransition best = null;
        for (int i = 0; i < exits.Length; i++)
        {
            SceneTransition exit = exits[i];
            if (exit == null || !exit.gameObject.activeInHierarchy) continue;
            if (!LandThemeResolver.IsForwardExit(exit)) continue;
            Collider2D col = exit.GetComponent<Collider2D>();
            if (col != null && !col.enabled) continue;
            best = exit;
            break;
        }
        return best;
    }
}
