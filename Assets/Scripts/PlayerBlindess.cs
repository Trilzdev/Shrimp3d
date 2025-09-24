using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class PlayerBlindness : MonoBehaviour
{
    [Header("Ink Blindness Settings")]
    public Image inkOverlay;          // Assign a full-screen UI Image
    public float maxAlpha = 0.8f;     // How dark it gets
    public float fadeInTime = 0.2f;   // Time to fade in
    public float holdTime = 1.5f;     // How long to stay fully dark
    public float fadeOutTime = 1.0f;  // Time to fade back to normal

    private Coroutine currentRoutine;

    public void ApplyInkBlindness()
    {
        if (currentRoutine != null)
            StopCoroutine(currentRoutine);
        currentRoutine = StartCoroutine(BlindnessRoutine());
    }

    private IEnumerator BlindnessRoutine()
    {
        Color c = inkOverlay.color;
        float t = 0f;

        // Fade in
        while (t < fadeInTime)
        {
            t += Time.deltaTime;
            c.a = Mathf.Lerp(0f, maxAlpha, t / fadeInTime);
            inkOverlay.color = c;
            yield return null;
        }

        yield return new WaitForSeconds(holdTime);

        // Fade out
        t = 0f;
        while (t < fadeOutTime)
        {
            t += Time.deltaTime;
            c.a = Mathf.Lerp(maxAlpha, 0f, t / fadeOutTime);
            inkOverlay.color = c;
            yield return null;
        }

        c.a = 0f;
        inkOverlay.color = c;
        currentRoutine = null;
    }
}
