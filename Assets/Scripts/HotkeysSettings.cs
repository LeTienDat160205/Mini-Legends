
using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class HotkeysSettings : MonoBehaviour
{
    [Header("Cac nut doi phim")]
    public Button qKeyButton;
    public Button eKeyButton;
    public Button pKeyButton;
    public Button bKeyButton;
    public const int ItemCount = 4;
    private const string MovementModeKey = "MovementMode";
    public static bool UseMouseMovement => PlayerPrefs.GetInt(MovementModeKey, 0) == 1;
    private Button wasdMovementButton;
    private Button mouseMovementButton;

    public static void ResetMovementMode()
    {
        PlayerPrefs.DeleteKey(MovementModeKey);
    }
    public static int KeyVersion { get; private set; }
    public static void ResetItemKeys()
    {
        for (int i = 1; i <= ItemCount; i++)
            PlayerPrefs.DeleteKey("Hotkey_Item" + i);
        KeyVersion++;
    }
    private readonly Button[] itemButtons = new Button[ItemCount];
    public static KeyCode ItemKey(int index) =>
        GetKey("Item" + (index + 1), KeyCode.Alpha1 + index);

    // Build two columns from the existing stone cards in all three settings panels.
    private void Awake()
    {
        if (!qKeyButton || qKeyButton.name != "KeyButton_Q") return;
        Transform page = qKeyButton.transform.parent;
        Button[] keys = { qKeyButton, eKeyButton, pKeyButton, bKeyButton };
        for (int i = 0; i < ItemCount; i++)
        {
            int slot = i;
            var card = (RectTransform)page.Find("KeyCard_" + i);
            var key = (RectTransform)keys[i].transform;
            var title = (RectTransform)page.GetChild(key.GetSiblingIndex() - 1);
            Resize(card, 306, 376);
            Resize(title, 362, 185);
            Resize(key, 550, 120);
            var text = key.GetComponentInChildren<TMP_Text>(true);
            Resize(text.rectTransform, 10, 104);
            text.enableAutoSizing = true;
            text.fontSizeMin = 12;
            text.fontSizeMax = 22;
            Instantiate(card, page).anchoredPosition += Vector2.right * 392;
            var label = Instantiate(title, page);
            Resize(label, 718, 200);
            label.GetComponent<TMP_Text>().text = "TRANG BỊ " + (i + 1);
            var button = Instantiate(keys[i], page);
            button.name = "KeyButton_Item" + (i + 1);
            ((RectTransform)button.transform).anchoredPosition += Vector2.right * 392;
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(() => StartChange("Item" + (slot + 1)));
            itemButtons[i] = button;
        }
        var reset = page.Find("ResetKeys");
        if (reset)
        {
            reset.GetComponentInChildren<TMP_Text>(true).text = "ĐẶT LẠI PHÍM";
            BuildMovementControls(page, reset.GetComponent<Button>());
        }
    }

    private void BuildMovementControls(Transform page, Button template)
    {
        if (template == null) return;

        var heading = Instantiate(template.GetComponentInChildren<TMP_Text>(true), page);
        heading.name = "MovementModeLabel";
        heading.text = "CÁCH DI CHUYỂN";
        heading.alignment = TextAlignmentOptions.MidlineLeft;
        heading.rectTransform.anchoredPosition = new Vector2(650, -531);
        heading.rectTransform.sizeDelta = new Vector2(424, 24);
        heading.raycastTarget = false;

        wasdMovementButton = CreateMovementButton(template, page, "MovementWASD", 650, 180, false);
        mouseMovementButton = CreateMovementButton(template, page, "MovementMouse", 840, 234, true);
        RefreshMovementButtons();
    }

    private Button CreateMovementButton(Button template, Transform page, string objectName,
        float x, float width, bool mouse)
    {
        var button = Instantiate(template, page);
        button.name = objectName;
        var rect = (RectTransform)button.transform;
        rect.anchoredPosition = new Vector2(x, -558);
        rect.sizeDelta = new Vector2(width, 49);
        var label = button.GetComponentInChildren<TMP_Text>(true);
        label.rectTransform.sizeDelta = new Vector2(width - 23, 44);
        label.enableAutoSizing = true;
        label.fontSizeMin = 12;
        label.fontSizeMax = 17;
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener(() =>
        {
            PlayerPrefs.SetInt(MovementModeKey, mouse ? 1 : 0);
            PlayerPrefs.Save();
            waiting = null;
            RefreshButtons();
        });
        return button;
    }

    private void RefreshMovementButtons()
    {
        bool mouse = UseMouseMovement;
        PaintMovementButton(wasdMovementButton, "WASD", !mouse);
        PaintMovementButton(mouseMovementButton, "CHUỘT PHẢI", mouse);
    }

    private static void PaintMovementButton(Button button, string caption, bool selected)
    {
        if (button == null) return;
        button.targetGraphic.color = selected
            ? new Color(0.14f, 0.39f, 0.43f, 1f)
            : new Color(0.0588f, 0.1608f, 0.2f, 1f);
        button.GetComponentInChildren<TMP_Text>(true).text = caption + (selected ? " (BẬT)" : "");
    }

    private static void Resize(RectTransform rect, float x, float width)
    {
        rect.anchoredPosition = new Vector2(x, rect.anchoredPosition.y);
        rect.sizeDelta = new Vector2(width, rect.sizeDelta.y);
    }

    private string waiting = null;
    private int clickFrame;

    public static bool IsMenuOpen { get; private set; }

    // Lay phim nguoi choi da luu
    public static KeyCode SkillQ => GetKey("Q", KeyCode.Q);
    public static KeyCode SkillE => GetKey("E", KeyCode.E);
    public static KeyCode Shop => GetKey("P", KeyCode.P);
    public static KeyCode Recall => GetKey("B", KeyCode.B);

    static KeyCode GetKey(string id, KeyCode defaultKey)
    {
        string saved = PlayerPrefs.GetString(
            "Hotkey_" + id,
            defaultKey.ToString()
        );

        if (Enum.TryParse(saved, out KeyCode key))
            return key;

        return defaultKey;
    }

    void OnEnable()
    {
        IsMenuOpen = true;

        if (qKeyButton != null)
            qKeyButton.onClick.AddListener(ChangeQ);

        if (eKeyButton != null)
            eKeyButton.onClick.AddListener(ChangeE);

        if (pKeyButton != null)
            pKeyButton.onClick.AddListener(ChangeP);

        if (bKeyButton != null)
            bKeyButton.onClick.AddListener(ChangeB);

        RefreshButtons();
    }

    void OnDisable()
    {
        IsMenuOpen = false;
        waiting = null;

        if (qKeyButton != null)
            qKeyButton.onClick.RemoveListener(ChangeQ);

        if (eKeyButton != null)
            eKeyButton.onClick.RemoveListener(ChangeE);

        if (pKeyButton != null)
            pKeyButton.onClick.RemoveListener(ChangeP);

        if (bKeyButton != null)
            bKeyButton.onClick.RemoveListener(ChangeB);
    }

    void ChangeQ() => StartChange("Q");
    void ChangeE() => StartChange("E");
    void ChangeP() => StartChange("P");
    void ChangeB() => StartChange("B");

    void StartChange(string id)
    {
        waiting = id;
        clickFrame = Time.frameCount;
        RefreshButtons();
    }

    void Update()
    {
        if (waiting == null)
            return;

        if (Time.frameCount <= clickFrame)
            return;

        // ESC: Huy doi phim
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            waiting = null;
            RefreshButtons();
            return;
        }

        // Nhan mot phim tu A den Z
        for (KeyCode key = KeyCode.A; key <= KeyCode.Z; key++)
        {
            if (Input.GetKeyDown(key))
            {
                SaveNewKey(key);
                return;
            }
        }

        // Nhan phim so 0 den 9
        for (KeyCode key = KeyCode.Alpha0;
             key <= KeyCode.Alpha9; key++)
        {
            if (Input.GetKeyDown(key))
            {
                SaveNewKey(key);
                return;
            }
        }
    }

    void SaveNewKey(KeyCode key)
    {
        // Khong cho dung WASD
        if (key == KeyCode.W || key == KeyCode.A ||
            key == KeyCode.S || key == KeyCode.D)
        {
            ShowMessage("KHONG DUNG WASD");
            return;
        }

        // Khong cho hai chuc nang trung phim
        bool duplicate =
            (waiting != "Q" && key == SkillQ) ||
            (waiting != "E" && key == SkillE) ||
            (waiting != "P" && key == Shop) ||
            (waiting != "B" && key == Recall);

        for (int i = 0; i < ItemCount; i++)
            duplicate |= waiting != "Item" + (i + 1) && key == ItemKey(i);
        if (duplicate)
        {
            ShowMessage("TRUNG PHIM");
            return;
        }

        PlayerPrefs.SetString(
            "Hotkey_" + waiting,
            key.ToString()
        );

        PlayerPrefs.Save();
        KeyVersion++;

        Debug.Log("Doi phim " + waiting + " thanh " + key);

        waiting = null;
        RefreshButtons();
    }

    void ShowMessage(string message)
    {
        Button button = GetWaitingButton();

        if (button == null)
            return;

        TMP_Text label =
            button.GetComponentInChildren<TMP_Text>(true);

        if (label != null)
            label.text = message;
    }

    Button GetWaitingButton()
    {
        for (int i = 0; i < ItemCount; i++)
            if (waiting == "Item" + (i + 1)) return itemButtons[i];
        switch (waiting)
        {
            case "Q": return qKeyButton;
            case "E": return eKeyButton;
            case "P": return pKeyButton;
            case "B": return bKeyButton;
        }

        return null;
    }

    void RefreshButtons()
    {
        RefreshMovementButtons();
        UpdateButton(qKeyButton, "Q", SkillQ);
        UpdateButton(eKeyButton, "E", SkillE);
        UpdateButton(pKeyButton, "P", Shop);
        UpdateButton(bKeyButton, "B", Recall);
        for (int i = 0; i < ItemCount; i++)
            UpdateButton(itemButtons[i], "Item" + (i + 1), ItemKey(i));
    }

    void UpdateButton(Button button, string id, KeyCode key)
    {
        if (button == null)
            return;

        TMP_Text label =
            button.GetComponentInChildren<TMP_Text>(true);

        if (label == null)
            return;

        label.text = waiting == id
            ? "NHAN PHIM..."
            : key.ToString().Replace("Alpha", "");
    }

    // Dung trong script gameplay
    public static bool Pressed(KeyCode key)
    {
        return !IsMenuOpen && Input.GetKeyDown(key);
    }

    public static bool Released(KeyCode key)
    {
        return !IsMenuOpen && Input.GetKeyUp(key);
    }
}
