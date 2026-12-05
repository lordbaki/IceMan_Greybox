using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;

    public float distance = 10f;
    public float height = 6f;
    public float followSpeed = 5f;
    public float lookAhead = 5f;

    [Header("Damage Camera Shake")]
    public bool enableDamageShake = true;
    [Min(0f)] public float minShakeAngle = 0.35f;
    [Min(0f)] public float maxShakeAngle = 1.8f;
    [Min(0.01f)] public float minShakeDuration = 0.15f;
    [Min(0.01f)] public float maxShakeDuration = 0.32f;
    [Min(0.01f)] public float fullShakeDamagePercent = 12f;
    [Min(0.1f)] public float shakeFrequency = 22f;

    private float shakeElapsed;
    private float shakeDuration;
    private float shakeAngle;

    // The amount is a percentage of maximum ice, not raw ice units.
    public void PlayDamageShake(float damagePercent)
    {
        if (!enableDamageShake || damagePercent <= 0f || Time.timeScale <= 0f)
            return;

        float strength = Mathf.Clamp01(damagePercent /
            Mathf.Max(0.01f, fullShakeDamagePercent));
        float nextAngle = Mathf.Lerp(minShakeAngle, maxShakeAngle, strength);
        float nextDuration = Mathf.Lerp(minShakeDuration, maxShakeDuration, strength);

        // Keep a stronger impact already in progress; never stack offsets.
        float remaining = Mathf.Max(0f, shakeDuration - shakeElapsed);
        float remainingAngle = shakeDuration > 0f
            ? shakeAngle * Mathf.Pow(Mathf.Clamp01(remaining / shakeDuration), 2f)
            : 0f;
        if (remainingAngle > nextAngle && remaining > nextDuration)
            return;

        shakeAngle = Mathf.Max(nextAngle, remainingAngle);
        shakeDuration = Mathf.Max(0.01f, Mathf.Max(nextDuration, remaining));
        shakeElapsed = 0f;
    }

    void LateUpdate()
    {
        if (target == null)
            return;

        Vector3 desiredPosition =
            target.position
            - target.forward * distance
            + Vector3.up * height;

        transform.position = Vector3.Lerp(
            transform.position,
            desiredPosition,
            followSpeed * Time.deltaTime
        );

        Vector3 lookTarget =
            target.position
            + target.forward * lookAhead
            + Vector3.up * 0.5f;

        transform.LookAt(lookTarget);

        // LookAt establishes the original rotation each frame. Shake is
        // applied afterward, so it cannot accumulate or alter follow position.
        ApplyDamageShake();
    }
    private void ApplyDamageShake()
    {
        if (!enableDamageShake)
        {
            shakeDuration = 0f;
            return;
        }

        if (shakeElapsed >= shakeDuration || Time.timeScale <= 0f)
            return;

        shakeElapsed = Mathf.Min(shakeDuration, shakeElapsed + Time.deltaTime);
        float progress = Mathf.Clamp01(shakeElapsed / shakeDuration);
        float decay = (1f - progress) * (1f - progress);
        float attack = Mathf.Clamp01(shakeElapsed / 0.02f);
        float angle = shakeAngle * decay * attack;
        float t = Time.time * shakeFrequency;

        // Continuous noise is smoother than a fresh random rotation each frame.
        float pitch = (Mathf.PerlinNoise(t, 11.3f) * 2f - 1f) * angle;
        float yaw = (Mathf.PerlinNoise(t, 37.7f) * 2f - 1f) * angle * 0.65f;
        transform.rotation *= Quaternion.Euler(pitch, yaw, 0f);
    }
}