using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
public class MenuSnow : MonoBehaviour
{
    [Range(1, 100)] public int flakeCount = 40;
    public Vector2 flakeSize = new Vector2(5f, 12f);
    public Vector2 fallSpeed = new Vector2(25f, 55f);
    public float sidewaysDrift = 12f;
    public Color snowColor = new Color32(75, 155, 210, 130);

    private RectTransform area;
    private RectTransform[] flakes;
    private float[] speeds;
    private float[] phases;
    private Sprite snowSprite;
    private Texture2D snowTexture;
    private float elapsed;

    void Start()
    {
        area = GetComponent<RectTransform>();
        Canvas.ForceUpdateCanvases();
        CreateSprite();

        int count = Mathf.Max(1, flakeCount);
        flakes = new RectTransform[count];
        speeds = new float[count];
        phases = new float[count];

        for (int i = 0; i < count; i++)
        {
            GameObject flake = new GameObject("Snowflake", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            flake.transform.SetParent(area, false);
            RectTransform rt = flake.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            float size = Random.Range(flakeSize.x, flakeSize.y);
            rt.sizeDelta = Vector2.one * size;
            rt.anchoredPosition = new Vector2(Random.Range(-area.rect.width / 2f, area.rect.width / 2f), Random.Range(-area.rect.height / 2f, area.rect.height / 2f));

            Image img = flake.GetComponent<Image>();
            img.sprite = snowSprite;
            Color tint = snowColor;
            tint.a *= Random.Range(0.55f, 1f);
            img.color = tint;
            img.raycastTarget = false;

            flakes[i] = rt;
            speeds[i] = Random.Range(fallSpeed.x, fallSpeed.y);
            phases[i] = Random.Range(0f, Mathf.PI * 2f);
        }
    }

    void Update()
    {
        if (flakes == null) return;
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        elapsed += dt;
        float halfWidth = area.rect.width / 2f;
        float halfHeight = area.rect.height / 2f;
        if (halfWidth <= 0f || halfHeight <= 0f) return;

        for (int i = 0; i < flakes.Length; i++)
        {
            Vector2 pos = flakes[i].anchoredPosition;
            pos.x += (sidewaysDrift * 0.35f + Mathf.Sin(elapsed * 0.7f + phases[i]) * sidewaysDrift) * dt;
            pos.y -= speeds[i] * dt;
            if (pos.y < -halfHeight - 16f)
            {
                pos.y = halfHeight + 16f;
                pos.x = Random.Range(-halfWidth, halfWidth);
            }
            if (pos.x > halfWidth + 16f) pos.x = -halfWidth - 16f;
            if (pos.x < -halfWidth - 16f) pos.x = halfWidth + 16f;
            flakes[i].anchoredPosition = pos;
        }
    }

    void CreateSprite()
    {
        // A simple mathematical soft circle, not an external image asset.
        const int size = 32;
        snowTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        snowTexture.filterMode = FilterMode.Bilinear;
        snowTexture.wrapMode = TextureWrapMode.Clamp;
        Color32[] pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = (x + 0.5f - size / 2f) / (size / 2f);
            float dy = (y + 0.5f - size / 2f) / (size / 2f);
            float r = Mathf.Sqrt(dx * dx + dy * dy);
            float alpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1f, r));
            // Keep the outer edge fully transparent.
            if (r >= 1f) alpha = 0f;
            pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
        }
        snowTexture.SetPixels32(pixels);
        snowTexture.Apply();
        snowSprite = Sprite.Create(snowTexture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    void OnDestroy()
    {
        if (snowSprite != null) Destroy(snowSprite);
        if (snowTexture != null) Destroy(snowTexture);
    }
}
