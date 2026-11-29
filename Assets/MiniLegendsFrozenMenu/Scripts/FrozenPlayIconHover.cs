using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Switches the actual ARAM emblem when the Start button is hovered.</summary>
[DisallowMultipleComponent]
public class FrozenPlayIconHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private Image icon;
    [SerializeField] private Sprite normalSprite;
    [SerializeField] private Sprite hoverSprite;
    [SerializeField] private float glowSpeed = 3.5f;
    private bool hovered;

    public void Setup(Image image, Sprite normal, Sprite glow)
    {
        icon = image;
        normalSprite = normal;
        hoverSprite = glow;
        hovered = false;
        Apply();
    }

    public void OnPointerEnter(PointerEventData eventData) { hovered = true; Apply(); }
    public void OnPointerExit(PointerEventData eventData) { hovered = false; Apply(); }
    private void OnDisable() { hovered = false; Apply(); }
    private void Apply()
    {
        if (icon == null) return;
        icon.sprite = hovered && hoverSprite != null ? hoverSprite : normalSprite;
        icon.enabled = icon.sprite != null;
        icon.color = Color.white;
    }
    private void Update()
    {
        if (icon == null || !hovered) return;
        float v = 0.88f + 0.12f * Mathf.Sin(Time.unscaledTime * glowSpeed);
        icon.color = new Color(v, v, 1f, 1f);
    }
}
