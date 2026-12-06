using UnityEngine;
using TMPro;
using System.Collections;
using System.Collections.Generic;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class RaceCountdown : MonoBehaviour
{
    public TMP_Text countdownText;
    public PlayerCarController playerController;

    [Header("Animation")]
    public float popScale = 1.5f;
    public float popDuration = 0.2f;

    [Header("Audio (Optional)")]
    public AudioSource audioSource;
    public AudioClip countdownBeep;
    public AudioClip goSound;
    public AudioSource backgroundMusic;
    [Min(0f)] public float musicStartDelay = 1f;

    [Header("Course Preview (Optional)")]
    public Camera gameplayCamera;
    public Camera previewCamera;
    public Transform[] previewShots;
    public GameObject iceHUD;
    [Min(0.1f)] public float previewDuration = 8f;
    [Min(0f)] public float finishHold = 0.4f;
    [Range(0f, 1f)] public float pathCurvature = 0.65f;
    [Min(0.5f)] public float firstTransitionDuration = 2f;

    private bool previewRunning;
    private bool gameplayCameraWasEnabled;
    private bool hudWasActive;

    private bool countingDown;
    private bool controllerWasEnabled;
    private bool musicCancelled;

    void Awake()
    {
        if (previewCamera != null && previewCamera != gameplayCamera)
            previewCamera.enabled = false;

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        if (countdownText == null || playerController == null)
        {
            Debug.LogWarning("Countdown references missing.");
            enabled = false;
            return;
        }

        if (backgroundMusic != null)
            backgroundMusic.Stop();

        countingDown = true;
        Time.timeScale = 0f;
        controllerWasEnabled = playerController.enabled;
        playerController.enabled = false;
    }

    IEnumerator Start()
    {
        countdownText.gameObject.SetActive(false);
        yield return StartCoroutine(PlayCoursePreview());
        countdownText.gameObject.SetActive(true);

        for (int i = 3; i > 0; i--)
        {
            countdownText.text = i.ToString();
            countdownText.color = i == 1
                ? new Color(1f, 0.8f, 0.2f)
                : Color.white;

            PlaySound(countdownBeep);
            yield return StartCoroutine(Pop(1f));
        }

        countdownText.text = "GO!";
        countdownText.color = new Color(0.3f, 1f, 0.5f);

        ResumeRace();
        PlaySound(goSound);

        if (backgroundMusic != null)
            StartCoroutine(StartMusicAfterDelay());

        yield return StartCoroutine(Pop(0.7f));
        countdownText.gameObject.SetActive(false);
    }

    IEnumerator PlayCoursePreview()
    {
        if (gameplayCamera == null || previewCamera == null ||
            gameplayCamera == previewCamera ||
            !previewCamera.gameObject.activeInHierarchy ||
            previewShots == null)
            yield break;

        // Keep the existing Inspector assignments and ignore empty slots.
        var points = new List<Vector3>();
        var rotations = new List<Quaternion>();
        foreach (Transform shot in previewShots)
        {
            if (shot == null)
                continue;

            // Ignore coincident positions to avoid zero-length segments.
            if (points.Count > 0 &&
                Vector3.Distance(points[points.Count - 1], shot.position) < 0.001f)
                continue;
            points.Add(shot.position);
            rotations.Add(shot.rotation);
        }
        if (points.Count < 2)
        {
            Debug.LogWarning("Course preview needs at least two distinct camera points.");
            yield break;
        }

        // Sample the curve to measure distance, so long and short sections
        // are flown at roughly the same speed rather than for equal times.
        const int samplesPerSegment = 40;
        int segments = points.Count - 1;
        int sampleCount = segments * samplesPerSegment;
        float[] distances = new float[sampleCount + 1];
        Vector3 previous = points[0];

        for (int i = 1; i <= sampleCount; i++)
        {
            float parameter = (float)i / samplesPerSegment;
            Vector3 current = EvaluatePath(points, parameter);
            distances[i] = distances[i - 1] + Vector3.Distance(previous, current);
            previous = current;
        }

        float totalDistance = distances[sampleCount];
        if (totalDistance < 0.001f)
            yield break;

        gameplayCameraWasEnabled = gameplayCamera.enabled;
        hudWasActive = iceHUD != null && iceHUD.activeSelf;
        previewRunning = true;

        if (iceHUD != null)
            iceHUD.SetActive(false);

        previewCamera.transform.SetPositionAndRotation(points[0], rotations[0]);
        gameplayCamera.enabled = false;
        previewCamera.enabled = true;

        // Give each transition enough time for both travel and rotation.
        // The first transition gets extra time to establish the opening view.
        float[] times = new float[segments + 1];
        float[] speeds = new float[segments + 1];
        float[] weights = new float[segments];
        float firstMinimum = Mathf.Max(0.5f, firstTransitionDuration);
        const float otherMinimum = 0.75f;
        float minimumTotal = firstMinimum + otherMinimum * (segments - 1);
        float duration = Mathf.Max(previewDuration, minimumTotal);
        float remaining = duration - minimumTotal;
        float totalWeight = 0f;

        for (int i = 0; i < segments; i++)
        {
            float length = distances[(i + 1) * samplesPerSegment] -
                           distances[i * samplesPerSegment];
            float angle = Quaternion.Angle(rotations[i], rotations[i + 1]);
            weights[i] = length / totalDistance + angle / 360f;
            totalWeight += weights[i];
        }

        for (int i = 0; i < segments; i++)
        {
            float minimum = i == 0 ? firstMinimum : otherMinimum;
            float legTime = minimum + remaining * weights[i] / totalWeight;
            times[i + 1] = times[i] + legTime;
        }

        // Shared velocities at each waypoint prevent a stop or a jump
        // when transitioning between sections of different lengths.
        // The harmonic mean also keeps the distance curve monotonic.
        for (int i = 1; i < segments; i++)
        {
            float before = (distances[i * samplesPerSegment] -
                distances[(i - 1) * samplesPerSegment]) / (times[i] - times[i - 1]);
            float after = (distances[(i + 1) * samplesPerSegment] -
                distances[i * samplesPerSegment]) / (times[i + 1] - times[i]);
            speeds[i] = before > 0f && after > 0f
                ? 2f / (1f / before + 1f / after) : 0f;
        }

        // Hold the initial frame briefly, then move continuously.
        float openingEnd = Time.realtimeSinceStartup + 0.15f;
        // Wait one frame so the menu's confirm press cannot skip the intro.
        yield return null;
        while (Time.realtimeSinceStartup < openingEnd)
        {
            if (PreviewSkipPressed())
            {
                RestoreGameplayView();
                yield break;
            }
            yield return null;
        }

        float elapsed = 0f;
        int segment = 0;
        int sample = 1;

        while (elapsed < times[segments])
        {
            if (PreviewSkipPressed())
            {
                RestoreGameplayView();
                yield break;
            }

            while (segment < segments - 1 && elapsed >= times[segment + 1])
                segment++;

            float legTime = times[segment + 1] - times[segment];
            float t = Mathf.Clamp01((elapsed - times[segment]) / legTime);
            float d0 = distances[segment * samplesPerSegment];
            float d1 = distances[(segment + 1) * samplesPerSegment];
            float t2 = t * t;
            float t3 = t2 * t;

            float targetDistance =
                (2f * t3 - 3f * t2 + 1f) * d0 +
                (t3 - 2f * t2 + t) * speeds[segment] * legTime +
                (-2f * t3 + 3f * t2) * d1 +
                (t3 - t2) * speeds[segment + 1] * legTime;
            targetDistance = Mathf.Clamp(targetDistance, d0, d1);
            while (sample < sampleCount && distances[sample] < targetDistance)
                sample++;
            float fraction = Mathf.InverseLerp(
                distances[sample - 1], distances[sample], targetDistance);
            float parameter = (sample - 1 + fraction) / samplesPerSegment;

            // Rotation is timed independently of the distance lookup, so
            // a short first section cannot cause an instantaneous turn.
            Quaternion rotation = Quaternion.Slerp(
                rotations[segment], rotations[segment + 1],
                Mathf.SmoothStep(0f, 1f, t));

            previewCamera.transform.SetPositionAndRotation(
                EvaluatePath(points, parameter), rotation);

            yield return null;
            // Avoid a large movement step after a loading/rendering hitch.
            elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        }

        previewCamera.transform.SetPositionAndRotation(
            points[points.Count - 1], rotations[rotations.Count - 1]);

        float finishEnd = Time.realtimeSinceStartup + finishHold;
        while (Time.realtimeSinceStartup < finishEnd)
        {
            if (PreviewSkipPressed())
            {
                RestoreGameplayView();
                yield break;
            }
            yield return null;
        }

        RestoreGameplayView();
    }

    private bool PreviewSkipPressed()
    {
        // Poll every rendered frame, even while Time.timeScale is zero.
        if (!previewRunning)
            return false;

#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            return true;

        foreach (Gamepad pad in Gamepad.all)
        {
            if (pad.buttonSouth.wasPressedThisFrame)
                return true;
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.Space) ||
            Input.GetKeyDown(KeyCode.JoystickButton0))
            return true;
#endif

        return false;
    }

    Vector3 EvaluatePath(List<Vector3> points, float parameter)
    {
        int last = points.Count - 1;
        int i = Mathf.Clamp(Mathf.FloorToInt(parameter), 0, last - 1);
        float t = Mathf.Clamp01(parameter - i);

        Vector3 a = points[i];
        Vector3 b = points[i + 1];
        float length = Vector3.Distance(a, b);
        Vector3 forward = (b - a).normalized;

        // Limit tangents to the current segment length to keep the curve
        // gentle even when the waypoints are unevenly spaced.
        Vector3 startDirection = i == 0 ? forward :
            ((a - points[i - 1]).normalized + forward).normalized;
        Vector3 endDirection = i + 1 == last ? forward :
            (forward + (points[i + 2] - b).normalized).normalized;

        if (pathCurvature <= 0.001f)
            return Vector3.Lerp(a, b, t);

        // At a shared waypoint both adjacent segments use the same heading.
        // Distance-based timing compensates for their different magnitudes.
        float tangentLength = length * Mathf.Lerp(0.25f, 1f, pathCurvature);
        Vector3 m0 = startDirection * tangentLength;
        Vector3 m1 = endDirection * tangentLength;
        float t2 = t * t;
        float t3 = t2 * t;

        // Cubic Hermite interpolation passes through all the camera points.
        return (2f * t3 - 3f * t2 + 1f) * a +
               (t3 - 2f * t2 + t) * m0 +
               (-2f * t3 + 3f * t2) * b +
               (t3 - t2) * m1;
    }

    void RestoreGameplayView()
    {
        if (!previewRunning)
            return;

        previewRunning = false;

        if (previewCamera != null)
            previewCamera.enabled = false;

        if (gameplayCamera != null)
            gameplayCamera.enabled = gameplayCameraWasEnabled;

        if (iceHUD != null)
            iceHUD.SetActive(hudWasActive);
    }
    IEnumerator StartMusicAfterDelay()
    {
        float delay = musicStartDelay;

        // Let the GO sound finish before starting the music.
        if (goSound != null && audioSource != null)
        {
            float pitch = Mathf.Max(0.01f, Mathf.Abs(audioSource.pitch));
            delay = Mathf.Max(delay, goSound.length / pitch);
        }

        yield return new WaitForSecondsRealtime(delay);

        // Do not restart music if the player failed during the GO delay.
        IceCondition ice = playerController != null
            ? playerController.GetComponent<IceCondition>()
            : null;

        if (musicCancelled || (ice != null && ice.HasFailed()))
            yield break;

        if (backgroundMusic != null)
            backgroundMusic.Play();
    }
    public void StopBackgroundMusic()
    {
        musicCancelled = true;

        if (backgroundMusic != null)
            backgroundMusic.Stop();
    }

    IEnumerator Pop(float duration)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            float t = Mathf.Clamp01(
                elapsed / Mathf.Max(popDuration, 0.01f)
            );
            float scale = Mathf.Lerp(popScale, 1f, t);
            countdownText.transform.localScale = Vector3.one * scale;
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        countdownText.transform.localScale = Vector3.one;
    }

    void PlaySound(AudioClip clip)
    {
        if (audioSource != null && clip != null)
            audioSource.PlayOneShot(clip);
    }

    void ResumeRace()
    {
        if (!countingDown)
            return;

        countingDown = false;
        Time.timeScale = 1f;

        if (playerController != null)
            playerController.enabled = controllerWasEnabled;
    }

    void OnDisable()
    {
        StopAllCoroutines();
        RestoreGameplayView();
        ResumeRace();
    }
}