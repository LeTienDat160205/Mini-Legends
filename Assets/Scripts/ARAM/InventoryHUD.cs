using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class InventoryHUD : MonoBehaviour
{
    [SerializeField] private ShopManager shop;   // Để trống: tự tìm trong scene

    [Tooltip("Để trống: tự lấy các object con tên Item1, Item2, Item3, Item4")]
    [SerializeField] private RectTransform[] slots;

    [Header("Hiển thị")]
    [Tooltip("Thu nhỏ icon vào trong ô (pixel). 0 = icon phủ kín cả ô, viền của icon trở thành viền của ô")]
    [SerializeField, Min(0f)] private float iconInset = 0f;

    private class SlotView
    {
        public Image icon;
        public TMP_Text label;
        public KeyCode key;
        public Image overlay;
        public TMP_Text timer;
        public float readyAt, duration;

        public void BeginCooldown(float seconds)
        {
            duration = seconds;
            readyAt = Time.time + seconds;
            UpdateCooldown();
        }

        public void UpdateCooldown()
        {
            float left = readyAt - Time.time;
            if (left <= 0)
            {
                overlay.gameObject.SetActive(false);
                duration = 0;
                return;
            }
            overlay.gameObject.SetActive(true);
            overlay.fillAmount = left / duration;
            if (left > 1f) timer.SetText("{0}", Mathf.Ceil(left));
            else timer.SetText("{0:1}", left);
        }
    }

    // Báo cho script khác (ví dụ ShopManager) biết túi đồ vừa thay đổi
    public event System.Action Changed;

    private readonly List<SlotView> views = new List<SlotView>();
    private readonly List<ItemData> ownedOrder = new List<ItemData>();           // Thứ tự món theo ô
    private readonly Dictionary<ItemData, int> ownedTier = new Dictionary<ItemData, int>();   // Phẩm hiện có của từng món

    private void Awake()
    {
        FindSlotsIfMissing();
        foreach (RectTransform slot in slots)
            if (slot != null) views.Add(BuildSlotView(slot, views.Count));
        Refresh();
    }

    private void Start()
    {
        if (shop == null)
            shop = FindFirstObjectByType<ShopManager>(FindObjectsInactive.Include);

        if (shop != null)
            shop.ItemPurchased += OnItemPurchased;
        else
            Debug.LogWarning("[InventoryHUD] No ShopManager found in the scene.", this);
    }

    // Both mouse and keyboard use the same zero-based slot, item and upgrade tier.
    public event System.Action<int, ItemData, int> ActivationRequested;
    private int keyVersion = -1;

    private void Update()
    {
        bool refreshKeys = keyVersion != HotkeysSettings.KeyVersion;
        for (int i = 0; i < views.Count; i++)
        {
            var view = views[i];
            if (refreshKeys)
            {
                view.key = HotkeysSettings.ItemKey(i);
                view.label.text = view.key.ToString().Replace("Alpha", "");
            }
            if (view.duration > 0) view.UpdateCooldown();
            if (HotkeysSettings.Pressed(view.key)) Activate(i);
        }
        keyVersion = HotkeysSettings.KeyVersion;
    }

    private void Activate(int index)
    {
        var item = GetOwnedItem(index);
        if (!item || HotkeysSettings.IsMenuOpen || Time.timeScale <= 0 || Nexus.MatchEnded) return;
        var player = SpawnArea.SpawnedPlayer;
        if (!player || Time.time < views[index].readyAt) return;
        var tier = item.GetTier(ownedTier[item]);
        if (!player.TryGetComponent(out TeamMember member) || !member.TryActivate(tier)) return;
        views[index].BeginCooldown(tier.activeCooldown);
        ActivationRequested?.Invoke(index, item, ownedTier[item]);
    }

    public bool TryConsumeRevive(out float delay)
    {
        delay = 0;
        if (Nexus.MatchEnded) return false;
        for (int i = 0; i < ownedOrder.Count; i++)
        {
            var item = ownedOrder[i];
            var tier = item.GetTier(ownedTier[item]);
            if (!tier.canActive || tier.activeEffect != ItemActiveEffect.Revive ||
                Time.time < views[i].readyAt) continue;
            views[i].BeginCooldown(tier.activeCooldown);
            delay = tier.activeDuration;
            return true;
        }
        return false;
    }

    private void OnDestroy()
    {
        if (shop != null) shop.ItemPurchased -= OnItemPurchased;
    }

    // Phẩm hiện có của một món (-1 nếu chưa mua)
    public int GetOwnedTier(ItemData item)
    {
        return item != null && ownedTier.TryGetValue(item, out int tier) ? tier : -1;
    }

    // Còn ô trống hoặc đã sở hữu món này (để nâng cấp) thì mới mua được
    public bool HasRoomFor(ItemData item)
    {
        return ownedTier.ContainsKey(item) || ownedOrder.Count < views.Count;
    }

    // Số món đồ đang có
    public int OwnedCount => ownedOrder.Count;
    public void RestoreItem(ItemData item, int tier)
    {
        if (item == null || tier < 0 || tier >= item.TierCount || ownedOrder.Count >= views.Count) return;
        if (!ownedTier.ContainsKey(item)) ownedOrder.Add(item);
        ownedTier[item] = tier;
        Refresh();
        Changed?.Invoke();
    }

    public ItemData GetOwnedItem(int index)
    {
        return index >= 0 && index < ownedOrder.Count ? ownedOrder[index] : null;
    }

    public int GetOwnedItemTier(int index)
    {
        ItemData item = GetOwnedItem(index);
        return item != null ? GetOwnedTier(item) : -1;
    }

    // Icon của món thứ "index" theo thứ tự ô (null nếu ô đó trống). Scoreboard dùng để hiện trang bị.
    public Sprite GetOwnedIcon(int index)
    {
        if (index < 0 || index >= ownedOrder.Count) return null;
        ItemData item = ownedOrder[index];
        return item.GetTier(ownedTier[item]).icon;
    }

    private void OnItemPurchased(ItemData item, int boughtTier)
    {
        if (item == null) return;

        if (ownedTier.ContainsKey(item))
        {
            // Nâng cấp: giữ nguyên ô, chỉ đổi phẩm
            ownedTier[item] = boughtTier;
        }
        else if (ownedOrder.Count < views.Count)
        {
            ownedOrder.Add(item);
            ownedTier[item] = boughtTier;
        }
        else
        {
            Debug.LogWarning($"[InventoryHUD] Hết ô trống, không hiển thị được {item.DisplayName}.", this);
            return;
        }

        Refresh();
        Changed?.Invoke();
    }

    private void Refresh()
    {
        for (int i = 0; i < views.Count; i++)
        {
            SlotView view = views[i];
            if (i < ownedOrder.Count)
            {
                ItemData item = ownedOrder[i];
                int tier = ownedTier[item];
                Sprite sprite = item.GetTier(tier).icon;

                view.icon.sprite = sprite;
                view.icon.enabled = sprite != null;
            }
            else
            {
                view.icon.sprite = null;
                view.icon.enabled = false;
            }
        }
    }

    private void FindSlotsIfMissing()
    {
        if (slots != null && slots.Length > 0) return;

        List<RectTransform> found = new List<RectTransform>();
        for (int i = 1; i <= 4; i++)
        {
            Transform t = transform.Find("Item" + i);
            if (t == null)
            {
                foreach (Transform child in GetComponentsInChildren<Transform>(true))
                    if (child.name == "Item" + i) { t = child; break; }
            }
            if (t is RectTransform rect) found.Add(rect);
        }
        slots = found.ToArray();
    }

    // Tạo (hoặc tái sử dụng) object con chứa icon, để KHÔNG ghi đè khung ô gốc.
    private SlotView BuildSlotView(RectTransform slot, int index)
    {
        SlotView view = new SlotView();

        Transform iconTransform = slot.Find("ItemIcon");
        if (iconTransform != null) view.icon = iconTransform.GetComponent<Image>();
        if (view.icon == null)
        {
            GameObject go = new GameObject("ItemIcon", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(slot, false);
            RectTransform rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(iconInset, iconInset);
            rect.offsetMax = new Vector2(-iconInset, -iconInset);
            view.icon = go.GetComponent<Image>();
        }
        view.icon.raycastTarget = false;
        view.icon.preserveAspect = true;
        view.icon.color = Color.white;
        view.icon.enabled = false;

        var button = slot.GetComponent<Button>() ?? slot.gameObject.AddComponent<Button>();
        button.targetGraphic = slot.GetComponent<Image>() ?? slot.gameObject.AddComponent<Image>();
        button.targetGraphic.raycastTarget = true;
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(() => Activate(index));
        var overlay = new GameObject("Cooldown", typeof(Image)).GetComponent<Image>();
        overlay.transform.SetParent(slot, false);
        overlay.rectTransform.anchorMin = Vector2.zero;
        overlay.rectTransform.anchorMax = Vector2.one;
        overlay.rectTransform.offsetMin = overlay.rectTransform.offsetMax = Vector2.zero;
        overlay.sprite = Resources.GetBuiltinResource<Sprite>("UI/Skin/UISprite.psd");
        overlay.color = new Color(0, 0, 0, 0.78f);
        overlay.type = Image.Type.Filled;
        overlay.fillMethod = Image.FillMethod.Radial360;
        overlay.fillOrigin = (int)Image.Origin360.Top;
        overlay.raycastTarget = false;
        view.overlay = overlay;
        view.timer = new GameObject("Seconds", typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
        view.timer.transform.SetParent(overlay.transform, false);
        view.timer.rectTransform.sizeDelta = new Vector2(76, 44);
        view.timer.rectTransform.anchoredPosition = Vector2.down * 8;
        view.timer.fontSize = 29;
        view.timer.fontStyle = FontStyles.Bold;
        view.timer.alignment = TextAlignmentOptions.Center;
        view.timer.raycastTarget = false;
        overlay.gameObject.SetActive(false);
        var badge = new GameObject("ItemKey", typeof(RectTransform), typeof(Image));
        badge.transform.SetParent(slot, false);
        var background = badge.GetComponent<Image>();
        background.color = new Color(0, 0, 0, 0.65f);
        background.raycastTarget = false;
        var corner = background.rectTransform;
        corner.anchorMin = corner.anchorMax = corner.pivot = Vector2.up;
        corner.anchoredPosition = new Vector2(2, -2);
        corner.sizeDelta = new Vector2(22, 20);
        view.label = new GameObject("Key", typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
        view.label.transform.SetParent(corner, false);
        view.label.rectTransform.sizeDelta = corner.sizeDelta;
        view.label.alignment = TextAlignmentOptions.Center;
        view.label.fontSize = 17;
        view.label.raycastTarget = false;
        return view;
    }
}
