using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Bang thong tin tran dau: GIU Tab de mo, THA Tab de dong.
// Hien tat ca tuong cua ca 2 phe: avatar, ten, so mang ha guc, so lan bi ha guc, vang, trang bi.
// Gan vao mot object luon bat (vi du object trong "Scoreboard"). UI duoc tao bang code.
public class Scoreboard : MonoBehaviour
{
    [Header("Phim")]
    [SerializeField] private KeyCode holdKey = KeyCode.Tab;

    [Header("Avatar tuong (de trong = lay tu KillFeed)")]
    [SerializeField] private Sprite goblinScoutAvatar;
    [SerializeField] private Sprite bladeAssasinAvatar;
    [SerializeField] private Sprite footSoldierAvatar;

    [Header("Font (tuy chon, de trong = font mac dinh cua TextMeshPro)")]
    [SerializeField] private TMP_FontAsset font;

    [Header("Hien thi")]
    [SerializeField, Min(40f)] private float rowHeight = 84f;
    [SerializeField, Min(0f)] private float rowGap = 6f;
    [SerializeField, Min(0.05f)] private float refreshInterval = 0.25f;

    // Bo cuc (don vi pixel, tinh trong mot hang)
    private const int ItemSlots = 4;
    private const float PanelWidth = 1160f;
    private const float PanelPadding = 18f;
    private const float HeaderHeight = 56f;
    private const float AvatarX = 14f;
    private const float NameX = 100f;
    private const float NameWidth = 270f;

    // 4 cot so cach deu nhau 105px, moi cot rong 100px
    private const float ColumnWidth = 100f;
    private const float LevelWidth = ColumnWidth;
    private const float GoldWidth = ColumnWidth;
    private const float LevelCenterX = 425f;
    private const float KillsCenterX = 530f;
    private const float DeathsCenterX = 635f;
    private const float GoldCenterX = 740f;

    private const float ItemsX = 820f;
    private const float ItemSize = 62f;
    private const float ItemGap = 8f;

    private static readonly Color PanelColor = new Color(0.04f, 0.07f, 0.18f, 0.94f);
    private static readonly Color BlueRowColor = new Color(0.12f, 0.30f, 0.65f, 0.55f);
    private static readonly Color RedRowColor = new Color(0.65f, 0.15f, 0.18f, 0.55f);
    private static readonly Color SlotColor = new Color(0f, 0f, 0f, 0.45f);
    private static readonly Color GoldColor = new Color(1f, 0.85f, 0.3f);
    private static readonly Color LocalNameColor = new Color(0.55f, 1f, 0.55f);

    private class Stats
    {
        public int kills;
        public int deaths;
    }

    public void GetChampionScore(TeamMember member, out int kills, out int deaths)
    {
        if (member != null && stats.TryGetValue(member, out Stats value))
        {
            kills = value.kills;
            deaths = value.deaths;
        }
        else kills = deaths = 0;
    }

    private class Row
    {
        public RectTransform root;
        public Image background;
        public Image avatar;
        public TMP_Text nameText;
        public TMP_Text levelText;
        public TMP_Text killsText;
        public TMP_Text deathsText;
        public TMP_Text goldText;
        public Image[] itemIcons;
    }

    private readonly Dictionary<TeamMember, Stats> stats = new Dictionary<TeamMember, Stats>();
    private readonly List<TeamMember> champions = new List<TeamMember>();
    private readonly List<Row> rows = new List<Row>();

    private GameObject canvasObject;
    private RectTransform panelRect;
    private InventoryHUD inventory;
    private KillFeed killFeed;
    private bool visible;
    private float nextRefresh;

    private void Awake()
    {
        BuildUI();
        canvasObject.SetActive(false);
    }

    private void OnEnable()
    {
        TeamMember.Died += OnChampionDied;
    }

    private void OnDisable()
    {
        TeamMember.Died -= OnChampionDied;
    }

    private void OnDestroy()
    {
        if (canvasObject != null) Destroy(canvasObject);
    }

    private void Update()
    {
        bool hold = Input.GetKey(holdKey);
        if (hold != visible) SetVisible(hold);

        if (visible && Time.unscaledTime >= nextRefresh)
        {
            nextRefresh = Time.unscaledTime + refreshInterval;
            Refresh();
        }
    }

    private void SetVisible(bool value)
    {
        visible = value;
        canvasObject.SetActive(value);
        if (value)
        {
            nextRefresh = Time.unscaledTime + refreshInterval;
            Refresh();
        }
    }

    // ------------------------------------------------------------------
    // Dem ha guc / bi ha guc (luon chay, ke ca luc bang dang dong)
    // ------------------------------------------------------------------

    private void OnChampionDied(TeamMember victim, GameObject attacker)
    {
        if (victim == null || !IsChampion(victim)) return;

        GetStats(victim).deaths++;

        // Chi tinh ha guc khi nguoi ha cung la TUONG phe dich (giong cach tinh ti so)
        if (attacker == null) return;
        TeamMember killer = attacker.GetComponentInParent<TeamMember>();
        if (killer != null && killer != victim && IsChampion(killer) &&
            killer.team != victim.team && killer.team != Team.Neutral)
        {
            GetStats(killer).kills++;
        }
    }

    private Stats GetStats(TeamMember member)
    {
        if (!stats.TryGetValue(member, out Stats s))
        {
            s = new Stats();
            stats[member] = s;
        }
        return s;
    }

    private static bool IsChampion(TeamMember member)
    {
        return member != null &&
               (member.IsChampionUnit ||
                member.GetComponent<GoblinScout>() != null ||
                member.GetComponent<BladeAssasin>() != null ||
                member.GetComponent<FootSoldier>() != null);
    }

    // ------------------------------------------------------------------
    // Cap nhat noi dung bang
    // ------------------------------------------------------------------

    private void Refresh()
    {
        CollectChampions();
        int count = champions.Count;
        while (rows.Count < count) rows.Add(CreateRow());

        float rowWidth = PanelWidth - PanelPadding * 2f;
        float y = HeaderHeight + 4f;

        for (int i = 0; i < rows.Count; i++)
        {
            Row row = rows[i];
            bool active = i < count;
            row.root.gameObject.SetActive(active);
            if (!active) continue;

            row.root.anchoredPosition = new Vector2(PanelPadding, -y);
            row.root.sizeDelta = new Vector2(rowWidth, rowHeight);
            FillRow(row, champions[i]);
            y += rowHeight + rowGap;
        }

        panelRect.sizeDelta = new Vector2(PanelWidth, y + PanelPadding * 0.5f);
    }

    private void CollectChampions()
    {
        champions.Clear();
        foreach (TeamMember member in FindObjectsByType<TeamMember>(FindObjectsSortMode.None))
        {
            if (member == null || !IsChampion(member)) continue;
            if (member.team != Team.Blue && member.team != Team.Red) continue;
            champions.Add(member);
        }
        champions.Sort(CompareChampions);
    }

    // Blue truoc, Red sau; trong moi phe thi nguoi choi dung dau
    private static int CompareChampions(TeamMember a, TeamMember b)
    {
        if (a.team != b.team) return a.team == Team.Blue ? -1 : 1;

        bool aLocal = SpawnArea.SpawnedPlayer == a.gameObject;
        bool bLocal = SpawnArea.SpawnedPlayer == b.gameObject;
        if (aLocal != bLocal) return aLocal ? -1 : 1;

        return string.CompareOrdinal(a.name, b.name);
    }

    private void FillRow(Row row, TeamMember member)
    {
        bool isLocal = SpawnArea.SpawnedPlayer == member.gameObject;
        bool alive = member.CurrentHeart > 0f;

        row.background.color = member.team == Team.Blue ? BlueRowColor : RedRowColor;

        Sprite avatar = GetAvatar(member);
        row.avatar.sprite = avatar;
        row.avatar.enabled = avatar != null;
        row.avatar.color = alive ? Color.white : new Color(0.4f, 0.4f, 0.4f, 1f);   // Dang chet -> xam

        row.nameText.text = GetChampionName(member) + (isLocal ? " (You)" : "");
        row.nameText.color = isLocal ? LocalNameColor : Color.white;

        stats.TryGetValue(member, out Stats s);
        row.killsText.text = (s != null ? s.kills : 0).ToString();
        row.deathsText.text = (s != null ? s.deaths : 0).ToString();

        Level_Gold gold = member.GetComponent<Level_Gold>();
        row.levelText.text = gold != null ? gold.currentLevel.ToString() : "-";
        row.goldText.text = gold != null ? gold.CurrentGold.ToString() : "-";

        AIEquipment aiEquipment = member.GetComponent<AIEquipment>();
        for (int i = 0; i < ItemSlots; i++)
        {
            Sprite icon = isLocal ? GetLocalItemIcon(i) :
                aiEquipment != null ? aiEquipment.GetIcon(i) : null;
            row.itemIcons[i].sprite = icon;
            row.itemIcons[i].enabled = icon != null;
        }
    }

    private Sprite GetLocalItemIcon(int index)
    {
        if (inventory == null)
            inventory = FindFirstObjectByType<InventoryHUD>(FindObjectsInactive.Include);
        return inventory != null ? inventory.GetOwnedIcon(index) : null;
    }

    private Sprite GetAvatar(TeamMember member)
    {
        if (member.GetComponent<GoblinScout>() != null && goblinScoutAvatar != null) return goblinScoutAvatar;
        if (member.GetComponent<BladeAssasin>() != null && bladeAssasinAvatar != null) return bladeAssasinAvatar;
        if (member.GetComponent<FootSoldier>() != null && footSoldierAvatar != null) return footSoldierAvatar;

        // Chua gan avatar rieng thi dung avatar cua KillFeed
        if (killFeed == null) killFeed = FindFirstObjectByType<KillFeed>(FindObjectsInactive.Include);
        return killFeed != null ? killFeed.GetAvatar(member) : null;
    }

    private static string GetChampionName(TeamMember member)
    {
        if (member.GetComponent<GoblinScout>() != null) return "Goblin Scout";
        if (member.GetComponent<BladeAssasin>() != null) return "Blade Assasin";
        if (member.GetComponent<FootSoldier>() != null) return "Foot Soldier";
        return member.name.Replace("(Clone)", "").Trim();
    }

    // ------------------------------------------------------------------
    // Tao UI bang code
    // ------------------------------------------------------------------

    private void BuildUI()
    {
        canvasObject = new GameObject("ScoreboardCanvas", typeof(Canvas), typeof(CanvasScaler));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 60;   // Tren KillFeed (50), duoi man hinh ket thuc (100)

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject panelObject = new GameObject("Panel", typeof(RectTransform), typeof(Image));
        panelObject.transform.SetParent(canvasObject.transform, false);
        panelRect = (RectTransform)panelObject.transform;
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = new Vector2(PanelWidth, HeaderHeight + 40f);

        Image panelImage = panelObject.GetComponent<Image>();
        panelImage.color = PanelColor;
        panelImage.raycastTarget = false;

        BuildHeader();
    }

    private void BuildHeader()
    {
        GameObject headerObject = new GameObject("Header", typeof(RectTransform));
        headerObject.transform.SetParent(panelRect, false);
        RectTransform header = (RectTransform)headerObject.transform;
        header.anchorMin = new Vector2(0f, 1f);
        header.anchorMax = new Vector2(0f, 1f);
        header.pivot = new Vector2(0f, 1f);
        header.anchoredPosition = new Vector2(PanelPadding, -6f);
        header.sizeDelta = new Vector2(PanelWidth - PanelPadding * 2f, HeaderHeight - 6f);

        Color headerColor = new Color(0.75f, 0.85f, 1f);
        MakeText(header, "Champion", NameX, NameWidth, false, TextAlignmentOptions.MidlineLeft, 22f, headerColor).text = "CHAMPION";
        MakeText(header, "Level", LevelCenterX, LevelWidth, true, TextAlignmentOptions.Midline, 22f, headerColor).text = "LEVEL";
        MakeText(header, "Kills", KillsCenterX, ColumnWidth, true, TextAlignmentOptions.Midline, 22f, headerColor).text = "KILLS";
        MakeText(header, "Deaths", DeathsCenterX, ColumnWidth, true, TextAlignmentOptions.Midline, 22f, headerColor).text = "DEATHS";
        MakeText(header, "Gold", GoldCenterX, GoldWidth, true, TextAlignmentOptions.Midline, 22f, headerColor).text = "GOLD";
        MakeText(header, "Items", ItemsX, ItemSlots * (ItemSize + ItemGap), false, TextAlignmentOptions.MidlineLeft, 22f, headerColor).text = "ITEMS";
    }

    private Row CreateRow()
    {
        Row row = new Row();

        GameObject rowObject = new GameObject("Row", typeof(RectTransform), typeof(Image));
        rowObject.transform.SetParent(panelRect, false);
        row.root = (RectTransform)rowObject.transform;
        row.root.anchorMin = new Vector2(0f, 1f);
        row.root.anchorMax = new Vector2(0f, 1f);
        row.root.pivot = new Vector2(0f, 1f);

        row.background = rowObject.GetComponent<Image>();
        row.background.raycastTarget = false;

        row.avatar = MakeImage(row.root, "Avatar", AvatarX, rowHeight - 16f, false, Color.white);
        row.avatar.preserveAspect = true;

        row.nameText = MakeText(row.root, "Name", NameX, NameWidth, false, TextAlignmentOptions.MidlineLeft, 26f, Color.white);
        row.levelText = MakeText(row.root, "Level", LevelCenterX, LevelWidth, true, TextAlignmentOptions.Midline, 30f, new Color(0.8f, 0.9f, 1f));
        row.killsText = MakeText(row.root, "Kills", KillsCenterX, ColumnWidth, true, TextAlignmentOptions.Midline, 32f, Color.white);
        row.deathsText = MakeText(row.root, "Deaths", DeathsCenterX, ColumnWidth, true, TextAlignmentOptions.Midline, 32f, Color.white);
        row.goldText = MakeText(row.root, "Gold", GoldCenterX, GoldWidth, true, TextAlignmentOptions.Midline, 28f, GoldColor);

        row.itemIcons = new Image[ItemSlots];
        for (int i = 0; i < ItemSlots; i++)
        {
            float x = ItemsX + i * (ItemSize + ItemGap);
            Image slot = MakeImage(row.root, "Slot" + (i + 1), x, ItemSize, false, SlotColor);
            slot.rectTransform.sizeDelta = new Vector2(ItemSize, ItemSize);

            Image icon = MakeImage(slot.rectTransform, "Icon", 4f, ItemSize - 8f, false, Color.white);
            icon.preserveAspect = true;
            icon.enabled = false;
            row.itemIcons[i] = icon;
        }

        return row;
    }

    // Image dat theo kieu: neo tai canh trai, giua theo chieu doc cua cha
    private static Image MakeImage(RectTransform parent, string objectName, float x, float size, bool centerPivot, Color color)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);

        RectTransform rect = (RectTransform)go.transform;
        rect.anchorMin = new Vector2(0f, 0.5f);
        rect.anchorMax = new Vector2(0f, 0.5f);
        rect.pivot = new Vector2(centerPivot ? 0.5f : 0f, 0.5f);
        rect.anchoredPosition = new Vector2(x, 0f);
        rect.sizeDelta = new Vector2(size, size);

        Image image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private TextMeshProUGUI MakeText(RectTransform parent, string objectName, float x, float width,
        bool centerPivot, TextAlignmentOptions alignment, float fontSize, Color color)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);

        RectTransform rect = (RectTransform)go.transform;
        rect.anchorMin = new Vector2(0f, 0.5f);
        rect.anchorMax = new Vector2(0f, 0.5f);
        rect.pivot = new Vector2(centerPivot ? 0.5f : 0f, 0.5f);
        rect.anchoredPosition = new Vector2(x, 0f);
        rect.sizeDelta = new Vector2(width, 50f);

        TextMeshProUGUI text = go.GetComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = color;
        text.fontStyle = FontStyles.Bold;
        text.overflowMode = TextOverflowModes.Overflow;
        text.raycastTarget = false;
        return text;
    }
}
