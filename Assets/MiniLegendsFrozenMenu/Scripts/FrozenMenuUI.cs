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
    [Header("Tutorial navigation")]
    [Tooltip("Exact scene name registered in Build Profiles > Scene List")]
    public string tutorialScene = "TutorialScene";
#if UNITY_EDITOR
    [Header("Drag TutorialScene here (Editor only)")]
    [SerializeField] private UnityEditor.SceneAsset tutorialSceneAsset;

    private void OnValidate()
    {
        if (tutorialSceneAsset == null) return;
        string path = UnityEditor.AssetDatabase.GetAssetPath(tutorialSceneAsset);
        if (!string.IsNullOrEmpty(path))
            tutorialScene = System.IO.Path.GetFileNameWithoutExtension(path);
    }
#endif
    public FrozenMenuData database;
    [Header("Champion portrait sprites")]
    [Tooltip("Drag sprites in the same order as Database > Champions. Each sprite is used for that character's PortraitSprite.")]
    [SerializeField] private List<Sprite> championPortraits = new List<Sprite>();

    [Header("Match history result font")]
    [Tooltip("Gán TMP Font Asset đậm kiểu serif (VD: Cinzel Bold, Trajan Bold). Để trống sẽ dùng phông mặc định.")]
    [SerializeField] private TMP_FontAsset resultFont;

    private Sprite GetChampionPortrait(int index, ChampionData champion)
    {
        if (index >= 0 && index < championPortraits.Count && championPortraits[index] != null)
            return championPortraits[index];
        return champion != null ? champion.portrait : null;
    }

    private int GetChampionIndex(FrozenMenuData.ChampionEntry hero)
    {
        return database != null && database.champions != null
            ? database.champions.IndexOf(hero) : -1;
    }
    [Header("Video background (optional)")]
    public VideoClip backgroundVideo;
    public Sprite fallbackBackground;
    public RenderTexture videoTarget;
    [Range(0f, 1f)] public float videoDarkening = .48f;
    [Header("Generated UI")]
    [SerializeField, HideInInspector] private RectTransform root;
    [SerializeField] private Sprite settingsIcon;
    [SerializeField, HideInInspector] private RawImage videoImage;
    [SerializeField, HideInInspector] private Image stillImage;
    [SerializeField, HideInInspector] private Image dimmer;
    [SerializeField, HideInInspector] private RectTransform content;
    [SerializeField, HideInInspector] private Button[] navigation = new Button[4];
    [SerializeField, HideInInspector] private Image[] navHighlights = new Image[4];
    [SerializeField, HideInInspector] private CanvasGroup[] panes = new CanvasGroup[4];
    private int tab;
    private GameObject menuSettingsPanel;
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


    [Serializable]
    public class PlayTabLayoutSettings
    {
        [Header("Icon")]
        public Sprite normalIcon;
        public Sprite hoverIcon;
        public bool showIconContainer = false;
        public bool showIconContainerOutline = false;
        public Color iconContainerColor = new Color(0.018f, 0.068f, 0.117f, 0.0f);
        public Vector2 iconContainerPosition = new Vector2(628f, 78f);
        public Vector2 iconContainerSize = new Vector2(240f, 175f);
        public Vector2 iconPosition = new Vector2(30f, 10f);
        public Vector2 iconSize = new Vector2(180f, 150f);
        public bool showModeCaption = false;
        public string modeCount = "3v3";
        public string modeName = "ARAM";
        public int modeCaptionFontSize = 27;

        [Header("Two mode cards — Page0 only")]
        public Sprite aramNormalIcon;
        public Sprite aramHoverIcon;
        public Sprite tutorialNormalIcon;
        public Sprite tutorialHoverIcon;
        public Vector2 cardIconSize = new Vector2(265f, 245f);
        public Vector2 leftCardOffset = Vector2.zero;
        public Vector2 rightCardOffset = Vector2.zero;
        [TextArea(2, 5)]
        public string aramHoverDescription =
            "3v3 ARAM • Một đường giao tranh\n1 người chơi và 5 AI. Phá hủy Nexus địch để giành chiến thắng.";
        [TextArea(2, 5)]
        public string tutorialHoverDescription =
            "Khám phá cách di chuyển, đánh thường và sử dụng kỹ năng Q/E\ntrước khi bước vào chiến trường ARAM.";
        [Range(1f, 15f)] public float hoverFadeSpeed = 7f;

        [Header("Decorations")]
        public bool showTopRule = true;
        public bool showTitleRule = true;

        [Header("Title and text")]
        public string title = "3V3 ARAM";
        public Vector2 titlePosition = new Vector2(350f, 332f);
        public Vector2 titleSize = new Vector2(795f, 105f);
        public string description = "Một đường giao tranh • 3 tướng mỗi đội\n1 người chơi cùng 5 AI trên cây cầu băng giá";
        public Vector2 descriptionPosition = new Vector2(305f, 475f);
        public Vector2 descriptionSize = new Vector2(885f, 94f);
        public string hint = "Chọn tướng, phối hợp đồng đội và phá hủy nhà chính đối phương.";
        public Vector2 hintPosition = new Vector2(295f, 575f);
        public Vector2 hintSize = new Vector2(905f, 54f);

        [Header("Buttons")]
        public Vector2 startButtonPosition = new Vector2(324f, 690f);
        public Vector2 tutorialButtonPosition = new Vector2(786f, 690f);
        public Vector2 buttonSize = new Vector2(384f, 112f);
    }

    [Header("Play tab layout (editable in Inspector)")]
    public PlayTabLayoutSettings playLayout = new PlayTabLayoutSettings();

    [Header("Page 1/2/3 emblem images (Inspector)")]
    [SerializeField] private Sprite championPageIcon;
    [SerializeField] private Sprite itemPageIcon;
    [SerializeField] private Sprite historyPageIcon;
    [SerializeField] private Vector2 pageIconPosition = new Vector2(1360f, 0f);
    [SerializeField] private Vector2 pageIconSize = new Vector2(86f, 86f);

    public enum RarityRank { Poor, Common, Uncommon, Rare, Epic, Legendary, Mythic }

    [Header("Equipment tier rarity (Inspector)")]
    [Tooltip("Index 0 = phẩm 0, index 1 = phẩm 1, ...")]
    [SerializeField]
    private RarityRank[] rarityByTier = {
        RarityRank.Common, RarityRank.Uncommon, RarityRank.Rare,
        RarityRank.Epic, RarityRank.Legendary, RarityRank.Mythic, RarityRank.Mythic
    };

    private static readonly string[] RarityFolders =
        { "poor", "common", "uncommon", "rare", "epic", "legendary", "mythic" };

    [Header("Page UI editing")]
    [Tooltip("Chỉ bật nếu bạn muốn tự gán biểu tượng trang trí cho Page 1, 2, 3. Mặc định tắt để không có icon lạc ở góc phải.")]
    [SerializeField] private bool showPageCornerIcons = false;

    [Header("Champion portrait border removal")]
    [Tooltip("Viền bạc nằm trong Sprite chân dung gốc. Bật để crop bốn cạnh, không thay đổi file Sprite.")]
    [SerializeField] private bool cropPortraitFrame = true;
    [Range(0f, .24f)][SerializeField] private float portraitCrop = .14f;

    private bool pagesBound;
    private bool page1Ready;
    private bool page2Ready;
    private bool page3Ready;
    private FrozenMenuData.ChampionEntry currentHero;

    private void Awake()
    {
        if (!Application.isEditor && !PlayerPrefs.HasKey("MiniLegends.FirstLaunch.v1"))
        {
            if (Application.CanStreamedLevelBeLoaded(tutorialScene))
            {
                ChampionData blade = null;
                if (database != null && database.champions != null)
                    foreach (FrozenMenuData.ChampionEntry entry in database.champions)
                        if (entry != null && entry.champion != null && entry.champion.playerPrefab != null &&
                            entry.champion.playerPrefab.GetComponent<BladeAssasin>() != null)
                        {
                            blade = entry.champion;
                            break;
                        }
                // TutorialScene's blue SpawnArea also has BladeAssasin as fallback.
                ChampSelectResult.SetPicked(blade, Team.Blue, 1);
                ChampSelectResult.BlueTeam = null;
                ChampSelectResult.RedTeam = null;
                PlayerPrefs.SetInt("MiniLegends.FirstLaunch.v1", 1);
                PlayerPrefs.Save();
                GameModeSession.StartFirstTutorial(tutorialScene);
                return;
            }
            Debug.LogError("TutorialScene is missing from the build Scene List.");
        }
        if (root == null) BuildUI();
        Bind();
        BindMenuSettings();
        EnsurePageEmblems();
        // Keep the editable Page0 saved in the scene when entering Play Mode.
        if (root.Find("MainContent/Page0/ARAMModeCard") == null)
            EnsurePlayExtras();
        BindPlayButtons();
        SetupVideo();
        BindEditablePages();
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
        EnsurePageEmblems();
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
        Transform tutorialButton = root.Find("MainContent/Page0/TutorialButton");
        if (tutorialButton != null)
        {
            Button b = tutorialButton.GetComponent<Button>();
            if (b != null) { b.onClick.RemoveAllListeners(); b.onClick.AddListener(OpenTutorial); }
        }
    }

    private void BindPlayButtons()
    {
        if (root == null) return;
        BindPlayButton("MainContent/Page0/ARAMModeCard/BeginButton", StartMatch);
        BindPlayButton("MainContent/Page0/TutorialModeCard/TutorialButton", OpenTutorial);

    }

    private void BindPlayButton(string path, UnityEngine.Events.UnityAction action)
    {
        Button button = root.Find(path)?.GetComponent<Button>();
        if (button == null) return;
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(action);
    }

    private void BindMenuSettings()
    {
        if (root == null) return;
        Transform panel = root.Find("SettingsPanel");
        Transform trigger = root.Find("SettingsButton");
        if (panel == null) return;
        menuSettingsPanel = panel.gameObject;
        if (trigger != null) trigger.gameObject.SetActive(false);
        Transform gear = root.Find("MenuGearButton");
        if (gear == null)
        {
            GameObject go = new GameObject("MenuGearButton", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(root, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
            rect.anchoredPosition = new Vector2(-45f, -45f);
            rect.sizeDelta = new Vector2(68f, 68f);
            Image image = go.GetComponent<Image>();
            image.sprite = settingsIcon != null ? settingsIcon : trigger?.GetComponent<Image>()?.sprite;
            image.color = Color.white;
            image.preserveAspect = true;
            go.GetComponent<Button>().targetGraphic = image;
            gear = go.transform;
        }
        gear.gameObject.SetActive(true);
        gear.SetAsLastSibling();
        Button open = gear.GetComponent<Button>();
        foreach (Slider slider in panel.GetComponentsInChildren<Slider>(true))
        {
            string key = slider.name == "MasterVolumeSlider" ? "MasterVolume" :
                slider.name == "MusicVolumeSlider" ? "MusicVolume" :
                slider.name == "SFXVolumeSlider" ? "SFXVolume" : null;
            if (key == null) continue;
            slider.SetValueWithoutNotify(PlayerPrefs.GetFloat(key, 1f));
            slider.onValueChanged.RemoveAllListeners();
            string setting = key;
            slider.onValueChanged.AddListener(value =>
            {
                PlayerPrefs.SetFloat(setting, value);
                if (setting == "MasterVolume") AudioListener.volume = value;
                if (setting == "MusicVolume")
                    foreach (AudioSource source in GetComponents<AudioSource>()) source.volume = value;
            });
        }
        AudioListener.volume = PlayerPrefs.GetFloat("MasterVolume", 1f);
        foreach (AudioSource source in GetComponents<AudioSource>())
            source.volume = PlayerPrefs.GetFloat("MusicVolume", 1f);
        if (open != null)
        {
            open.onClick.RemoveAllListeners();
            open.onClick.AddListener(() => menuSettingsPanel.SetActive(!menuSettingsPanel.activeSelf));
        }
        Button quit = panel.Find("ExitGameButton")?.GetComponent<Button>();
        if (quit != null)
        {
            quit.onClick.RemoveAllListeners();
            SettingsMenuActions actions = quit.GetComponent<SettingsMenuActions>();
            if (actions != null && quit.onClick.GetPersistentEventCount() == 0)
                quit.onClick.AddListener(actions.ExitGame);
            TextMeshProUGUI caption = quit.GetComponentInChildren<TextMeshProUGUI>(true);
            if (caption != null) caption.text = "THOÁT GAME";
        }
    }

    // Scene-independent layout: also used to rebuild only the existing Play tab.
    // All coordinates are relative to MainContent (1495 x 916 at 1920 x 1080).
    // PAGE0 ONLY: Two mode cards. Page1, Page2 and Page3 stay untouched.
    private void BuildPlay(Transform parent)
    {
        PlayTabLayoutSettings cfg = playLayout ?? new PlayTabLayoutSettings();
        Image frame = Panel(parent, 170f, 28f, 1155f, 852f, .83f);
        frame.gameObject.name = "PlayFrame";
        frame.color = new Color(.012f, .063f, .113f, .84f);

        if (cfg.showTopRule)
        {
            Image line = Rect("TopIceRule", parent, 225f, 48f, 1045f, 3f).gameObject.AddComponent<Image>();
            line.color = new Color(Ice.r, Ice.g, Ice.b, .55f);
            line.raycastTarget = false;
        }

        Image separator = Rect("ModeDivider", parent, 747f, 122f, 2f, 680f).gameObject.AddComponent<Image>();
        separator.color = new Color(Ice.r, Ice.g, Ice.b, .32f);
        separator.raycastTarget = false;

        Sprite aramNormal = cfg.aramNormalIcon != null ? cfg.aramNormalIcon : Resources.Load<Sprite>("FrozenModeARAMNormal");
        Sprite aramHover = cfg.aramHoverIcon != null ? cfg.aramHoverIcon : Resources.Load<Sprite>("FrozenModeARAMHover");
        Sprite tutorialNormal = cfg.tutorialNormalIcon != null ? cfg.tutorialNormalIcon : Resources.Load<Sprite>("FrozenModeTutorialNormal");
        Sprite tutorialHover = cfg.tutorialHoverIcon != null ? cfg.tutorialHoverIcon : Resources.Load<Sprite>("FrozenModeTutorialHover");

        BuildModeCard(parent, "ARAMModeCard", "ARAM 3V3", "BeginButton",
            205f + cfg.leftCardOffset.x, 100f + cfg.leftCardOffset.y,
            aramNormal, aramHover, cfg.aramHoverDescription, cfg.cardIconSize,
            cfg.hoverFadeSpeed, StartMatch);
        BuildModeCard(parent, "TutorialModeCard", "HƯỚNG DẪN", "TutorialButton",
            765f + cfg.rightCardOffset.x, 100f + cfg.rightCardOffset.y,
            tutorialNormal, tutorialHover, cfg.tutorialHoverDescription, cfg.cardIconSize,
            cfg.hoverFadeSpeed, OpenTutorial);

    }

    private void BuildModeCard(Transform parent, string cardName, string modeName,
        string buttonName, float x, float y, Sprite normalIcon, Sprite hoverIcon,
        string description, Vector2 iconSize, float fadeSpeed, Action onStart)
    {
        const float cardWidth = 525f;
        const float cardHeight = 716f;
        Image card = Panel(parent, x, y, cardWidth, cardHeight, .36f);
        card.gameObject.name = cardName;
        card.color = new Color(.01f, .045f, .086f, .33f);
        Transform cardRoot = card.transform;

        // Sprite is the only visible part of the icon; no extra square background.
        float iconW = Mathf.Clamp(iconSize.x, 70f, 385f);
        float iconH = Mathf.Clamp(iconSize.y, 70f, 315f);
        Image emblem = Icon(cardRoot, normalIcon != null ? normalIcon : hoverIcon,
            (cardWidth - iconW) * .5f, 25f, iconW, iconH);
        emblem.gameObject.name = "Emblem";
        emblem.color = Color.white;

        Label("ModeTitle", cardRoot, modeName, 46, Gold, 18f, 306f, 489f, 72f,
            TextAlignmentOptions.Center, FontStyles.Bold);

        Button begin = MakeButton(buttonName, cardRoot, "BẮT ĐẦU", 33,
            76f, 435f, 373f, 103f);
        begin.onClick.AddListener(() => onStart());

        // Show this below the Start button ONLY while that button is hovered.
        TextMeshProUGUI descriptionText = Label("HoverDescription", cardRoot,
            description, 23, White, 34f, 568f, 457f, 125f,
            TextAlignmentOptions.Center);
        CanvasGroup message = descriptionText.gameObject.AddComponent<CanvasGroup>();
        message.alpha = 0f;
        message.interactable = false;
        message.blocksRaycasts = false;

        FrozenModeCardHover hover = begin.gameObject.AddComponent<FrozenModeCardHover>();
        hover.Configure(emblem, normalIcon, hoverIcon, message, fadeSpeed);
    }

    // The scene may already contain an older version of Page0. Replace its
    // content at runtime WITHOUT touching any other page or the video background.
    private void EnsurePlayExtras()
    {
        if (root == null) root = transform.Find("FrozenCanvas") as RectTransform;
        Transform page = root != null ? root.Find("MainContent/Page0") : null;
        if (page == null) return;

        // Disable immediately to prevent an old button from intercepting input.
        for (int i = page.childCount - 1; i >= 0; i--)
        {
            GameObject old = page.GetChild(i).gameObject;
            old.SetActive(false);
            if (Application.isPlaying) Destroy(old);
            else DestroyImmediate(old);
        }
        BuildPlay(page);
    }

    // Optional: run from the component context menu in Edit Mode to save this
    // new layout directly into ModeMenu_Frozen.unity (no need to recreate scene).
    [ContextMenu("Apply Play Layout From Inspector")]
    public void ApplyPlayLayout()
    {
        EnsurePlayExtras();
#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
        }
#endif
    }

    private void OpenTutorial()
    {
        string target = tutorialScene != null ? tutorialScene.Trim() : "";
#if UNITY_EDITOR
        // Inspector drag & drop is editor-only; the scene name remains serialized for builds.
        if (tutorialSceneAsset != null)
        {
            string scenePath = UnityEditor.AssetDatabase.GetAssetPath(tutorialSceneAsset);
            if (!string.IsNullOrEmpty(scenePath))
                target = System.IO.Path.GetFileNameWithoutExtension(scenePath);
        }
#endif
        if (string.IsNullOrEmpty(target) || !Application.CanStreamedLevelBeLoaded(target))
        {
            Debug.LogError("FrozenMenu: Cannot load Tutorial scene '" + target +
                "'. Add the scene to File > Build Profiles > Scene List and enable its checkbox.", this);
            return;
        }
        if (!Application.CanStreamedLevelBeLoaded(championSelectScene))
        {
            Debug.LogError("FrozenMenu: Add scene '" + championSelectScene + "' to Build Profiles > Scene List.", this);
            return;
        }
        // Hướng dẫn: Menu -> chọn tướng (SelectionSceneAuto) -> TutorialScene
        GameModeSession.StartTutorial(championSelectScene, target);
    }

    private void ShowTab(int index)
    {
        tab = Mathf.Clamp(index, 0, 3);
        if (panes == null || panes.Length < 4) return;
        previewImage = null;
        previewFrames = null;
        for (int i = 0; i < panes.Length; i++)
            if (panes[i] != null) panes[i].gameObject.SetActive(i == tab);
        fadeIn = panes[tab];
        if (fadeIn != null) fadeIn.alpha = 0f;

        // Chỉ tạo trang nếu chưa có. Các object đã lưu trong Scene
        // không bị xóa khi đổi tab, nên có thể sửa RectTransform trong Inspector.
        if (tab == 1 && !page1Ready) { PopulateChampions(); page1Ready = true; BindChampionPage(); }
        else if (tab == 1 && page1Ready)
        {
            previewImage = panes[1].transform.Find("PreviewMask/PortraitSprite")?.GetComponent<Image>();
            if (currentHero != null) SetChampionAbility(currentHero, 3, -1);
        }
        if (tab == 2 && !page2Ready) { PopulateItems(); page2Ready = true; BindItemPage(); }
        if (tab == 3 && !page3Ready) { PopulateHistory(); page3Ready = true; }
        if (tab == 3 && page3Ready) RefreshMatchHistory();
    }

    private static void SafeDestroy(GameObject obj)
    {
        if (obj == null) return;
        if (Application.isPlaying) { obj.SetActive(false); Destroy(obj); }
        else DestroyImmediate(obj);
    }

    // Dùng 1 lần trong Edit Mode để tạo đầy đủ object Page1/2/3.
    // CẢNH BÁO: Lệnh này dựng lại cả ba trang, vì vậy các thay đổi
    // RectTransform đã chỉnh thủ công sau đó sẽ bị ghi đè nếu gọi lại.
    [ContextMenu("Build Editable Page1 Page2 Page3 (one time)")]
    public void BuildEditablePages()
    {
        if (Application.isPlaying)
        {
            Debug.LogWarning("Stop Play Mode before building editable pages.", this);
            return;
        }
        Bind();
        if (panes == null || panes.Length < 4 || panes[1] == null)
        {
            Debug.LogError("FrozenCanvas/MainContent/Page1..3 is missing.", this);
            return;
        }
        PopulateChampions();
        PopulateItems();
        PopulateHistory();
        page1Ready = page2Ready = page3Ready = true;
        EnsurePageEmblems();
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
        Debug.Log("FrozenMenu: Page1/2/3 built in Scene. Save with Ctrl+S.", this);
    }

    private void BindEditablePages()
    {
        if (panes == null || panes.Length < 4) return;
        page1Ready = panes[1] != null && panes[1].transform.Find("Heading") != null;
        page2Ready = panes[2] != null && panes[2].transform.Find("Heading") != null;
        page3Ready = panes[3] != null && panes[3].transform.Find("Heading") != null;
        if (page1Ready) BindChampionPage();
        if (page2Ready) BindItemPage();
        pagesBound = true;
    }

    // Persisted in the Scene under MainContent/Page1, Page2 and Page3.
    // Unlike dynamic list elements these icons remain present in the Hierarchy
    // when a tab is regenerated.
    private void EnsurePageEmblems()
    {
        if (root == null) root = transform.Find("FrozenCanvas") as RectTransform;
        if (root == null) return;
        if (content == null) content = root.Find("MainContent") as RectTransform;
        if (content == null) return;

        Sprite[] assigned = { championPageIcon, itemPageIcon, historyPageIcon };
        for (int i = 1; i <= 3; i++)
        {
            Transform page = content.Find("Page" + i);
            if (page == null) continue;
            Transform existing = page.Find("PageEmblem");
            if (!showPageCornerIcons)
            {
                if (existing != null)
                {
                    existing.gameObject.SetActive(false);
                    SafeDestroy(existing.gameObject);
                }
                continue;
            }
            RectTransform rt = existing as RectTransform;
            if (rt == null)
                rt = Rect("PageEmblem", page, pageIconPosition.x,
                    pageIconPosition.y, pageIconSize.x, pageIconSize.y);
            else
            {
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = new Vector2(pageIconPosition.x, -pageIconPosition.y);
                rt.sizeDelta = pageIconSize;
            }
            Image image = rt.GetComponent<Image>();
            if (image == null) image = rt.gameObject.AddComponent<Image>();
            Sprite fallback = null;
            if (i == 1 && database != null && database.champions != null)
            {
                foreach (var entry in database.champions)
                    if (entry != null && entry.champion != null && entry.champion.portrait != null)
                    { fallback = entry.champion.portrait; break; }
            }
            if (i == 2 && database != null && database.items != null)
            {
                foreach (ItemData item in database.items)
                    if (item != null && item.icon != null) { fallback = item.icon; break; }
            }
            if (i == 3) fallback = Resources.Load<Sprite>("FrozenHistoryEmblem");
            image.sprite = assigned[i - 1] != null ? assigned[i - 1] : fallback;
            image.enabled = image.sprite != null;
            image.preserveAspect = true;
            image.raycastTarget = false;
            rt.SetAsLastSibling();
        }
    }

    [ContextMenu("Create / Refresh Icons in Page1, Page2, Page3")]
    public void CreatePageEmblemsInEditor()
    {
        EnsurePageEmblems();
#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
        }
#endif
    }

    private RarityRank RarityForTier(int tierIndex)
    {
        if (rarityByTier == null || rarityByTier.Length == 0)
            return (RarityRank)Mathf.Clamp(tierIndex + 1, 0, RarityFolders.Length - 1);
        return rarityByTier[Mathf.Clamp(tierIndex, 0, rarityByTier.Length - 1)];
    }

    private static Sprite LoadRarityArt(RarityRank rarity, string part)
    {
        string category = RarityFolders[Mathf.Clamp((int)rarity, 0, RarityFolders.Length - 1)];
        string key = "FrozenRarity/" + category + "/rarity_" + category + "_" + part + "_square_128";
        Sprite sprite = Resources.Load<Sprite>(key);
        if (sprite != null) return sprite;
        Sprite[] sprites = Resources.LoadAll<Sprite>(key);
        return sprites != null && sprites.Length > 0 ? sprites[0] : null;
    }

    private void ApplyRarityVisual(Button button, RarityRank rarity, bool selected)
    {
        Image background = button.GetComponent<Image>();
        Sprite backgroundSprite = LoadRarityArt(rarity, "background");
        Sprite ringSprite = LoadRarityArt(rarity, "ring");
        Sprite glowSprite = LoadRarityArt(rarity, "glow");
        if (background != null)
        {
            background.sprite = backgroundSprite;
            background.type = Image.Type.Simple;
            background.color = backgroundSprite != null ? Color.white : new Color(.03f, .13f, .2f, .92f);
        }
        Outline outline = button.GetComponent<Outline>();
        if (outline != null) outline.enabled = false;

        // The reusable tier cell is an icon-only button. Its rarity sprites remain editable.
        Transform label = button.transform.Find("Text");
        if (label != null) label.gameObject.SetActive(false);

        Transform border = button.transform.Find("RarityBorder");
        if (border == null) border = Rect("RarityBorder", button.transform, 0, 0, 66, 58);
        RectTransform borderRect = border as RectTransform;
        if (borderRect != null) Stretch(borderRect);
        Image borderImage = border.GetComponent<Image>();
        if (borderImage == null) borderImage = border.gameObject.AddComponent<Image>();
        borderImage.sprite = ringSprite;
        borderImage.enabled = ringSprite != null;
        borderImage.type = Image.Type.Simple;
        borderImage.raycastTarget = false;
        borderImage.color = selected ? Color.white : new Color(.83f, .83f, .83f, 1f);
        border.SetAsLastSibling();

        Transform glow = button.transform.Find("RarityGlow");
        if (glow == null) glow = Rect("RarityGlow", button.transform, 0, 0, 66, 58);
        RectTransform glowRect = glow as RectTransform;
        if (glowRect != null) Stretch(glowRect);
        Image glowImage = glow.GetComponent<Image>();
        if (glowImage == null) glowImage = glow.gameObject.AddComponent<Image>();
        glowImage.sprite = glowSprite;
        glowImage.enabled = selected && glowSprite != null;
        glowImage.raycastTarget = false;
        glowImage.color = new Color(1f, 1f, 1f, .55f);
        glow.SetAsLastSibling();

        button.transition = Selectable.Transition.None;
    }

    private static void SetupSingleRowTierGrid(RectTransform tierBar, int tierCount)
    {
        const float width = 66f;
        const float space = 10f;
        const float pad = 5f;
        const float viewportWidth = 456f;
        GridLayoutGroup grid = tierBar.GetComponent<GridLayoutGroup>();
        if (grid != null)
        {
            grid.cellSize = new Vector2(width, 58f);
            grid.spacing = new Vector2(space, 0f);
            grid.padding = new RectOffset(5, 5, 7, 7);
            grid.startAxis = GridLayoutGroup.Axis.Horizontal;
            grid.constraint = GridLayoutGroup.Constraint.FixedRowCount;
            grid.constraintCount = 1;
        }
        // Six tiles: 6*66 + 5*10 + 2*5 = 456 exactly.
        tierBar.sizeDelta = new Vector2(Mathf.Max(viewportWidth,
            tierCount * width + Mathf.Max(0, tierCount - 1) * space + 2 * pad), 72f);
        tierBar.anchoredPosition = Vector2.zero;
    }

    private void ClearDynamic(int paneIndex)
    {
        Transform target = panes[paneIndex].transform;
        for (int i = target.childCount - 1; i >= 0; i--)
        {
            Transform child = target.GetChild(i);
            if (child.name == "PageEmblem") continue;
            SafeDestroy(child.gameObject);
        }
        Transform emblem = target.Find("PageEmblem");
        if (emblem != null) emblem.SetAsLastSibling();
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

            // Keep button selection frame; the SILVER border is baked into portrait Sprite,
            // and is removed separately by the cropped-image viewport below.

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
                CroppedPortrait("PortraitMask", b.transform, GetChampionPortrait(i, entry.champion), 9, 10, 72, 82);
            b.onClick.AddListener(() => ShowChampion(database.champions[id]));
        }

        // Keep preview and summary visually distinct from the skill selector.
        Panel(parent, 25, 225, 810, 480, .87f);
        previewImage = CroppedPortrait("PreviewMask", parent, null, 215, 251, 425, 425);
        previewImage.preserveAspect = true;
        Panel(parent, 861, 90, 597, 720, .92f);
        Panel(parent, 25, 729, 810, 159, .92f);
        ShowChampion(database.champions[0]);
    }

    private void ShowChampion(FrozenMenuData.ChampionEntry entry)
    {
        if (entry == null || entry.champion == null) return;
        currentHero = entry;
        Transform rootPane = panes[1].transform;
        Transform panel = rootPane.Find("ChampionDetails");
        if (panel == null)
        {
            panel = Rect("ChampionDetails", rootPane, 0, 0, 1495, 916);
            Label("Name", panel, "", 39,
                Gold, 889, 122, 540, 65, TextAlignmentOptions.Center, FontStyles.Bold);
            Label("OverviewHeading", panel, "GIỚI THIỆU", 19, Ice,
                895, 202, 526, 30, TextAlignmentOptions.Left, FontStyles.Bold);
            Label("Overview", panel, "", 22, White,
                895, 241, 526, 98, TextAlignmentOptions.TopLeft);
            Label("AbilityHeading", panel, "CHỌN ĐÒN ĐÁNH / KỸ NĂNG", 19, Ice,
                895, 345, 526, 30, TextAlignmentOptions.Left, FontStyles.Bold);
            Label("AbilityDetail", panel, "", 22, White,
                895, 586, 526, 186, TextAlignmentOptions.TopLeft);
            Label("StatsDetail", panel, "", 22, White,
                52, 758, 758, 112, TextAlignmentOptions.TopLeft);
            string[] skills = { "ĐÁNH THƯỜNG", "KỸ NĂNG E", "KỸ NĂNG Q" };
            for (int s = 0; s < skills.Length; s++)
                MakeButton("Skill" + s, panel, skills[s], 20, 895, 384 + s * 60, 526, 48);
            Label("DetailHeading", panel, "MÔ TẢ KỸ NĂNG", 19, Ice,
                895, 563, 526, 27, TextAlignmentOptions.Left, FontStyles.Bold);
        }

        TMP_Text name = panel.Find("Name")?.GetComponent<TMP_Text>();
        TMP_Text overview = panel.Find("Overview")?.GetComponent<TMP_Text>();
        if (name != null) name.text = entry.champion.displayName.ToUpperInvariant();
        if (overview != null) overview.text = string.IsNullOrWhiteSpace(entry.overview)
            ? "Thông tin tướng có thể chỉnh trong FrozenMenuDatabase." : entry.overview;
        BindSkillButtons();
        SetChampionAbility(entry, 3, -1);
    }

    private void BindChampionPage()
    {
        if (panes[1] == null || database == null || database.champions == null) return;
        if (previewImage == null)
            previewImage = panes[1].transform.Find("PreviewMask/PortraitSprite")?.GetComponent<Image>();
        for (int i = 0; i < database.champions.Count; i++)
        {
            int id = i;
            Button button = panes[1].transform.Find("Hero" + i)?.GetComponent<Button>();
            if (button == null) continue;
            FrozenMenuData.ChampionEntry entry = database.champions[i];
            Image portrait = button.transform.Find("PortraitMask/PortraitSprite")?.GetComponent<Image>();
            if (portrait != null)
            {
                portrait.sprite = entry != null ? GetChampionPortrait(i, entry.champion) : null;
                portrait.enabled = portrait.sprite != null;
            }
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => ShowChampion(database.champions[id]));
        }
        if (currentHero == null && database.champions.Count > 0)
            ShowChampion(database.champions[0]);
    }

    private void BindSkillButtons()
    {
        Transform details = panes[1].transform.Find("ChampionDetails");
        if (details == null) return;
        for (int s = 0; s < 3; s++)
        {
            int index = s;
            Button b = details.Find("Skill" + s)?.GetComponent<Button>();
            if (b == null) continue;
            b.onClick.RemoveAllListeners();
            b.onClick.AddListener(() => SetChampionAbility(currentHero, index, index));
        }
    }

    private void SetChampionAbility(FrozenMenuData.ChampionEntry hero, int type, int highlight)
    {
        if (hero == null || panes[1] == null) return;
        Transform panel = panes[1].transform.Find("ChampionDetails");
        if (panel == null) return;
        TMP_Text desc = panel.Find("AbilityDetail")?.GetComponent<TMP_Text>();
        TMP_Text stats = panel.Find("StatsDetail")?.GetComponent<TMP_Text>();
        if (desc != null && stats != null) ShowAbility(hero, type, desc, stats);
        Button[] bs = new Button[3];
        for (int i = 0; i < bs.Length; i++) bs[i] = panel.Find("Skill" + i)?.GetComponent<Button>();
        HighlightSelectedSkill(bs, highlight);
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
            bool hasFrames = previewFrames != null && previewFrames.Length > 0;
            int heroIndex = GetChampionIndex(hero);
            bool hasCustomPortrait = heroIndex >= 0 && heroIndex < championPortraits.Count && championPortraits[heroIndex] != null;
            if (hasCustomPortrait) previewFrames = null;
            previewImage.sprite = hasCustomPortrait ? championPortraits[heroIndex]
                : hasFrames ? previewFrames[0] : GetChampionPortrait(heroIndex, hero.champion);
            previewImage.enabled = previewImage.sprite != null;
            ApplyPortraitCrop(previewImage.rectTransform, hasCustomPortrait || !hasFrames);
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

        // Six rarity tiles on ONE line, no labels. More tiers can scroll horizontally.
        RectTransform tierViewport = Rect("TierViewport", parent, 978, 361, 456, 72);
        tierViewport.gameObject.AddComponent<RectMask2D>();
        ScrollRect tierScroll = tierViewport.gameObject.AddComponent<ScrollRect>();
        tierScroll.horizontal = true;
        tierScroll.vertical = false;
        tierScroll.movementType = ScrollRect.MovementType.Clamped;
        tierScroll.scrollSensitivity = 18f;
        RectTransform tierBar = Rect("TierBar", tierViewport, 0, 0, 456, 72);
        tierBar.anchorMin = new Vector2(0f, 1f);
        tierBar.anchorMax = new Vector2(0f, 1f);
        tierBar.pivot = new Vector2(0f, 1f);
        tierBar.anchoredPosition = Vector2.zero;
        tierBar.sizeDelta = new Vector2(456f, 72f);
        GridLayoutGroup tierGrid = tierBar.gameObject.AddComponent<GridLayoutGroup>();
        tierGrid.cellSize = new Vector2(66f, 58f);
        tierGrid.spacing = new Vector2(10f, 0f);
        tierGrid.padding = new RectOffset(5, 5, 7, 7);
        tierGrid.startCorner = GridLayoutGroup.Corner.UpperLeft;
        tierGrid.startAxis = GridLayoutGroup.Axis.Horizontal;
        tierGrid.constraint = GridLayoutGroup.Constraint.FixedRowCount;
        tierGrid.constraintCount = 1;
        tierGrid.childAlignment = TextAnchor.UpperLeft;
        tierScroll.viewport = tierViewport;
        tierScroll.content = tierBar;

        TextMeshProUGUI itemStats = Label("ItemStats", parent, "", 22, White,
            984, 471, 452, 236, TextAlignmentOptions.TopLeft);
        itemStats.enableAutoSizing = true;
        itemStats.fontSizeMin = 16f;
        itemStats.fontSizeMax = 22f;
        TextMeshProUGUI itemLore = Label("ItemLore", parent, "", 22, White,
            984, 720, 452, 155, TextAlignmentOptions.TopLeft);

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

    private void BindItemPage()
    {
        if (panes[2] == null || database == null || database.items == null) return;
        Transform parent = panes[2].transform;
        RectTransform tierBar = parent.Find("TierViewport/TierBar") as RectTransform;
        Image itemIcon = parent.Find("Icon")?.GetComponent<Image>();
        TMP_Text itemName = parent.Find("ItemName")?.GetComponent<TMP_Text>();
        TMP_Text itemStats = parent.Find("ItemStats")?.GetComponent<TMP_Text>();
        TMP_Text itemLore = parent.Find("ItemLore")?.GetComponent<TMP_Text>();
        Transform cells = parent.Find("ItemsScroll/Viewport/Items");
        if (tierBar == null || itemIcon == null || itemName == null || itemStats == null || itemLore == null || cells == null) return;
        ApplyExistingTierLayout(parent, tierBar);
        int cardIndex = 0;
        ItemData first = null;
        foreach (ItemData item in database.items)
        {
            if (item == null) continue;
            if (first == null) first = item;
            Button b = cells.Find("Item" + cardIndex)?.GetComponent<Button>();
            if (b != null)
            {
                ItemData captured = item;
                b.onClick.RemoveAllListeners();
                b.onClick.AddListener(() => SelectItem(captured, 0, tierBar, itemIcon, itemName, itemStats, itemLore));
            }
            cardIndex++;
        }
        if (first != null) SelectItem(first, 0, tierBar, itemIcon, itemName, itemStats, itemLore);
    }

    private void ApplyExistingTierLayout(Transform page, RectTransform tierBar)
    {
        // Upgrade already-saved editable Page2, no rebuild and no loss of custom item cards.
        RectTransform viewport = page.Find("TierViewport") as RectTransform;
        if (viewport != null)
        {
            viewport.sizeDelta = new Vector2(456f, 72f);
            ScrollRect scroll = viewport.GetComponent<ScrollRect>();
            if (scroll != null)
            {
                scroll.horizontal = true;
                scroll.vertical = false;
                scroll.viewport = viewport;
                scroll.content = tierBar;
            }
        }
        RectTransform stats = page.Find("ItemStats") as RectTransform;
        if (stats != null)
        {
            // Reserve the lower part of the details panel for the item description.
            stats.anchoredPosition = new Vector2(984f, -471f);
            stats.sizeDelta = new Vector2(452f, 236f);
            TMP_Text statsText = stats.GetComponent<TMP_Text>();
            if (statsText != null)
            {
                statsText.enableAutoSizing = true;
                statsText.fontSizeMin = 16f;
                statsText.fontSizeMax = 22f;
            }
        }
        RectTransform lore = page.Find("ItemLore") as RectTransform;
        if (lore != null)
        {
            lore.anchoredPosition = new Vector2(984f, -720f);
            lore.sizeDelta = new Vector2(452f, 155f);
        }
        SetupSingleRowTierGrid(tierBar, 6);
    }

    [ContextMenu("Apply 6 Rarity Tiles in One Row (Page2 only)")]
    public void ApplySixRarityTilesInEditor()
    {
        if (Application.isPlaying) return;
        if (root == null) root = transform.Find("FrozenCanvas") as RectTransform;
        Transform page = root != null ? root.Find("MainContent/Page2") : null;
        RectTransform tierBar = page != null ? page.Find("TierViewport/TierBar") as RectTransform : null;
        if (tierBar == null)
        {
            Debug.LogWarning("Page2 needs to be built first (Build Editable Pages one time).", this);
            return;
        }
        ApplyExistingTierLayout(page, tierBar);
        Bind();
        BindItemPage();
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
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

        // Reuse tier objects in the Scene: no Destroy(), no reordering of UI hierarchy.
        SetupSingleRowTierGrid(tierBar, item.TierCount);
        for (int i = 0; i < tierBar.childCount; i++)
        {
            Transform child = tierBar.GetChild(i);
            if (child.name.StartsWith("Tier")) child.gameObject.SetActive(false);
        }
        for (int i = 0; i < item.TierCount; i++)
        {
            int selected = i;
            Button button = tierBar.Find("Tier" + i)?.GetComponent<Button>();
            if (button == null)
                button = MakeButton("Tier" + i, tierBar, "", 17, 0, 0, 66, 58);
            button.gameObject.SetActive(true);
            ApplyRarityVisual(button, RarityForTier(i), i == tierIndex);
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => SelectItem(item, selected, tierBar, image, name, stats, lore));
        }
        ScrollRect scroll = tierBar.parent.GetComponent<ScrollRect>();
        if (scroll != null && item.TierCount <= 6) scroll.horizontalNormalizedPosition = 0f;
    }
    private static void AddStat(List<string> target, string key, float value) { if (Mathf.Abs(value) > .0001f) target.Add($"{key}: +{value:0.##}"); }

    // ------------------------------------------------------------------
    // Lịch sử đấu: mỗi trận thu gọn chỉ hiện dòng của người chơi,
    // nhấn vào để mở bảng chi tiết đủ 2 đội.
    // ------------------------------------------------------------------
    private readonly HashSet<int> expandedMatches = new HashSet<int>();
    private static Sprite circleSprite;

    // Bảng màu mới: nền xanh đen, vàng ấm làm điểm nhấn, màu đội giảm độ bão hòa.
    private static readonly Color HistBlueRow = new Color(.17f, .29f, .56f, .85f);
    private static readonly Color HistRedRow = new Color(.55f, .18f, .26f, .85f);
    private static readonly Color HistBlueAccent = new Color(.31f, .55f, 1f, 1f);   // #4F8CFF
    private static readonly Color HistRedAccent = new Color(.94f, .34f, .42f, 1f);  // #F0566A
    private static readonly Color HistSlot = new Color(.06f, .09f, .16f, .85f);
    private static readonly Color HistYou = new Color(.49f, .91f, .72f, 1f);        // mint #7EE8B8
    private static readonly Color HistGold = new Color(.91f, .76f, .42f, 1f);       // #E8C26A
    private static readonly Color HistHeader = new Color(.52f, .58f, .68f, 1f);     // #8593AB
    private static readonly Color HistStat = new Color(.78f, .81f, .87f, 1f);
    private static readonly Color HistModeText = new Color(.50f, .71f, .85f, 1f);   // #7FB4D8
    private static readonly Color HistCardBg = new Color(.047f, .075f, .133f, .92f);// #0C1322
    private static Sprite rowGradientSprite;

    // Màu viền + chữ kết quả
    private static readonly Color HistWinStart = new Color(.91f, .76f, .42f, 1f);   // vàng ấm
    private static readonly Color HistWinEnd = new Color(.72f, .57f, .29f, 1f);     // vàng đồng
    private static readonly Color HistLoseRed = new Color(.94f, .34f, .42f, 1f);  // đỏ
    private static readonly Color HistLoseGray = new Color(.52f, .57f, .67f, 1f); // xám xanh

    private static Sprite winBorderSprite, loseBorderSprite, cardFillSprite;

    // Cột (toạ độ x trong thẻ trận rộng 1330)
    private const float ColPortrait = 18f, ColName = 96f, ColLevel = 470f, ColKills = 585f,
        ColDeaths = 715f, ColGold = 850f, ColItems = 1000f;
    private const float HistRowH = 76f, HistRowGap = 6f, HistHeaderH = 34f, HistTopH = 38f;

    private void PopulateHistory()
    {
        ClearDynamic(3);
        Transform parent = panes[3].transform;
        Label("Heading", parent, "LỊCH SỬ ĐẤU", 52, Gold, 35, 0, 1280, 75, TextAlignmentOptions.Left, FontStyles.Bold);
        Panel(parent, 45, 90, 1390, 780, .9f);
        Rect("HistoryRows", parent, 0, 0, 1495, 916);
        RefreshMatchHistory();
    }

    private void RefreshMatchHistory() => RefreshMatchHistory(false);

    private void RefreshMatchHistory(bool keepScroll)
    {
        if (panes[3] == null) return;
        Transform rows = panes[3].transform.Find("HistoryRows");
        if (rows == null) return;
        RectTransform viewport = rows.Find("Viewport") as RectTransform;
        RectTransform content;
        if (viewport == null)
        {
            // Reuse the saved Page3, adding a scroll area once without rebuilding the scene.
            for (int i = rows.childCount - 1; i >= 0; i--)
                SafeDestroy(rows.GetChild(i).gameObject);
            viewport = Rect("Viewport", rows, 62, 105, 1355, 750);
            viewport.gameObject.AddComponent<RectMask2D>();
            content = Rect("Content", viewport, 0, 0, 1355, 750);
            content.anchorMin = content.anchorMax = content.pivot = new Vector2(0f, 1f);
            ScrollRect scroll = rows.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 35f;
            scroll.viewport = viewport;
            scroll.content = content;
        }
        else content = viewport.Find("Content") as RectTransform;
        if (content == null) return;
        float oldScrollY = content.anchoredPosition.y;
        for (int i = content.childCount - 1; i >= 0; i--)
            SafeDestroy(content.GetChild(i).gameObject);

        List<ARAMMatchHistory.MatchEntry> history = ARAMMatchHistory.Read();
        if (history.Count == 0)
        {
            Label("Empty", content, "Chưa có trận đấu nào được lưu.",
                29, White, 24, 25, 1290, 100);
            return;
        }

        const float gap = 14f;
        float y = 0f;
        for (int i = 0; i < history.Count; i++)
            y += BuildMatchCard(content, history[i], i, y) + gap;
        content.sizeDelta = new Vector2(1355f, Mathf.Max(750f, y));

        ScrollRect historyScroll = rows.GetComponent<ScrollRect>();
        if (keepScroll)
        {
            float maxY = Mathf.Max(0f, content.sizeDelta.y - viewport.rect.height);
            content.anchoredPosition = new Vector2(content.anchoredPosition.x, Mathf.Clamp(oldScrollY, 0f, maxY));
        }
        else if (historyScroll != null) historyScroll.verticalNormalizedPosition = 1f;
    }

    // Sprite bo góc 9-slice, gradient ngang được nướng sẵn vào texture.
    // ring = true: chỉ vẽ viền (rỗng giữa); ring = false: tô đặc (dùng làm nền thẻ).
    private static Sprite MakeRoundedSprite(Color left, Color right, bool ring)
    {
        const int w = 256, h = 64, radius = 14, thick = 3;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        Color32[] px = new Color32[w * h];
        Vector2 half = new Vector2(w * .5f, h * .5f);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Vector2 p = new Vector2(x + .5f, y + .5f) - half;
                Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - (half - new Vector2(radius, radius));
                float dist = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude
                           + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
                float a = Mathf.Clamp01(.5f - dist);
                if (ring) a *= Mathf.Clamp01(dist + thick + .5f);
                Color c = ring ? Color.Lerp(left, right, x / (float)(w - 1)) : Color.white;
                px[y * w + x] = new Color32((byte)(c.r * 255f), (byte)(c.g * 255f), (byte)(c.b * 255f), (byte)(a * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new UnityEngine.Rect(0, 0, w, h), new Vector2(.5f, .5f), 100f,
            0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
    }

    private static Sprite GetBorderSprite(bool victory)
    {
        if (victory)
        {
            if (winBorderSprite == null) winBorderSprite = MakeRoundedSprite(HistWinStart, HistWinEnd, true);
            return winBorderSprite;
        }
        if (loseBorderSprite == null) loseBorderSprite = MakeRoundedSprite(HistLoseRed, HistLoseGray, true);
        return loseBorderSprite;
    }

    // Gradient ngang: đặc ở trái, mờ dần sang phải (nhân với màu của Image).
    private static Sprite GetRowGradientSprite()
    {
        if (rowGradientSprite != null) return rowGradientSprite;
        const int w = 128, h = 4;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        Color32[] px = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = new Color32(255, 255, 255, (byte)(Mathf.Lerp(1f, .3f, x / (float)(w - 1)) * 255f));
        tex.SetPixels32(px);
        tex.Apply();
        rowGradientSprite = Sprite.Create(tex, new UnityEngine.Rect(0, 0, w, h), new Vector2(.5f, .5f), 100f);
        return rowGradientSprite;
    }

    private static Sprite GetCardFillSprite()
    {
        if (cardFillSprite == null) cardFillSprite = MakeRoundedSprite(Color.white, Color.white, false);
        return cardFillSprite;
    }

    // Viền bo góc phủ lên thẻ trận (không chặn click).
    // Thắng: vàng gold -> cam. Thua: đỏ -> xám.
    private void BuildMatchBorder(RectTransform card, bool victory, bool expanded)
    {
        Image border = Rect("Border", card, 0, 0, 1330, 10).gameObject.AddComponent<Image>();
        Stretch(border.rectTransform);
        border.sprite = GetBorderSprite(victory);
        border.type = Image.Type.Sliced;
        border.color = new Color(1f, 1f, 1f, expanded ? 1f : .9f);
        border.raycastTarget = false;
    }

    // Chữ kết quả: phông đậm, màu chạy theo viền, có viền tối.
    private TextMeshProUGUI BuildResultTitle(RectTransform card, bool victory, bool abandoned)
    {
        TextMeshProUGUI t = Label("ResultTitle", card, abandoned ? "RỜI TRẬN" : victory ? "CHIẾN THẮNG" : "THẤT BẠI",
            27, Color.white, 18, 3, 280, 36, TextAlignmentOptions.Left, FontStyles.Bold);
        t.overflowMode = TextOverflowModes.Overflow;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        if (resultFont != null) t.font = resultFont;

        Color a = abandoned ? HistLoseGray : victory ? HistWinStart : HistLoseRed;
        Color b = abandoned ? HistLoseGray : victory ? HistWinEnd : HistLoseGray;
        t.enableVertexGradient = true;
        t.colorGradient = new VertexGradient(a, b, a, b);   // trái -> phải giống viền

        t.outlineWidth = .22f;
        t.outlineColor = new Color32(40, 22, 6, 255);
        return t;
    }

    // Dựng một thẻ trận, trả về chiều cao của thẻ.
    private float BuildMatchCard(RectTransform content, ARAMMatchHistory.MatchEntry e, int index, float y)
    {
        bool hasDetail = e.champions != null && e.champions.Count > 0;
        bool expanded = hasDetail && expandedMatches.Contains(index);

        // Thứ tự: đội xanh (người chơi lên đầu) rồi đội đỏ.
        List<ARAMMatchHistory.ChampionEntry> blue = new List<ARAMMatchHistory.ChampionEntry>();
        List<ARAMMatchHistory.ChampionEntry> red = new List<ARAMMatchHistory.ChampionEntry>();
        ARAMMatchHistory.ChampionEntry me = null;
        if (hasDetail)
        {
            foreach (ARAMMatchHistory.ChampionEntry c in e.champions)
            {
                if (c == null) continue;
                if (c.localPlayer && me == null) me = c;
                if (c.team == "Blue") { if (c.localPlayer) blue.Insert(0, c); else blue.Add(c); }
                else red.Add(c);
            }
            if (me == null && blue.Count > 0) me = blue[0];
        }

        List<ARAMMatchHistory.ChampionEntry> shown = new List<ARAMMatchHistory.ChampionEntry>();
        if (expanded) { shown.AddRange(blue); shown.AddRange(red); }
        else if (me != null) shown.Add(me);

        float height = hasDetail
            ? HistTopH + HistHeaderH + shown.Count * (HistRowH + HistRowGap) + 8f
            : HistTopH + 60f;

        RectTransform card = Rect("Match_" + index, content, 0, y, 1330, height);
        Image bg = card.gameObject.AddComponent<Image>();
        bg.sprite = GetCardFillSprite();
        bg.type = Image.Type.Sliced;
        bg.color = HistCardBg;

        // Viền bo góc: thắng vàng -> cam, thua đỏ -> xám
        BuildMatchBorder(card, e.victory, expanded);

        // Dòng trên cùng: chữ kết quả (phông riêng) + chế độ, thời gian
        BuildResultTitle(card, e.victory, e.abandoned);
        string score = hasDetail ? $"   •   {e.blueScore} - {e.redScore}" : "";
        Label("Result", card,
            $"{e.mode}   •   {e.utcTime}   •   {e.durationSeconds / 60}p {e.durationSeconds % 60}s{score}",
            19, e.victory ? HistModeText : HistGold, 270, 8, 790, 30, TextAlignmentOptions.Left, FontStyles.Bold);

        if (!hasDetail)
        {
            Label("Legacy", card, e.champion, 20, White, 22, HistTopH + 8, 1260, 45);
            return height;
        }

        Label("Toggle", card, expanded ? "Thu gọn" : "Xem chi tiết", 17, HistHeader,
            1080, 8, 232, 28, TextAlignmentOptions.Right, FontStyles.Italic);

        // Hàng tiêu đề cột
        float hy = HistTopH;
        Label("H_Champ", card, "CHAMPION", 20, HistHeader, ColName - 10, hy, 300, HistHeaderH, TextAlignmentOptions.Left, FontStyles.Bold);
        Label("H_Level", card, "LEVEL", 20, HistHeader, ColLevel, hy, 110, HistHeaderH, TextAlignmentOptions.Center, FontStyles.Bold);
        Label("H_Kills", card, "KILLS", 20, HistHeader, ColKills, hy, 120, HistHeaderH, TextAlignmentOptions.Center, FontStyles.Bold);
        Label("H_Deaths", card, "DEATHS", 20, HistHeader, ColDeaths, hy, 130, HistHeaderH, TextAlignmentOptions.Center, FontStyles.Bold);
        Label("H_Gold", card, "GOLD", 20, HistHeader, ColGold, hy, 120, HistHeaderH, TextAlignmentOptions.Center, FontStyles.Bold);
        Label("H_Items", card, "ITEMS", 20, HistHeader, ColItems + 4, hy, 200, HistHeaderH, TextAlignmentOptions.Left, FontStyles.Bold);

        float rowY = HistTopH + HistHeaderH;
        for (int r = 0; r < shown.Count; r++)
        {
            BuildHistoryRow(card, shown[r], r, rowY);
            rowY += HistRowH + HistRowGap;
        }

        // Nhấn vào thẻ để mở / thu gọn chi tiết
        Button toggle = card.gameObject.AddComponent<Button>();
        toggle.targetGraphic = bg;
        ColorBlock cb = toggle.colors;
        cb.normalColor = Color.white; cb.highlightedColor = new Color(1.15f, 1.15f, 1.25f, 1f);
        cb.pressedColor = new Color(.85f, .9f, 1f, 1f); cb.selectedColor = Color.white; cb.fadeDuration = .1f;
        toggle.colors = cb;
        toggle.onClick.AddListener(() =>
        {
            if (!expandedMatches.Remove(index)) expandedMatches.Add(index);
            RefreshMatchHistory(true);
        });
        return height;
    }

    private void BuildHistoryRow(RectTransform card, ARAMMatchHistory.ChampionEntry c, int r, float y)
    {
        bool isBlue = c.team == "Blue";
        RectTransform row = Rect("Row_" + r, card, 10, y, 1310, HistRowH);
        Image rowBg = row.gameObject.AddComponent<Image>();
        rowBg.sprite = GetRowGradientSprite();
        rowBg.color = isBlue ? HistBlueRow : HistRedRow;
        rowBg.raycastTarget = false;

        // Vạch màu đội ở mép trái
        Image accent = Rect("Accent", row, 0, 6, 4, HistRowH - 12).gameObject.AddComponent<Image>();
        accent.color = isBlue ? HistBlueAccent : HistRedAccent; accent.raycastTarget = false;

        // Hàng của người chơi: viền mint
        if (c.localPlayer)
        {
            Outline you = row.gameObject.AddComponent<Outline>();
            you.effectColor = new Color(HistYou.r, HistYou.g, HistYou.b, .9f);
            you.effectDistance = new Vector2(1.5f, -1.5f);
        }

        // Ảnh tướng tròn có viền vàng
        Image ring = Rect("Ring", row, ColPortrait - 10, 6, 64, 64).gameObject.AddComponent<Image>();
        ring.sprite = GetCircleSprite(); ring.color = HistGold; ring.raycastTarget = false;
        Image mask = Rect("Mask", ring.transform, 4, 4, 56, 56).gameObject.AddComponent<Image>();
        mask.sprite = GetCircleSprite(); mask.raycastTarget = false;
        mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        Image portrait = Rect("Portrait", mask.transform, 0, 0, 56, 56).gameObject.AddComponent<Image>();
        Stretch(portrait.rectTransform);
        portrait.sprite = FindChampionPortrait(c.name);
        portrait.color = portrait.sprite != null ? Color.white : new Color(.2f, .25f, .35f, 1f);
        portrait.preserveAspect = false; portrait.raycastTarget = false;

        string name = c.localPlayer ? $"{c.name} (You)" : c.name;
        Label("Name", row, name, 24, c.localPlayer ? HistYou : White, ColName - 10, 0, 360, HistRowH,
            TextAlignmentOptions.Left, FontStyles.Bold);
        Label("Level", row, c.level.ToString(), 24, White, ColLevel - 10, 0, 110, HistRowH, TextAlignmentOptions.Center, FontStyles.Bold);
        Label("Kills", row, c.kills.ToString(), 26, White, ColKills - 10, 0, 120, HistRowH, TextAlignmentOptions.Center, FontStyles.Bold);
        Label("Deaths", row, c.deaths.ToString(), 26, HistStat, ColDeaths - 10, 0, 130, HistRowH, TextAlignmentOptions.Center, FontStyles.Bold);
        Label("Gold", row, c.gold.ToString(), 24, HistGold, ColGold - 10, 0, 120, HistRowH, TextAlignmentOptions.Center, FontStyles.Bold);

        // 4 ô trang bị
        const int slots = 4;
        const float slotSize = 58f, slotGap = 8f;
        for (int s = 0; s < slots; s++)
        {
            float sx = ColItems - 10 + s * (slotSize + slotGap);
            Image slot = Rect("Slot" + s, row, sx, (HistRowH - slotSize) * .5f, slotSize, slotSize).gameObject.AddComponent<Image>();
            slot.color = HistSlot; slot.raycastTarget = false;

            string itemName = c.items != null && s < c.items.Count ? c.items[s] : null;
            if (string.IsNullOrEmpty(itemName)) continue;

            Image tile = Rect("Tile", slot.transform, 3, 3, slotSize - 6, slotSize - 6).gameObject.AddComponent<Image>();
            tile.color = new Color(.10f, .14f, .24f, 1f); tile.raycastTarget = false;
            Outline o = tile.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(.36f, .42f, .59f, .9f); o.effectDistance = new Vector2(1.5f, -1.5f);

            Sprite icon = FindItemIcon(itemName);
            if (icon != null) Icon(tile.transform, icon, 5, 5, slotSize - 16, slotSize - 16);
            else
            {
                TextMeshProUGUI t = Label("ItemName", tile.transform, itemName, 11, White, 2, 2, slotSize - 10, slotSize - 10,
                    TextAlignmentOptions.Center);
                t.enableAutoSizing = true; t.fontSizeMin = 8f; t.fontSizeMax = 12f;
            }
        }
    }

    private Sprite FindChampionPortrait(string championName)
    {
        if (string.IsNullOrEmpty(championName) || database == null || database.champions == null) return null;
        string key = championName.Trim();
        for (int i = 0; i < database.champions.Count; i++)
        {
            FrozenMenuData.ChampionEntry entry = database.champions[i];
            if (entry == null || entry.champion == null) continue;
            if (string.Equals(entry.champion.displayName, key, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(entry.champion.name, key, StringComparison.OrdinalIgnoreCase))
                return GetChampionPortrait(i, entry.champion);
        }
        return null;
    }

    // Chuẩn hóa tên để so khớp: Unicode NFC, bỏ hậu tố "(...)", không phân biệt hoa thường.
    private static string NormItemName(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        s = s.Normalize(System.Text.NormalizationForm.FormC).Trim();
        int p = s.IndexOf('(');
        if (p > 0) s = s.Substring(0, p).Trim();
        return s.ToLowerInvariant();
    }

    // Đọc số phẩm từ tên lưu, ví dụ "Rìu (Phẩm 2)" -> 2. Không có -> -1.
    private static int ParseTierFromName(string s)
    {
        if (string.IsNullOrEmpty(s)) return -1;
        System.Text.RegularExpressions.Match m = System.Text.RegularExpressions.Regex.Match(
            s, @"(?:phẩm|phâm|tier)\s*(\d+)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        return m.Success && int.TryParse(m.Groups[1].Value, out int v) ? v : -1;
    }

    // Icon của phẩm: ưu tiên tier.icon, không có mới dùng icon gốc.
    private static Sprite ItemAnyIcon(ItemData item, int tierIndex)
    {
        if (item == null) return null;
        int count = item.TierCount;
        if (count > 0)
        {
            int t = Mathf.Clamp(tierIndex, 0, count - 1);
            Sprite s = item.GetTier(t).icon;
            if (s != null) return s;
            s = item.GetTier(0).icon;
            if (s != null) return s;
        }
        if (item.icon != null) return item.icon;
        for (int t = 0; t < count; t++)
        {
            Sprite s = item.GetTier(t).icon;
            if (s != null) return s;
        }
        return null;
    }

    private Sprite FindItemIcon(string itemName)
    {
        if (string.IsNullOrEmpty(itemName) || database == null || database.items == null) return null;
        string full = itemName.Normalize(System.Text.NormalizationForm.FormC).Trim();
        string key = NormItemName(itemName);
        int parsedTier = Mathf.Max(0, ParseTierFromName(itemName));

        // 1) Khớp chính xác tên theo phẩm -> icon đúng phẩm đó.
        foreach (ItemData item in database.items)
        {
            if (item == null) continue;
            for (int t = 0; t < item.TierCount; t++)
            {
                string tierName = item.GetDisplayName(t);
                if (!string.IsNullOrEmpty(tierName) &&
                    string.Equals(tierName.Normalize(System.Text.NormalizationForm.FormC).Trim(),
                        full, StringComparison.OrdinalIgnoreCase))
                {
                    Sprite s = ItemAnyIcon(item, t);
                    if (s != null) return s;
                }
            }
        }

        // 2) Khớp theo tên gốc, lấy icon theo số phẩm đọc được (mặc định phẩm 0).
        foreach (ItemData item in database.items)
        {
            if (item == null) continue;
            if (NormItemName(item.DisplayName) == key || NormItemName(item.name) == key)
            {
                Sprite s = ItemAnyIcon(item, parsedTier);
                if (s != null) return s;
            }
            for (int t = 0; t < item.TierCount; t++)
                if (NormItemName(item.GetDisplayName(t)) == key)
                {
                    Sprite s = ItemAnyIcon(item, t);
                    if (s != null) return s;
                }
        }

        // 3) Tên lưu chứa tên vật phẩm (hoặc ngược lại).
        foreach (ItemData item in database.items)
        {
            if (item == null) continue;
            string n = NormItemName(item.DisplayName);
            if (n.Length == 0) continue;
            if (key.Contains(n) || n.Contains(key))
            {
                Sprite s = ItemAnyIcon(item, parsedTier);
                if (s != null) return s;
            }
        }

        Debug.LogWarning("FrozenMenu: không tìm thấy icon cho vật phẩm '" + itemName + "'", this);
        return null;
    }

    // Sprite hình tròn tạo bằng code (dùng làm viền và mask cho ảnh tướng).
    private static Sprite GetCircleSprite()
    {
        if (circleSprite != null) return circleSprite;
        const int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        float radius = size * .5f - 1f;
        Vector2 center = new Vector2(size * .5f - .5f, size * .5f - .5f);
        Color32[] pixels = new Color32[size * size];
        for (int py = 0; py < size; py++)
            for (int px = 0; px < size; px++)
            {
                float d = Vector2.Distance(new Vector2(px, py), center);
                byte a = (byte)(Mathf.Clamp01(radius - d + .5f) * 255f);
                pixels[py * size + px] = new Color32(255, 255, 255, a);
            }
        tex.SetPixels32(pixels);
        tex.Apply();
        circleSprite = Sprite.Create(tex, new UnityEngine.Rect(0, 0, size, size), new Vector2(.5f, .5f), 100f);
        circleSprite.name = "HistoryCircle";
        return circleSprite;
    }

    private void StartMatch()
    {
        if (!Application.CanStreamedLevelBeLoaded(championSelectScene))
        {
            Debug.LogError("FrozenMenu: Add scene '" + championSelectScene + "' to Build Profiles > Scene List."); return;
        }
        // ARAM: Menu -> chọn tướng -> LoadingScene -> ARAM (luồng cũ)
        GameModeSession.StartAram(championSelectScene);
    }

    private Image CroppedPortrait(string name, Transform parent, Sprite sprite,
        float x, float y, float w, float h)
    {
        RectTransform mask = Rect(name, parent, x, y, w, h);
        mask.gameObject.AddComponent<RectMask2D>();
        Image img = Icon(mask, sprite, 0f, 0f, w, h);
        img.gameObject.name = "PortraitSprite";
        ApplyPortraitCrop(img.rectTransform, true);
        return img;
    }

    private void ApplyPortraitCrop(RectTransform img, bool shouldCrop)
    {
        if (img == null || img.parent == null) return;
        RectTransform parent = img.parent as RectTransform;
        float fraction = cropPortraitFrame && shouldCrop ? portraitCrop : 0f;
        float mult = 1f / Mathf.Max(.5f, 1f - 2f * fraction);
        float w = parent.rect.width;
        float h = parent.rect.height;
        if (w <= 0 || h <= 0) { w = parent.sizeDelta.x; h = parent.sizeDelta.y; }
        img.anchorMin = new Vector2(.5f, .5f);
        img.anchorMax = new Vector2(.5f, .5f);
        img.pivot = new Vector2(.5f, .5f);
        img.anchoredPosition = Vector2.zero;
        img.sizeDelta = new Vector2(w * mult, h * mult);
        Image image = img.GetComponent<Image>();
        if (image != null) image.preserveAspect = false;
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
        Outline o = a.gameObject.AddComponent<Outline>(); o.effectColor = new Color(.33f, .77f, 1f, .46f); o.effectDistance = new Vector2(2, -2);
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
        Label("Text", go.transform, label, size, White, 8, 3, w - 16, h - 6, TextAlignmentOptions.Center, FontStyles.Bold);
        return b;
    }
    private static Image Icon(Transform parent, Sprite sprite, float x, float y, float w, float h)
    {
        Image i = Rect("Icon", parent, x, y, w, h).gameObject.AddComponent<Image>();
        i.sprite = sprite; i.enabled = sprite != null; i.preserveAspect = true; i.raycastTarget = false; return i;
    }
}
