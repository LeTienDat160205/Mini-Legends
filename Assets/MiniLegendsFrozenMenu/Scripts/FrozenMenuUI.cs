using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

// This menu only displays existing ChampionData / ItemData. It does not run gameplay ShopManager.
[DisallowMultipleComponent]
public class FrozenMenuUI : MonoBehaviour
{
    [Header("Scene")]
    public string championSelectScene = "SelectionSceneAuto";
    public FrozenMenuData database;
    [Header("Video background (optional)")]
    public VideoClip backgroundVideo;
    public Sprite fallbackBackground;
    public RenderTexture videoTarget;
    [Range(0f, 1f)] public float videoDarkening = .48f;
    [Header("Generated UI")]
    [SerializeField, HideInInspector] private RectTransform root;
    [SerializeField, HideInInspector] private RawImage videoImage;
    [SerializeField, HideInInspector] private Image stillImage;
    [SerializeField, HideInInspector] private Image dimmer;
    [SerializeField, HideInInspector] private RectTransform content;
    [SerializeField, HideInInspector] private Button[] navigation = new Button[4];
    [SerializeField, HideInInspector] private Image[] navHighlights = new Image[4];
    [SerializeField, HideInInspector] private CanvasGroup[] panes = new CanvasGroup[4];
    private int tab;
    private readonly List<GameObject> generated = new List<GameObject>();
    private VideoPlayer videoPlayer;
    private CanvasGroup fadeIn;
    private float frameTimer;
    private Image previewImage;
    private Sprite[] previewFrames;
    private int previewFrame;

    private static readonly Color Ice = RGB("#64E4FF");
    private static readonly Color Gold = RGB("#D7C18C");
    private static readonly Color White = RGB("#E6F5FF");
    private static readonly Color Navy = RGB("#071628");
    private static Color RGB(string h) { ColorUtility.TryParseHtmlString(h, out Color c); return c; }

    private void Awake()
    {
        if (root == null) BuildUI();
        Bind();
        SetupVideo();
        ShowTab(0);
    }

    private void Update()
    {
        if (fadeIn != null && fadeIn.alpha < 1f)
            fadeIn.alpha = Mathf.MoveTowards(fadeIn.alpha, 1f, Time.unscaledDeltaTime * 4f);
        if (previewImage != null && previewFrames != null && previewFrames.Length > 0)
        {
            frameTimer += Time.unscaledDeltaTime;
            if (frameTimer >= .12f)
            {
                frameTimer = 0f;
                previewFrame = (previewFrame + 1) % previewFrames.Length;
                previewImage.sprite = previewFrames[previewFrame];
            }
        }
        for (int i = 0; i < navHighlights.Length; i++)
            if (navHighlights[i] != null)
                navHighlights[i].color = new Color(Ice.r, Ice.g, Ice.b,
                    i == tab ? .15f + .09f * Mathf.Sin(Time.unscaledTime * 2.5f) : 0f);
    }

    private void SetupVideo()
    {
        if (stillImage != null) { stillImage.sprite = fallbackBackground; stillImage.enabled = fallbackBackground != null; }
        if (dimmer != null) dimmer.color = new Color(.015f, .045f, .10f, videoDarkening);
        if (videoImage != null) videoImage.enabled = backgroundVideo != null && videoTarget != null;
        if (videoImage != null && videoImage.enabled)
        {
            videoImage.texture = videoTarget;
            videoPlayer = GetComponent<VideoPlayer>();
            if (videoPlayer == null) videoPlayer = gameObject.AddComponent<VideoPlayer>();
            videoPlayer.playOnAwake = false;
            videoPlayer.source = VideoSource.VideoClip;
            videoPlayer.clip = backgroundVideo;
            videoPlayer.isLooping = true;
            videoPlayer.audioOutputMode = VideoAudioOutputMode.None;
            videoPlayer.renderMode = VideoRenderMode.RenderTexture;
            videoPlayer.targetTexture = videoTarget;
            videoPlayer.Prepare();
            videoPlayer.prepareCompleted += OnVideoReady;
            if (videoPlayer.isPrepared) videoPlayer.Play();
        }
    }

    private void OnVideoReady(VideoPlayer player) { if (player != null && player.isPrepared) player.Play(); }
    private void OnDestroy() { if (videoPlayer != null) videoPlayer.prepareCompleted -= OnVideoReady; }

    // Build once in Editor, everything below is live Unity UI (not labels baked into a background).
    public void BuildUI()
    {
        if (transform.Find("FrozenCanvas") != null)
        {
            root = transform.Find("FrozenCanvas") as RectTransform;
            return;
        }
        GameObject canvasObject = new GameObject("FrozenCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);
        Canvas canvas = canvasObject.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scale = canvasObject.GetComponent<CanvasScaler>(); scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scale.referenceResolution = new Vector2(1920, 1080); scale.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight; scale.matchWidthOrHeight = .5f;
        root = canvasObject.GetComponent<RectTransform>(); Stretch(root);

        stillImage = Rect("StillBackdrop", root, 0, 0, 1920, 1080).gameObject.AddComponent<Image>();
        Stretch(stillImage.rectTransform); stillImage.raycastTarget = false; stillImage.preserveAspect = false;
        stillImage.sprite = fallbackBackground; stillImage.enabled = fallbackBackground != null;
        videoImage = Rect("VideoBackdrop", root, 0, 0, 1920, 1080).gameObject.AddComponent<RawImage>();
        Stretch(videoImage.rectTransform); videoImage.raycastTarget = false;
        videoImage.enabled = false;
        dimmer = Rect("ColdTintOverlay", root, 0, 0, 1920, 1080).gameObject.AddComponent<Image>();
        Stretch(dimmer.rectTransform); dimmer.raycastTarget = false;
        dimmer.color = new Color(.015f, .045f, .10f, videoDarkening);
        Image vignette = Rect("ReadableSideGradient", root, 0, 0, 330, 1080).gameObject.AddComponent<Image>();
        vignette.color = new Color(.012f, .04f, .09f, .93f); vignette.raycastTarget = false;
        Image bar = Rect("SideGoldBorder", root, 329, 0, 2, 1080).gameObject.AddComponent<Image>(); bar.color = Gold;
        Label("Logo", root, "MINI LEGENDS", 41, Gold, 22, 38, 285, 62, TextAlignmentOptions.Center, FontStyles.Bold);
        Label("Subtitle", root, "FROZEN ARAM", 22, Ice, 27, 100, 275, 32, TextAlignmentOptions.Center);
        Image logoRule = Rect("LogoRule", root, 44, 148, 236, 2).gameObject.AddComponent<Image>(); logoRule.color = Gold;

        string[] navTitles = { "CHƠI", "TƯỚNG", "TRANG BỊ", "LỊCH SỬ ĐẤU" };
        for (int i = 0; i < 4; i++)
        {
            int row = i;
            Button b = MakeButton("Nav_" + i, root, navTitles[i], 24, 42, 216 + i * 111, 242, 87);
            navigation[i] = b;
            navHighlights[i] = Rect("SelectedGlow", b.transform, 0, 0, 242, 87).gameObject.AddComponent<Image>();
            Stretch(navHighlights[i].rectTransform); navHighlights[i].raycastTarget = false; navHighlights[i].transform.SetAsFirstSibling();
            b.onClick.AddListener(() => ShowTab(row));
        }
        Label("Footer", root, "MINI LEGENDS  •  3V3 OFFLINE", 17, new Color(.70f, .82f, .92f), 15, 1018, 300, 35, TextAlignmentOptions.Center);

        content = Rect("MainContent", root, 365, 74, 1495, 916);
        for (int i = 0; i < 4; i++)
        {
            GameObject page = Rect("Page" + i, content, 0, 0, 1495, 916).gameObject;
            Stretch(page.GetComponent<RectTransform>());
            panes[i] = page.AddComponent<CanvasGroup>();
        }
        BuildPlay(panes[0].transform);
        // Other three pages populate when selected, using data from ScriptableObjects.
    }

    private void Bind()
    {
        if (root == null) root = transform.Find("FrozenCanvas") as RectTransform;
        if (root == null) return;
        Transform bg = root.Find("StillBackdrop"); if (bg != null) stillImage = bg.GetComponent<Image>();
        bg = root.Find("VideoBackdrop"); if (bg != null) videoImage = bg.GetComponent<RawImage>();
        bg = root.Find("ColdTintOverlay"); if (bg != null) dimmer = bg.GetComponent<Image>();
        content = root.Find("MainContent") as RectTransform;
        for (int i = 0; i < 4; i++)
        {
            Transform n = root.Find("Nav_" + i);
            navigation[i] = n != null ? n.GetComponent<Button>() : null;
            navHighlights[i] = n != null && n.Find("SelectedGlow") != null ? n.Find("SelectedGlow").GetComponent<Image>() : null;
            int index = i;
            if (navigation[i] != null)
            {
                navigation[i].onClick.RemoveAllListeners();
                navigation[i].onClick.AddListener(() => ShowTab(index));
            }
            Transform p = content != null ? content.Find("Page" + i) : null;
            panes[i] = p != null ? p.GetComponent<CanvasGroup>() : null;
        }
        Transform begin = root.Find("MainContent/Page0/BeginButton");
        if (begin != null)
        {
            Button b = begin.GetComponent<Button>();
            if (b != null) { b.onClick.RemoveAllListeners(); b.onClick.AddListener(StartMatch); }
        }
    }

    private void BuildPlay(Transform parent)
    {
        Panel(parent, 220, 185, 1070, 550, .78f);
        Label("PlayHeading", parent, "3V3 ARAM", 96, White, 298, 216, 920, 123, TextAlignmentOptions.Center, FontStyles.Bold);
        Label("PlayDesc", parent, "Một đường giao tranh  •  3 tướng mỗi đội  •  1 Player + 5 AI", 28, White, 250, 357, 1020, 70, TextAlignmentOptions.Center);
        Label("PlayHint", parent, "Băng giá phủ kín cây cầu. Chọn tướng và tiến vào trận chiến!", 26, Gold, 278, 446, 955, 52, TextAlignmentOptions.Center);
        Button begin = MakeButton("BeginButton", parent, "BẮT ĐẦU", 37, 492, 568, 508, 112);
        begin.onClick.AddListener(StartMatch);
    }

    private void ShowTab(int index)
    {
        tab = Mathf.Clamp(index, 0, 3);
        previewImage = null; previewFrames = null;
        for (int i = 0; i < panes.Length; i++) if (panes[i] != null) panes[i].gameObject.SetActive(i == tab);
        fadeIn = panes[tab]; if (fadeIn != null) fadeIn.alpha = 0f;
        if (tab == 1) PopulateChampions();
        if (tab == 2) PopulateItems();
        if (tab == 3) PopulateHistory();
    }

    private void ClearDynamic(int paneIndex)
    {
        Transform target = panes[paneIndex].transform;
        for (int i = target.childCount - 1; i >= 0; i--) Destroy(target.GetChild(i).gameObject);
    }

    // Champion screen layout fix: wide champion cards, uncluttered skills panel.
    // UI is rebuilt on selecting the TƯỚNG tab, without recreating the Scene.
    private void PopulateChampions()
    {
        ClearDynamic(1);
        Transform parent = panes[1].transform;
        Label("Heading", parent, "THÔNG TIN TƯỚNG", 52, Gold, 35, 0, 1300, 75,
            TextAlignmentOptions.Left, FontStyles.Bold);
        if (database == null || database.champions == null || database.champions.Count == 0)
        {
            Label("Empty", parent, "Chưa có ChampionData. Vào FrozenMenuDatabase để gán 3 tướng.",
                28, White, 60, 180, 1320, 80);
            return;
        }

        // Entire top row fits inside left column (25..835). Each portrait has its
        // own area so the character name never sits underneath the portrait.
        const float cardsLeft = 25f;
        const float cardsGap = 12f;
        const float cardsAreaWidth = 810f;
        int count = database.champions.Count;
        int columns = Mathf.Min(3, count);
        float cardWidth = (cardsAreaWidth - cardsGap * (columns - 1)) / columns;
        for (int i = 0; i < count; i++)
        {
            int id = i;
            FrozenMenuData.ChampionEntry entry = database.champions[id];
            string displayName = entry != null && entry.champion != null
                ? entry.champion.displayName : "Tướng " + (i + 1);
            int column = i % columns;
            int row = i / columns;
            Button b = MakeButton("Hero" + i, parent, displayName, 19,
                cardsLeft + column * (cardWidth + cardsGap), 100 + row * 115,
                cardWidth, 102);

            // MakeButton generates a centered text by default; shift only this
            // label to the right, leaving a dedicated 76px portrait region.
            Transform textNode = b.transform.Find("Text");
            if (textNode != null)
            {
                RectTransform textRect = textNode as RectTransform;
                textRect.anchoredPosition = new Vector2(87f, -9f);
                textRect.sizeDelta = new Vector2(cardWidth - 97f, 84f);
                TMP_Text label = textNode.GetComponent<TMP_Text>();
                if (label != null)
                {
                    label.alignment = TextAlignmentOptions.MidlineLeft;
                    label.enableAutoSizing = true;
                    label.fontSizeMin = 14f;
                    label.fontSizeMax = 19f;
                    label.textWrappingMode = TextWrappingModes.Normal;
                }
            }
            if (entry != null && entry.champion != null)
                Icon(b.transform, entry.champion.portrait, 9, 10, 72, 82);
            b.onClick.AddListener(() => ShowChampion(database.champions[id]));
        }

        // Keep preview and summary visually distinct from the skill selector.
        Panel(parent, 25, 225, 810, 480, .87f);
        previewImage = Icon(parent, null, 100, 251, 580, 425);
        previewImage.preserveAspect = true;
        Panel(parent, 861, 90, 597, 720, .92f);
        Panel(parent, 25, 729, 810, 159, .92f);
        ShowChampion(database.champions[0]);
    }

    private void ShowChampion(FrozenMenuData.ChampionEntry entry)
    {
        if (entry == null || entry.champion == null) return;
        Transform rootPane = panes[1].transform;
        ResetNamed(rootPane, "ChampionDetails");
        Transform panel = Rect("ChampionDetails", rootPane, 0, 0, 1495, 916);

        // Right-hand glass panel starts at x=861. All text is now aligned to a
        // common left edge (x=890), with clear gaps between sections.
        Label("Name", panel, entry.champion.displayName.ToUpperInvariant(), 39,
            Gold, 889, 122, 540, 65, TextAlignmentOptions.Center, FontStyles.Bold);
        Label("OverviewHeading", panel, "GIỚI THIỆU", 19, Ice,
            895, 202, 526, 30, TextAlignmentOptions.Left, FontStyles.Bold);
        Label("Overview", panel,
            string.IsNullOrWhiteSpace(entry.overview)
                ? "Thông tin tướng có thể chỉnh trong FrozenMenuDatabase."
                : entry.overview,
            22, White, 895, 241, 526, 98, TextAlignmentOptions.TopLeft);
        Label("AbilityHeading", panel, "CHỌN ĐÒN ĐÁNH / KỸ NĂNG", 19, Ice,
            895, 345, 526, 30, TextAlignmentOptions.Left, FontStyles.Bold);

        TextMeshProUGUI abilityDetail = Label("AbilityDetail", panel, "", 22,
            White, 895, 586, 526, 186, TextAlignmentOptions.TopLeft);
        TextMeshProUGUI notes = Label("StatsDetail", panel, "", 22,
            White, 52, 758, 758, 112, TextAlignmentOptions.TopLeft);

        // Remove IDLE from selectable abilities. Idle still plays by default
        // when a champion is selected, until the player clicks another skill.
        string[] skills = { "ĐÁNH THƯỜNG", "KỸ NĂNG E", "KỸ NĂNG Q" };
        Button[] skillButtons = new Button[skills.Length];
        for (int s = 0; s < skills.Length; s++)
        {
            int skillIndex = s;
            Button b = MakeButton("Skill" + s, panel, skills[s], 20,
                895, 384 + s * 60, 526, 48);
            skillButtons[s] = b;
            b.onClick.AddListener(() =>
            {
                ShowAbility(entry, skillIndex, abilityDetail, notes);
                HighlightSelectedSkill(skillButtons, skillIndex);
            });
        }
        Label("DetailHeading", panel, "MÔ TẢ KỸ NĂNG", 19, Ice,
            895, 563, 526, 27, TextAlignmentOptions.Left, FontStyles.Bold);
        ShowAbility(entry, 3, abilityDetail, notes);
        HighlightSelectedSkill(skillButtons, -1);
    }

    private static void HighlightSelectedSkill(Button[] buttons, int selectedIndex)
    {
        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i] == null) continue;
            Image bg = buttons[i].GetComponent<Image>();
            if (bg != null)
                bg.color = i == selectedIndex
                    ? new Color(.07f, .37f, .52f, .96f)
                    : new Color(.02f, .105f, .20f, .91f);
        }
    }

    private void ShowAbility(FrozenMenuData.ChampionEntry hero, int type, TMP_Text desc, TMP_Text stats)
    {
        previewFrames = type == 0 ? hero.attackFrames : type == 1 ? hero.eFrames : type == 2 ? hero.qFrames : hero.idleFrames;
        previewFrame = 0; frameTimer = 0f;
        if (previewImage != null)
        {
            previewImage.sprite = previewFrames != null && previewFrames.Length > 0 ? previewFrames[0] : hero.champion.portrait;
            previewImage.enabled = previewImage.sprite != null;
        }
        string body = type == 0 ? hero.basicAttack : type == 1 ? hero.skillE : type == 2 ? hero.skillQ : hero.overview;
        desc.text = string.IsNullOrWhiteSpace(body) ? "Chưa có mô tả kỹ năng." : body;
        stats.text = type == 0 ? $"Đánh thường  •  Hệ số: {hero.basicAttackMultiplier:0.##}x" :
            type == 1 ? $"Kỹ năng E  •  Hệ số: {hero.eMultiplier:0.##}x  •  Hồi chiêu: {hero.eCooldown:0.#}s" :
            type == 2 ? $"Kỹ năng Q  •  Hệ số: {hero.qMultiplier:0.##}x  •  Hồi chiêu: {hero.qCooldown:0.#}s" : "Chọn Đánh thường, Q hoặc E để xem trước animation";
    }

    // Item browser layout (1920x1080 reference resolution):
    // - 5 fixed columns, scrollable list, correctly anchored to the top-left.
    // - Tier selector uses 3 columns per row instead of a single overflowing row.
    // - Item title contains its name only (no gold next to it).
    private void PopulateItems()
    {
        ClearDynamic(2);
        Transform parent = panes[2].transform;
        Label("Heading", parent, "KHO TRANG BỊ", 52, Gold, 35, 0, 1300, 75,
            TextAlignmentOptions.Left, FontStyles.Bold);
        if (database == null || database.items == null || database.items.Count == 0)
        {
            Label("Empty", parent, "Chưa có ItemData. Vào FrozenMenuDatabase để gán trang bị.",
                28, White, 60, 190, 1320, 80);
            return;
        }

        // LEFT: 5 columns fit inside the viewport (5*150 + 4*14 = 806 <= 850).
        Panel(parent, 24, 94, 908, 635, .88f);
        RectTransform listRoot = Rect("ItemsScroll", parent, 38, 110, 880, 602);
        ScrollRect scroll = listRoot.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.scrollSensitivity = 30f;
        scroll.movementType = ScrollRect.MovementType.Clamped;

        RectTransform viewport = Rect("Viewport", listRoot, 0, 0, 880, 602);
        Stretch(viewport);
        viewport.gameObject.AddComponent<RectMask2D>();
        RectTransform cells = Rect("Items", viewport, 0, 0, 880, 602);
        cells.anchorMin = new Vector2(0f, 1f);
        cells.anchorMax = new Vector2(0f, 1f);
        cells.pivot = new Vector2(0f, 1f);
        cells.anchoredPosition = Vector2.zero;
        cells.sizeDelta = new Vector2(880f, 0f);

        GridLayoutGroup grid = cells.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(150f, 154f);
        grid.spacing = new Vector2(14f, 16f);
        grid.padding = new RectOffset(14, 14, 14, 14);
        grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
        grid.startAxis = GridLayoutGroup.Axis.Horizontal;
        grid.childAlignment = TextAnchor.UpperLeft;
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 5;
        ContentSizeFitter fit = cells.gameObject.AddComponent<ContentSizeFitter>();
        fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll.viewport = viewport;
        scroll.content = cells;

        // RIGHT: preview, item name, neatly wrapped rarity/tier selection, details.
        Panel(parent, 957, 94, 502, 794, .93f);
        Image itemIcon = Icon(parent, null, 1106, 111, 205, 177);
        TextMeshProUGUI itemName = Label("ItemName", parent, "", 30, Gold,
            981, 289, 450, 59, TextAlignmentOptions.Center, FontStyles.Bold);
        itemName.enableAutoSizing = true;
        itemName.fontSizeMin = 20f;
        itemName.fontSizeMax = 30f;

        // Tier viewport clips only inside its own panel, never outside the right side.
        RectTransform tierViewport = Rect("TierViewport", parent, 978, 361, 456, 135);
        tierViewport.gameObject.AddComponent<RectMask2D>();
        ScrollRect tierScroll = tierViewport.gameObject.AddComponent<ScrollRect>();
        tierScroll.horizontal = false;
        tierScroll.vertical = true;
        tierScroll.movementType = ScrollRect.MovementType.Clamped;
        tierScroll.scrollSensitivity = 20f;
        RectTransform tierBar = Rect("TierBar", tierViewport, 0, 0, 456, 135);
        tierBar.anchorMin = new Vector2(0f, 1f);
        tierBar.anchorMax = new Vector2(0f, 1f);
        tierBar.pivot = new Vector2(0f, 1f);
        tierBar.anchoredPosition = Vector2.zero;
        tierBar.sizeDelta = new Vector2(456f, 0f);
        GridLayoutGroup tierGrid = tierBar.gameObject.AddComponent<GridLayoutGroup>();
        tierGrid.cellSize = new Vector2(140f, 48f);
        tierGrid.spacing = new Vector2(9f, 8f);
        tierGrid.padding = new RectOffset(8, 8, 8, 8);
        tierGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        tierGrid.constraintCount = 3;
        tierGrid.childAlignment = TextAnchor.UpperLeft;
        ContentSizeFitter tierFit = tierBar.gameObject.AddComponent<ContentSizeFitter>();
        tierFit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        tierScroll.viewport = tierViewport;
        tierScroll.content = tierBar;

        TextMeshProUGUI itemStats = Label("ItemStats", parent, "", 22, White,
            984, 515, 452, 344, TextAlignmentOptions.TopLeft);
        TextMeshProUGUI itemLore = Label("ItemLore", parent, "", 22, White,
            42, 753, 858, 132, TextAlignmentOptions.TopLeft);

        ItemData firstValid = null;
        int cardIndex = 0;
        foreach (ItemData item in database.items)
        {
            if (item == null) continue;
            if (firstValid == null) firstValid = item;
            ItemData captured = item;
            Button button = MakeButton("Item" + cardIndex, cells, "", 18, 0, 0, 150, 154);
            Icon(button.transform, item.icon, 25, 8, 100, 96);
            TextMeshProUGUI label = Label("Label", button.transform, item.DisplayName,
                15, White, 7, 108, 136, 40, TextAlignmentOptions.Center);
            label.enableAutoSizing = true;
            label.fontSizeMin = 11;
            label.fontSizeMax = 15;
            button.onClick.AddListener(() => SelectItem(captured, 0, tierBar, itemIcon, itemName, itemStats, itemLore));
            cardIndex++;
        }
        if (firstValid != null)
            SelectItem(firstValid, 0, tierBar, itemIcon, itemName, itemStats, itemLore);
    }

    private void SelectItem(ItemData item, int tierIndex, RectTransform tierBar,
        Image image, TMP_Text name, TMP_Text stats, TMP_Text lore)
    {
        if (item == null) return;
        ItemTier tier = item.GetTier(tierIndex);
        image.sprite = tier.icon;
        image.enabled = tier.icon != null;
        name.text = item.GetDisplayName(tierIndex); // Do not append gold to item title.

        List<string> lines = new List<string>();
        AddStat(lines, "Sát thương", tier.attack);
        AddStat(lines, "Tốc đánh", tier.attackSpeed);
        AddStat(lines, "Tầm đánh", tier.attackRange);
        AddStat(lines, "Máu", tier.heart);
        AddStat(lines, "Giáp", tier.defend);
        AddStat(lines, "Tốc độ", tier.speed);
        AddStat(lines, "Giảm hồi chiêu", tier.cooldownReduction);
        if (tier.canActive)
            lines.Add($"Kích hoạt: {tier.activeEffect} (+{tier.activeValue:0.##})  |  {tier.activeDuration:0.#}s  |  CD {tier.activeCooldown:0.#}s\n{tier.activeDescription}");
        stats.text = lines.Count > 0 ? string.Join("\n", lines) : "Không có chỉ số cộng thêm.";
        lore.text = string.IsNullOrWhiteSpace(tier.description) ? "Chưa có mô tả." : tier.description;

        // Clear old tier controls before rebuilding; leaving them active until the
        // end of frame can cause both sets to overlap on repeated clicks.
        for (int i = tierBar.childCount - 1; i >= 0; i--)
        {
            GameObject old = tierBar.GetChild(i).gameObject;
            old.SetActive(false);
            Destroy(old);
        }
        for (int i = 0; i < item.TierCount; i++)
        {
            int selected = i;
            Button button = MakeButton("Tier" + i, tierBar, "PHẨM " + i,
                17, 0, 0, 140, 48);
            Image buttonImage = button.GetComponent<Image>();
            if (buttonImage != null)
                buttonImage.color = i == tierIndex
                    ? new Color(.11f, .46f, .62f, .95f)
                    : new Color(.02f, .09f, .16f, .92f);
            button.onClick.AddListener(() => SelectItem(item, selected, tierBar, image, name, stats, lore));
        }
        ScrollRect scroll = tierBar.parent.GetComponent<ScrollRect>();
        if (scroll != null) scroll.verticalNormalizedPosition = 1f;
    }
    private static void AddStat(List<string> target, string key, float value) { if (Mathf.Abs(value) > .0001f) target.Add($"{key}: +{value:0.##}"); }

    private void PopulateHistory()
    {
        ClearDynamic(3);
        Transform parent = panes[3].transform;
        Label("Heading", parent, "LỊCH SỬ ĐẤU", 52, Gold, 35, 0, 1280, 75, TextAlignmentOptions.Left, FontStyles.Bold);
        Panel(parent, 45, 90, 1390, 780, .9f);
        List<ARAMMatchHistory.MatchEntry> history = ARAMMatchHistory.Read();
        if (history.Count == 0)
        {
            Label("Empty", parent, "Chưa có trận đấu nào được lưu.\nHãy kết nối ARAMMatchHistory.Record(...) trong Nexus.cs.", 29, White, 85, 165, 1300, 135); return;
        }
        int cap = Mathf.Min(history.Count, 12);
        for (int i = 0; i < cap; i++)
        {
            var e = history[i];
            Panel(parent, 66, 126 + i * 58, 1339, 52, .85f);
            Label("Result", parent, (e.victory ? "CHIẾN THẮNG" : "THẤT BẠI") + "    •    " + e.champion + "    •    " + e.mode + "    •    " + e.utcTime +
                  "    •    " + (e.durationSeconds / 60) + "p " + (e.durationSeconds % 60) + "s", 22, e.victory ? Ice : Gold,
                  82, 127 + i * 58, 1290, 50);
        }
    }

    private void StartMatch()
    {
        if (!Application.CanStreamedLevelBeLoaded(championSelectScene))
        {
            Debug.LogError("FrozenMenu: Add scene '" + championSelectScene + "' to Build Profiles > Scene List."); return;
        }
        Time.timeScale = 1f;
        SceneManager.LoadScene(championSelectScene);
    }

    private static void ResetNamed(Transform parent, string name)
    {
        Transform t = parent.Find(name); if (t != null) UnityEngine.Object.Destroy(t.gameObject);
    }
    private static RectTransform Rect(string name, Transform parent, float x, float y, float w, float h)
    {
        GameObject go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false);
        RectTransform r = go.GetComponent<RectTransform>();
        // Fixed design coordinates, top-left anchored in the parent's local space.
        // CanvasScaler handles different screen resolutions.
        r.anchorMin = new Vector2(0f, 1f);
        r.anchorMax = new Vector2(0f, 1f);
        r.pivot = new Vector2(0f, 1f);
        r.anchoredPosition = new Vector2(x, -y);
        r.sizeDelta = new Vector2(w, h);
        return r;
    }
    private static void Stretch(RectTransform r)
    { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero; }
    private static Image Panel(Transform parent, float x, float y, float w, float h, float alpha)
    {
        Image a = Rect("GlassPanel", parent, x, y, w, h).gameObject.AddComponent<Image>();
        a.color = new Color(.018f, .072f, .13f, alpha); a.raycastTarget = false;
        Outline o = a.gameObject.AddComponent<Outline>(); o.effectColor = new Color(.33f, .77f, 1f, .46f); o.effectDistance = new Vector2(2,-2);
        return a;
    }
    private static TextMeshProUGUI Label(string name, Transform parent, string value, float size, Color color,
        float x, float y, float w, float h, TextAlignmentOptions alignment = TextAlignmentOptions.Left, FontStyles style = FontStyles.Normal)
    {
        TextMeshProUGUI t = Rect(name, parent, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
        t.text = value; t.fontSize = size; t.fontStyle = style; t.color = color; t.alignment = alignment;
        t.textWrappingMode = TextWrappingModes.Normal; t.raycastTarget = false;
        t.overflowMode = TextOverflowModes.Ellipsis;
        return t;
    }
    private static Button MakeButton(string name, Transform parent, string label, int size, float x, float y, float w, float h)
    {
        GameObject go = Rect(name, parent, x, y, w, h).gameObject;
        Image image = go.AddComponent<Image>(); image.color = new Color(.02f, .105f, .20f, .91f);
        Outline outline = go.AddComponent<Outline>(); outline.effectColor = Gold; outline.effectDistance = new Vector2(2, -2);
        Button b = go.AddComponent<Button>(); b.targetGraphic = image;
        ColorBlock cb = b.colors; cb.normalColor = Color.white; cb.highlightedColor = new Color(.6f, .95f, 1f); cb.pressedColor = Ice; cb.selectedColor = Color.white; cb.fadeDuration = .14f; b.colors = cb;
        Label("Text", go.transform, label, size, White, 8, 3, w-16, h-6, TextAlignmentOptions.Center, FontStyles.Bold);
        return b;
    }
    private static Image Icon(Transform parent, Sprite sprite, float x, float y, float w, float h)
    {
        Image i = Rect("Icon", parent, x, y, w, h).gameObject.AddComponent<Image>();
        i.sprite = sprite; i.enabled = sprite != null; i.preserveAspect = true; i.raycastTarget = false; return i;
    }
}
