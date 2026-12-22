using UnityEngine;

public class SpriteEffect : MonoBehaviour
{
    [SerializeField] private Sprite[] frames;
    [SerializeField] private float fps = 18f;

    private SpriteRenderer sr;
    private float timer;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        if (frames.Length > 0) sr.sprite = frames[0];
    }

    void Update()
    {
        timer += Time.deltaTime * fps;
        int i = (int)timer;
        if (i >= frames.Length) { Destroy(gameObject); return; }
        sr.sprite = frames[i];
    }
}