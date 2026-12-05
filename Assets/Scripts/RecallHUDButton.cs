
using UnityEngine;
using UnityEngine.EventSystems;

public class RecallHUDButton : MonoBehaviour, IPointerClickHandler
{
    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
            return;

        Debug.Log("DA CLICK VAO NUT SKILL B");

        if (HotkeysSettings.IsMenuOpen)
        {
            Debug.LogWarning("Dang mo Settings!");
            return;
        }

        GameObject player = SpawnArea.SpawnedPlayer;

        if (player == null)
        {
            Debug.LogWarning("Khong tim thay Player!");
            return;
        }

        // Huy lenh chuot phai di chuyen truoc khi bien ve
        PlayerMovement movement =
            player.GetComponent<PlayerMovement>();

        if (movement != null)
            movement.CancelClickMove();

        Teleport teleport = player.GetComponent<Teleport>();

        if (teleport == null)
            teleport = player.GetComponentInChildren<Teleport>();

        if (teleport != null)
        {
            teleport.TeleportToSpawn();
            Debug.Log("DA GOI LENH BIEN VE");
        }
        else
        {
            Debug.LogWarning("Khong tim thay Teleport!");
        }
    }
}
