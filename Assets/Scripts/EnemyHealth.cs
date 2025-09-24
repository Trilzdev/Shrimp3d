using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class EnemyHealth : MonoBehaviour, IHealth
{
    [Header("Health Settings")]
    public float maxHealth = 100f;
    private float currentHealth;

    [Header("Health Bar")]
    public GameObject healthBarPrefab;
    public Vector3 healthBarOffset = new Vector3(0, 2f, 0);
    private Slider healthSlider;
    private Transform healthBarTransform;
    private CanvasGroup healthBarCanvasGroup;
    private Coroutine fadeCoroutine;

    [Header("Health Bar Fade Settings")]
    public float visibleDuration = 2f;
    public float fadeSpeed = 2f;

    [Header("Damage Feedback")]
    public Renderer hitRenderer;
    public Color flashColor = Color.red;
    public int flashCount = 2;
    public float flashInterval = 0.1f;

    [Header("Squish/Bounce Feedback")]
    public Transform enemyVisual;
    [Range(0.5f, 1f)] public float squishScale = 0.85f;
    public float squishDuration = 0.3f;
    public float springFrequency = 20f;
    public float springDamping = 8f;

    private MaterialPropertyBlock mpb;
    private string colorPropertyName = "_Color";

    private Color originalColor;
    private Vector3 originalScale;
    private bool isFlashing = false;

    [Header("Death Effect Settings")]
    public Renderer dissolveRenderer; // ⭐ Reverted to a single renderer
    public float dissolveDuration = 1.5f;
    public Color dissolveColor = Color.yellow;
    
    private EnemyBase enemyBase;

    void Start()
    {
        currentHealth = maxHealth;
        enemyBase = GetComponent<EnemyBase>();

        if (healthBarPrefab != null)
        {
            GameObject bar = Instantiate(healthBarPrefab, transform.position + healthBarOffset, Quaternion.identity);
            bar.transform.SetParent(this.transform);
            healthSlider = bar.GetComponentInChildren<Slider>();
            healthBarTransform = bar.transform;
            healthBarCanvasGroup = bar.GetComponent<CanvasGroup>();
            if (healthBarCanvasGroup != null)
                healthBarCanvasGroup.alpha = 0f;
            Canvas canvas = bar.GetComponent<Canvas>();
            if (canvas != null && Camera.main != null)
            {
                canvas.worldCamera = Camera.main;
            }
            if (healthSlider != null)
            {
                healthSlider.maxValue = maxHealth;
                healthSlider.value = maxHealth;
            }
        }
        
        if (hitRenderer != null)
        {
            mpb = new MaterialPropertyBlock();
            if (hitRenderer.sharedMaterial.HasProperty("_BaseColor")) colorPropertyName = "_BaseColor";
            else if (hitRenderer.sharedMaterial.HasProperty("_Color")) colorPropertyName = "_Color";
            else if (hitRenderer.sharedMaterial.HasProperty("_TintColor")) colorPropertyName = "_TintColor";

            originalColor = hitRenderer.sharedMaterial.GetColor(colorPropertyName);
            
            mpb.SetColor(colorPropertyName, originalColor);
            hitRenderer.SetPropertyBlock(mpb);
        }

        // ⭐ No longer need to store a material, we will access the array in the coroutine
        // if (dissolveRenderer != null)
        // {
        //     dissolveMaterial = dissolveRenderer.material;
        //     if (dissolveMaterial.HasProperty("_Dissolve"))
        //     {
        //         dissolveMaterial.SetFloat("_Dissolve", 0f);
        //     }
        // }

        if (enemyVisual != null)
            originalScale = enemyVisual.localScale;
    }

    void Update()
    {
        if (healthBarTransform != null && Camera.main != null)
        {
            healthBarTransform.forward = Camera.main.transform.forward;
        }
    }

    public void TakeDamage(float amount)
    {
        currentHealth -= amount;
        currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);

        if (healthSlider != null) healthSlider.value = currentHealth;
        if (healthBarCanvasGroup != null)
        {
            if (fadeCoroutine != null) StopCoroutine(fadeCoroutine);
            fadeCoroutine = StartCoroutine(FadeHealthBar());
        }

        if (hitRenderer != null && !isFlashing)
            StartCoroutine(FlashEffect());

        if (enemyVisual != null)
            StartCoroutine(SquishEffect());

        if (currentHealth <= 0) Die();
    }

    private IEnumerator FadeHealthBar()
    {
        if (healthBarCanvasGroup == null) yield break;

        while (healthBarCanvasGroup.alpha < 1f)
        {
            if (healthBarCanvasGroup == null) yield break;
            healthBarCanvasGroup.alpha += Time.deltaTime * fadeSpeed;
            yield return null;
        }
        
        if (healthBarCanvasGroup == null) yield break;
        healthBarCanvasGroup.alpha = 1f;
        yield return new WaitForSeconds(visibleDuration);

        while (healthBarCanvasGroup.alpha > 0f)
        {
            if (healthBarCanvasGroup == null) yield break;
            healthBarCanvasGroup.alpha -= Time.deltaTime * fadeSpeed;
            yield return null;
        }

        if (healthBarCanvasGroup == null) yield break;
        healthBarCanvasGroup.alpha = 0f;
    }

    private IEnumerator FlashEffect()
    {
        isFlashing = true;
        for (int i = 0; i < flashCount; i++)
        {
            if (mpb != null)
            {
                mpb.SetColor(colorPropertyName, flashColor);
                hitRenderer.SetPropertyBlock(mpb);
            }
            yield return new WaitForSeconds(flashInterval);
            if (mpb != null)
            {
                mpb.SetColor(colorPropertyName, originalColor);
                hitRenderer.SetPropertyBlock(mpb);
            }
            yield return new WaitForSeconds(flashInterval);
        }
        if (mpb != null)
        {
            mpb.SetColor(colorPropertyName, originalColor);
            hitRenderer.SetPropertyBlock(mpb);
        }
        isFlashing = false;
    }

    private IEnumerator SquishEffect()
    {
        float time = 0f;
        Vector3 baseScale = originalScale;
        while (time < squishDuration)
        {
            time += Time.deltaTime;
            float spring = 1f + (1f - squishScale) *
                                 Mathf.Exp(-springDamping * time) *
                                 Mathf.Sin(springFrequency * time);
            enemyVisual.localScale = baseScale * spring;
            yield return null;
        }
        enemyVisual.localScale = baseScale;
    }

    private void Die()
    {
        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
        }
        if (healthBarTransform != null) Destroy(healthBarTransform.gameObject);
        if (enemyBase != null) enemyBase.enabled = false;
        
        StartCoroutine(HandleDeathEffect());
        this.enabled = false;
    }

    private IEnumerator HandleDeathEffect()
    {
        if (dissolveRenderer == null || dissolveRenderer.materials.Length == 0)
        {
            Destroy(gameObject);
            yield break;
        }

        Material[] materials = dissolveRenderer.materials;
        foreach (Material mat in materials)
        {
            mat.SetColor("_EdgeColor", dissolveColor);
        }

        float timer = 0f;
        while (timer < dissolveDuration)
        {
            timer += Time.deltaTime;
            float dissolveValue = Mathf.Lerp(0f, 1f, timer / dissolveDuration);
            foreach (Material mat in materials)
            {
                mat.SetFloat("_Dissolve", dissolveValue);
            }
            yield return null;
        }

        foreach (Material mat in materials)
        {
            mat.SetFloat("_Dissolve", 1f);
        }
        Destroy(gameObject);
    }
}