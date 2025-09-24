using UnityEngine;
using System.Collections;

public class BlindnessArea : MonoBehaviour
{
    [Header("Blindness Settings")]
    public Camera playerCamera;
    public float targetFOV = 30f;
    public float targetFogDensity = 0.5f;
    public Color targetFogColor = Color.black; // New: Target color for blindness
    public float blindnessDuration = 5f;

    [Header("Transition Durations")]
    public float fadeInDuration = 1.0f;
    public float fadeOutDuration = 2.0f;

    private float defaultFOV;
    private float defaultFogDensity;
    private Color defaultFogColor; // Stored initial fog color
    private float blindnessEndTime = 0f;
    private bool isEffectActive = false;

    private void Awake()
    {
        // Store the default camera and fog settings
        if (playerCamera != null)
        {
            defaultFOV = playerCamera.fieldOfView;
        }

        // Store the initial fog density and color from the scene's RenderSettings
        defaultFogDensity = RenderSettings.fogDensity;
        defaultFogColor = RenderSettings.fogColor;
    }

    public void TriggerBlindness()
    {
        // Update the end time of the blindness effect.
        blindnessEndTime = Time.time + blindnessDuration;

        // If the effect is not already running, start the coroutine.
        if (!isEffectActive)
        {
            StartCoroutine(BlindnessEffectCoroutine());
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            TriggerBlindness();
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            // Reset the blindness end time when the player leaves the area.
            blindnessEndTime = 0f;
        }
    }

    private IEnumerator BlindnessEffectCoroutine()
    {
        isEffectActive = true;

        // --- Fade In ---
        float timer = 0f;
        RenderSettings.fog = true;
        while (timer < fadeInDuration)
        {
            timer += Time.deltaTime;
            float t = timer / fadeInDuration;
            if (playerCamera != null)
            {
                playerCamera.fieldOfView = Mathf.Lerp(defaultFOV, targetFOV, t);
            }
            RenderSettings.fogDensity = Mathf.Lerp(defaultFogDensity, targetFogDensity, t);
            RenderSettings.fogColor = Color.Lerp(defaultFogColor, targetFogColor, t);
            yield return null;
        }

        // Ensure we are at the target values
        if (playerCamera != null)
        {
            playerCamera.fieldOfView = targetFOV;
        }
        RenderSettings.fogDensity = targetFogDensity;
        RenderSettings.fogColor = targetFogColor;

        // --- Hold at Target Values While the Timer is Active ---
        while (Time.time < blindnessEndTime)
        {
            yield return null;
        }

        // --- Fade Out ---
        timer = 0f;
        while (timer < fadeOutDuration)
        {
            timer += Time.deltaTime;
            float t = timer / fadeOutDuration;
            if (playerCamera != null)
            {
                playerCamera.fieldOfView = Mathf.Lerp(targetFOV, defaultFOV, t);
            }
            RenderSettings.fogDensity = Mathf.Lerp(targetFogDensity, defaultFogDensity, t);
            RenderSettings.fogColor = Color.Lerp(targetFogColor, defaultFogColor, t);
            yield return null;
        }

        // Ensure final values are set and reset the effect
        if (playerCamera != null)
        {
            playerCamera.fieldOfView = defaultFOV;
        }
        RenderSettings.fogDensity = defaultFogDensity;
        RenderSettings.fogColor = defaultFogColor;
        
        // Only disable the fog if the default density is very low or zero
        if (defaultFogDensity <= 0.01f)
        {
            RenderSettings.fog = false;
        }

        isEffectActive = false;
    }
}