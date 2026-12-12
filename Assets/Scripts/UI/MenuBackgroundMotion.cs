using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
public class MenuBackgroundMotion : MonoBehaviour
{
    [Range(1f, 1.1f)] public float maxZoom = 1.035f;
    [Min(1f)] public float cycleDuration = 18f;

    private RectTransform background;
    private Vector3 originalScale;
    private float elapsed;

    void OnEnable()
    {
        background = GetComponent<RectTransform>();
        originalScale = background.localScale;
        elapsed = 0f;
    }

    void Update()
    {
        float duration = Mathf.Max(1f, cycleDuration);
        elapsed = Mathf.Repeat(elapsed + Time.unscaledDeltaTime, duration);
        float phase = elapsed / duration * Mathf.PI * 2f;
        float zoom = Mathf.Lerp(1f, Mathf.Max(1f, maxZoom),
            (1f - Mathf.Cos(phase)) * 0.5f);

        background.localScale = new Vector3(
            originalScale.x * zoom,
            originalScale.y * zoom,
            originalScale.z);
    }

    void OnDisable()
    {
        if (background != null)
            background.localScale = originalScale;
    }
}
