using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Per-mode start button: swap icon and reveal description beneath the button.</summary>
[DisallowMultipleComponent]
public sealed class FrozenModeCardHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private Image emblem;
    [SerializeField] private Sprite normalSprite;
    [SerializeField] private Sprite hoverSprite;
    [SerializeField] private CanvasGroup hoverDescription;
    [SerializeField, Range(1f, 15f)] private float fadeSpeed = 7f;
    private bool hovered;

    public void Configure(Image image, Sprite normal, Sprite highlighted,
        CanvasGroup description, float speed)
    {
        emblem = image;
        normalSprite = normal;
        hoverSprite = highlighted;
        hoverDescription = description;
        fadeSpeed = Mathf.Clamp(speed, 1f, 15f);
        hovered = false;
        ApplyIcon();
        if (hoverDescription != null)
        {
            hoverDescription.alpha = 0f;
            hoverDescription.blocksRaycasts = false;
            hoverDescription.interactable = false;
        }
    }

    public void OnPointerEnter(PointerEventData _) { hovered = true; ApplyIcon(); }
    public void OnPointerExit(PointerEventData _) { hovered = false; ApplyIcon(); }
    private void OnDisable() { hovered = false; ApplyIcon(); if (hoverDescription != null) hoverDescription.alpha = 0f; }

    private void Update()
    {
        if (hoverDescription == null) return;
        hoverDescription.alpha = Mathf.MoveTowards(hoverDescription.alpha,
            hovered ? 1f : 0f, fadeSpeed * Time.unscaledDeltaTime);
    }

    private void ApplyIcon()
    {
        if (emblem == null) return;
        Sprite chosen = hovered && hoverSprite != null ? hoverSprite : normalSprite;
        if (chosen == null) chosen = hoverSprite;
        emblem.sprite = chosen;
        emblem.enabled = chosen != null;
        emblem.preserveAspect = true;
        emblem.color = Color.white;
    }
}
