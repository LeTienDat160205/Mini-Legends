using UnityEngine;

/// <summary>Sorts champions and structures together by their ground contact point.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer))]
public class WorldYSort : MonoBehaviour
{
    private SpriteRenderer spriteRenderer;
    private ARAMCombatStructure structure;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        structure = GetComponent<ARAMCombatStructure>();
    }

    private void LateUpdate()
    {
        if (spriteRenderer == null) return;

        // Structures are anchored at the bottom of their art. A champion uses
        // its solid feet collider, keeping the tall combat trigger out of sorting.
        float feetY = spriteRenderer.bounds.min.y;
        if (structure == null)
        {
            foreach (Collider2D collider in GetComponents<Collider2D>())
            {
                if (collider.enabled && !collider.isTrigger)
                {
                    feetY = collider.bounds.min.y;
                    break;
                }
            }
        }

        spriteRenderer.sortingLayerName = "Structure";
        spriteRenderer.sortingOrder = Mathf.RoundToInt(-feetY * 100f);
    }
}
