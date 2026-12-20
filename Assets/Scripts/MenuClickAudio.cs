using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(EventSystem))]
public sealed class MenuClickAudio : MonoBehaviour
{
    [SerializeField] private AudioClip click;
    private readonly List<RaycastResult> hits = new List<RaycastResult>();
    private AudioSource source;
    private EventSystem events;

    private void Awake()
    {
        events = GetComponent<EventSystem>();
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        AudioListener.volume = PlayerPrefs.GetFloat("MasterVolume", 1f);
    }

    private void Update()
    {
        // Check the topmost UI hit on press, including cards created at runtime.
        if (!click || EventSystem.current != events || !Input.GetMouseButtonDown(0)) return;

        var pointer = new PointerEventData(events) { position = Input.mousePosition };
        events.RaycastAll(pointer, hits);
        if (hits.Count == 0) return;

        var control = hits[0].gameObject.GetComponentInParent<Selectable>();
        if (control && control.isActiveAndEnabled && control.IsInteractable())
            source.PlayOneShot(click, PlayerPrefs.GetFloat("SFXVolume", 1f));
    }
}
