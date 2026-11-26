using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Displays the "Finding the Ancient Map" prologue and backstory on MainMenu.
/// Gives players the narrative hook: finding the map and beginning the quest.
/// </summary>
public class MainMenuStoryPrologue : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoAttachOnMainMenu()
    {
        if (SceneManager.GetActiveScene().name != "MainMenu") return;

        if (FindFirstObjectByType<MainMenuStoryPrologue>() == null)
        {
            GameObject obj = new GameObject("MainMenuStoryPrologue");
            obj.AddComponent<MainMenuStoryPrologue>();
        }
    }

    private GameObject prologueModal;
    private Image swordBtnImg;
    private Image bowBtnImg;
    private TextMeshProUGUI weaponHintText;

    private void Start()
    {
        // Delay one frame so all Start() methods (incl. BtnStart.StartMenuGame) have run,
        // ensuring we attach the modal to the correct persistent canvas AFTER any
        // transition canvas has been disabled by BtnStart.
        StartCoroutine(this.BuildPrologueUIDelayed());
    }

    private IEnumerator BuildPrologueUIDelayed()
    {
        // Wait one frame so all Start() methods finish, then build the modal on the
        // correct canvas (sortingOrder=0). The transition canvas (sortingOrder=1) is
        // managed by BtnStart separately and will NOT affect our modal.
        yield return null;
        this.BuildPrologueUI();
    }

    private void BuildPrologueUI()
    {
        // Find the main UI canvas by name and sortingOrder=0 (not the transition canvas).
        Canvas canvas = null;
        foreach (Canvas c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
        {
            if (c.name == "Canvas" && c.sortingOrder == 0)
            {
                canvas = c;
                break;
            }
        }
        // Fallback: any ScreenSpace canvas with sortingOrder == 0
        if (canvas == null)
        {
            foreach (Canvas c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (c.sortingOrder == 0 && c.renderMode != RenderMode.WorldSpace)
                {
                    canvas = c;
                    break;
                }
            }
        }
        if (canvas == null) return;

        // Modal container
        this.prologueModal = new GameObject("StoryPrologueModal", typeof(RectTransform));
        this.prologueModal.transform.SetParent(canvas.transform, false);

        RectTransform rect = this.prologueModal.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, 20f);
        rect.sizeDelta = new Vector2(640f, 370f);

        // Background box
        Image bg = this.prologueModal.AddComponent<Image>();
        bg.color = new Color(0.08f, 0.1f, 0.14f, 0.94f);

        // Border
        Outline outline = this.prologueModal.AddComponent<Outline>();
        outline.effectColor = new Color(1f, 0.82f, 0.28f, 0.85f);
        outline.effectDistance = new Vector2(3f, -3f);

        // Title
        GameObject titleObj = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI));
        titleObj.transform.SetParent(this.prologueModal.transform, false);
        RectTransform titleRect = titleObj.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0f, 0.82f);
        titleRect.anchorMax = new Vector2(1f, 0.96f);
        titleRect.anchoredPosition = Vector2.zero;
        titleRect.sizeDelta = Vector2.zero;

        TextMeshProUGUI titleText = titleObj.GetComponent<TextMeshProUGUI>();
        if (TMP_Settings.defaultFontAsset != null) titleText.font = TMP_Settings.defaultFontAsset;
        titleText.text = "BỐI CẢNH: BẢN ĐỒ KHO BÁU THẤT LẠC";
        titleText.fontSize = 18f;
        titleText.fontStyle = FontStyles.Bold;
        titleText.alignment = TextAlignmentOptions.Center;
        titleText.color = new Color(1f, 0.88f, 0.35f);

        // Lore Story text
        GameObject bodyObj = new GameObject("StoryText", typeof(RectTransform), typeof(TextMeshProUGUI));
        bodyObj.transform.SetParent(this.prologueModal.transform, false);
        RectTransform bodyRect = bodyObj.GetComponent<RectTransform>();
        bodyRect.anchorMin = new Vector2(0.06f, 0.42f);
        bodyRect.anchorMax = new Vector2(0.94f, 0.80f);
        bodyRect.anchoredPosition = Vector2.zero;
        bodyRect.sizeDelta = Vector2.zero;

        TextMeshProUGUI bodyText = bodyObj.GetComponent<TextMeshProUGUI>();
        if (TMP_Settings.defaultFontAsset != null) bodyText.font = TMP_Settings.defaultFontAsset;
        bodyText.text = "Tại một phế tích hoang tàn, bạn vô tình nhặt được một tấm <color=#FFDD55>Bản Đồ Da Thú Cổ Xưa</color> đã nhuốm màu thời gian.\n\n"
                      + "Bản đồ chỉ lối qua <b>4 vùng đất hiểm trở</b>, nơi cất giữ <b>4 Mảnh Chìa Khóa Cổ</b>. Hãy vượt qua cạm bẫy, giải mã cơ quan, đánh bại các Hộ Vệ Thần để ghép thành <color=#FFDD55>Chìa Khóa Hoàn Chỉnh</color> và mở <color=#FFAA33>Rương Kho Báu Bí Ẩn</color>!";
        bodyText.fontSize = 14f;
        bodyText.alignment = TextAlignmentOptions.Center;
        bodyText.lineSpacing = 14f;
        bodyText.color = new Color(0.92f, 0.92f, 0.95f);

        // Starting Weapon Selector
        GameObject weaponLabelObj = new GameObject("WeaponSelectLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
        weaponLabelObj.transform.SetParent(this.prologueModal.transform, false);
        RectTransform weaponLabelRect = weaponLabelObj.GetComponent<RectTransform>();
        weaponLabelRect.anchorMin = new Vector2(0.06f, 0.31f);
        weaponLabelRect.anchorMax = new Vector2(0.94f, 0.40f);
        weaponLabelRect.anchoredPosition = Vector2.zero;
        weaponLabelRect.sizeDelta = Vector2.zero;

        this.weaponHintText = weaponLabelObj.GetComponent<TextMeshProUGUI>();
        if (TMP_Settings.defaultFontAsset != null) this.weaponHintText.font = TMP_Settings.defaultFontAsset;
        this.weaponHintText.fontSize = 13f;
        this.weaponHintText.fontStyle = FontStyles.Bold;
        this.weaponHintText.alignment = TextAlignmentOptions.Center;
        this.weaponHintText.color = new Color(0.85f, 0.92f, 1f);

        this.swordBtnImg = this.CreateWeaponButton("BtnWeaponSword", "KIẾM (Cận chiến)", new Vector2(0.14f, 0.20f), new Vector2(0.48f, 0.30f), () => this.SelectStartingWeapon(false));
        this.bowBtnImg = this.CreateWeaponButton("BtnWeaponBow", "CUNG TÊN (Tầm xa)", new Vector2(0.52f, 0.20f), new Vector2(0.86f, 0.30f), () => this.SelectStartingWeapon(true));
        this.RefreshWeaponSelectionUI();

        // Close / Confirm button
        GameObject btnObj = new GameObject("BtnStartAdventure", typeof(RectTransform), typeof(Image), typeof(Button));
        btnObj.transform.SetParent(this.prologueModal.transform, false);
        RectTransform btnRect = btnObj.GetComponent<RectTransform>();
        btnRect.anchorMin = new Vector2(0.26f, 0.05f);
        btnRect.anchorMax = new Vector2(0.74f, 0.16f);
        btnRect.anchoredPosition = Vector2.zero;
        btnRect.sizeDelta = Vector2.zero;

        Image btnImg = btnObj.GetComponent<Image>();
        btnImg.color = new Color(0.75f, 0.55f, 0.12f, 0.95f);

        Button btn = btnObj.GetComponent<Button>();
        btn.onClick.AddListener(this.OnConfirmPrologue);

        GameObject btnTextObj = new GameObject("BtnText", typeof(RectTransform), typeof(TextMeshProUGUI));
        btnTextObj.transform.SetParent(btnObj.transform, false);
        RectTransform btnTextRect = btnTextObj.GetComponent<RectTransform>();
        btnTextRect.anchorMin = Vector2.zero;
        btnTextRect.anchorMax = Vector2.one;
        btnTextRect.anchoredPosition = Vector2.zero;
        btnTextRect.sizeDelta = Vector2.zero;

        TextMeshProUGUI btnText = btnTextObj.GetComponent<TextMeshProUGUI>();
        if (TMP_Settings.defaultFontAsset != null) btnText.font = TMP_Settings.defaultFontAsset;
        btnText.text = "NHẬN BẢN ĐỒ & KHỞI HÀNH";
        btnText.fontSize = 15f;
        btnText.fontStyle = FontStyles.Bold;
        btnText.alignment = TextAlignmentOptions.Center;
        btnText.color = Color.white;
    }

    private Image CreateWeaponButton(string name, string label, Vector2 anchorMin, Vector2 anchorMax, UnityEngine.Events.UnityAction onClick)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        obj.transform.SetParent(this.prologueModal.transform, false);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = Vector2.zero;

        Image img = obj.GetComponent<Image>();
        Button btn = obj.GetComponent<Button>();
        btn.onClick.AddListener(onClick);

        GameObject txtObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtObj.transform.SetParent(obj.transform, false);
        RectTransform txtRect = txtObj.GetComponent<RectTransform>();
        txtRect.anchorMin = Vector2.zero;
        txtRect.anchorMax = Vector2.one;
        txtRect.anchoredPosition = Vector2.zero;
        txtRect.sizeDelta = Vector2.zero;

        TextMeshProUGUI tmp = txtObj.GetComponent<TextMeshProUGUI>();
        if (TMP_Settings.defaultFontAsset != null) tmp.font = TMP_Settings.defaultFontAsset;
        tmp.text = label;
        tmp.fontSize = 13f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;

        return img;
    }

    private void SelectStartingWeapon(bool useBow)
    {
        InputManager.SetStartingWeapon(useBow);
        this.RefreshWeaponSelectionUI();
        if (AudioManagerr.Instance != null)
        {
            AudioManagerr.Instance.PlaySFX("ClickBtn", 0.9f);
        }
    }

    private void RefreshWeaponSelectionUI()
    {
        bool isBow = InputManager.StartWithBow;
        Color selectedColor = new Color(0.24f, 0.56f, 0.85f, 0.98f);
        Color normalColor = new Color(0.18f, 0.20f, 0.28f, 0.92f);

        if (this.swordBtnImg != null) this.swordBtnImg.color = !isBow ? selectedColor : normalColor;
        if (this.bowBtnImg != null) this.bowBtnImg.color = isBow ? selectedColor : normalColor;
        if (this.weaponHintText != null)
        {
            string weaponName = isBow ? "Cung Tên (Tầm xa)" : "Kiếm (Cận chiến)";
            this.weaponHintText.text = $"CHỌN VŨ KHÍ KHỞI ĐẦU: <color=#FFDD55>{weaponName}</color> (Đổi nhanh: 1 / 2 / R)";
        }
    }

    private void OnConfirmPrologue()
    {
        if (this.prologueModal != null)
        {
            this.prologueModal.SetActive(false);
        }

        if (AudioManagerr.Instance != null)
        {
            AudioManagerr.Instance.PlaySFX("ClickBtn", 1.0f);
        }
    }
}
