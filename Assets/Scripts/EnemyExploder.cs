using UnityEngine;
using System.Collections;

public class EnemyExploder : EnemyBase
{
    [Header("Detection")]
    public float detectionRange = 15f;

    [Header("Return to Origin")]
    public float returnToOriginDelay = 5f;
    private float returnTimer = 0f;

    [Header("Explosion VFX")]
    public GameObject explosionEffect;

    [Header("Visuals")]
    public Renderer enemyRenderer;
    public Transform meshTransform;
    public Color normalColor = Color.white;
    public Color flashColor = Color.red;

    [Header("Explosion Settings")]
    public float explosionRadius = 3f;
    public int explosionDamage = 50;

    [Header("Fuse Settings")]
    public float fuseTime = 2f;
    public float triggerDistance = 1.5f;
    public float slowSpeedMultiplier = 0.4f;
    public float recoveryTime = 1f;

    [Header("Pulse Settings")]
    public float pulseScaleAmount = 0.3f;
    public float pulseSpeed = 4f;

    private bool isFusing = false;
    private bool recovering = false;
    private Coroutine fuseRoutine;
    private Coroutine fadeBackRoutine;

    private float originalSpeed;
    private Vector3 originalMeshScale;

    private MaterialPropertyBlock mpb;
    private string colorPropertyName = "_Color";
    private bool hasEmission = false;
    private string emissionPropertyName = "_EmissionColor";
    private Color cachedOriginalColor;
    private Color currentColor;

    protected override void Start()
    {
        base.Start();

        originalSpeed = speed;

        if (meshTransform == null)
            meshTransform = (transform.childCount > 0) ? transform.GetChild(0) : transform;

        originalMeshScale = meshTransform != null ? meshTransform.localScale : transform.localScale;

        mpb = new MaterialPropertyBlock();

        if (enemyRenderer != null)
        {
            Material mat = enemyRenderer.sharedMaterial;
            if (mat != null)
            {
                if (mat.HasProperty("_BaseColor")) colorPropertyName = "_BaseColor";
                else if (mat.HasProperty("_Color")) colorPropertyName = "_Color";
                else if (mat.HasProperty("_TintColor")) colorPropertyName = "_TintColor";
                else colorPropertyName = "_Color";

                hasEmission = mat.HasProperty("_EmissionColor");

                if (mat.HasProperty(colorPropertyName))
                    cachedOriginalColor = mat.GetColor(colorPropertyName);
                else
                    cachedOriginalColor = normalColor;

                SetRendererColorImmediate(cachedOriginalColor);
            }
            else
            {
                cachedOriginalColor = normalColor;
                SetRendererColorImmediate(cachedOriginalColor);
            }
        }
    }

    protected override void Update()
    {
        if (player == null) return;

        float distance = Vector3.Distance(transform.position, player.position);

        if (distance > detectionRange)
        {
            if (!isFusing && !recovering && !isReturningToOrigin)
            {
                returnTimer += Time.deltaTime;
                if (returnTimer >= returnToOriginDelay)
                {
                    isReturningToOrigin = true;
                }
            }
        }
        else // Player is in range
        {
            isReturningToOrigin = false;
            returnTimer = 0f;
        }

        if (isReturningToOrigin)
        {
            ReturnToOrigin();
            return;
        }

        if (recovering) return;

        if (!isFusing)
        {
            FollowPlayer();

            if (distance <= triggerDistance)
            {
                if (fuseRoutine == null)
                    fuseRoutine = StartCoroutine(FuseCountdown());
            }
        }
        else
        {
            if (player != null)
            {
                if (distance > triggerDistance)
                {
                    CancelFuseAndRecover();
                }
                else
                {
                    Vector3 toPlayer = player.position - transform.position;
                    Vector3 move = toPlayer.normalized * (originalSpeed * slowSpeedMultiplier) * Time.deltaTime;
                    controller.Move(move);
                }
            }
        }
    }

    private IEnumerator FuseCountdown()
    {
        isFusing = true;
        fuseRoutine = null;

        float savedOriginalSpeed = originalSpeed;
        speed = savedOriginalSpeed * slowSpeedMultiplier;
        float elapsed = 0f;

        Debug.Log($"{name} fuse started!");

        float flashSpeed = 8f;

        if (fadeBackRoutine != null)
        {
            StopCoroutine(fadeBackRoutine);
            fadeBackRoutine = null;
        }

        fuseRoutine = StartCoroutine(FuseRoutineInternal(savedOriginalSpeed, flashSpeed));
        yield break;
    }

    private IEnumerator FuseRoutineInternal(float savedOriginalSpeed, float flashSpeed)
    {
        speed = savedOriginalSpeed * slowSpeedMultiplier;
        float elapsed = 0f;

        while (elapsed < fuseTime)
        {
            if (player != null && Vector3.Distance(transform.position, player.position) <= triggerDistance)
            {
                elapsed += Time.deltaTime;

                if (enemyRenderer != null)
                {
                    float t = Mathf.PingPong(Time.time * flashSpeed, 1f);
                    Color lerpColor = Color.Lerp(cachedOriginalColor, flashColor, t);
                    SetRendererColorImmediate(lerpColor);
                }

                if (meshTransform != null)
                {
                    float scaleT = Mathf.PingPong(Time.time * pulseSpeed, 1f);
                    meshTransform.localScale = Vector3.Lerp(originalMeshScale, originalMeshScale * (1f + pulseScaleAmount), scaleT);
                }

                yield return null;
            }
            else
            {
                Debug.Log($"{name} fuse cancelled, chasing again.");
                CancelFuseAndRecover();
                yield break;
            }
        }

        Explode();
        fuseRoutine = null;
    }

    private void CancelFuseAndRecover()
    {
        if (fuseRoutine != null)
        {
            StopCoroutine(fuseRoutine);
            fuseRoutine = null;
        }

        isFusing = false;
        ResetVisualsImmediate();
        StartCoroutine(RecoveryDelay());
    }

    private IEnumerator RecoveryDelay()
    {
        recovering = true;
        speed = originalSpeed;
        if (fadeBackRoutine != null)
        {
            StopCoroutine(fadeBackRoutine);
            fadeBackRoutine = null;
        }

        ResetVisualsImmediate();
        yield return new WaitForSeconds(recoveryTime);
        recovering = false;
    }

    private void Explode()
    {
        Debug.Log($"{name} explodes, dealing {explosionDamage} in radius {explosionRadius}!");
        ResetVisualsImmediate();

        if (player != null && Vector3.Distance(player.position, transform.position) <= explosionRadius)
        {
            if (playerHealth != null)
            {
                playerHealth.TakeDamage(explosionDamage);
            }
        }

        if (explosionEffect != null)
            Instantiate(explosionEffect, transform.position, Quaternion.identity);

        if (enemyRenderer != null)
            enemyRenderer.enabled = false;

        Destroy(gameObject, 1f);
    }

    private void ResetVisualsImmediate()
    {
        if (fuseRoutine != null)
        {
            StopCoroutine(fuseRoutine);
            fuseRoutine = null;
        }
        if (fadeBackRoutine != null)
        {
            StopCoroutine(fadeBackRoutine);
            fadeBackRoutine = null;
        }

        SetRendererColorImmediate(cachedOriginalColor);

        if (meshTransform != null)
            meshTransform.localScale = originalMeshScale;
    }

    private void SetRendererColorImmediate(Color c)
    {
        if (enemyRenderer == null) return;
        currentColor = c;
        mpb.Clear();
        mpb.SetColor(colorPropertyName, c);
        if (hasEmission)
            mpb.SetColor(emissionPropertyName, c * 0.5f);
        enemyRenderer.SetPropertyBlock(mpb);
    }

    private IEnumerator FadeBackToOriginalColor(float duration)
    {
        if (enemyRenderer == null) yield break;
        Color startColor = currentColor;
        float time = 0f;
        while (time < duration)
        {
            time += Time.deltaTime;
            float t = time / duration;
            Color c = Color.Lerp(startColor, cachedOriginalColor, t);
            SetRendererColorImmediate(c);
            yield return null;
        }
        SetRendererColorImmediate(cachedOriginalColor);
        fadeBackRoutine = null;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, triggerDistance);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, explosionRadius);
    }
}