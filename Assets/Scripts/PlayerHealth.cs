using UnityEngine;
using UnityEngine.UI;
using Cinemachine;
using System.Collections;

public class PlayerHealth : MonoBehaviour
{
    [Header("Health Settings")]
    public float maxHealth = 100f;
    public float currentHealth;

    [Header("Shield Settings")]
    [Tooltip("The maximum health of the player's shield.")]
    public float maxShieldHealth = 50f;
    [Tooltip("The current health of the player's shield.")]
    public float currentShieldHealth;

    [Tooltip("The visual object for the shield, which will be activated and deactivated.")]
    public GameObject shieldVisual;

    [Header("Invincibility")]
    public float invincibilityDuration = 2f;
    private bool isInvincible = false;

    [Header("Camera Effects")]
    public CinemachineImpulseSource cameraImpulseSource;

    [Header("UI")]
    public Slider healthBar;
    public Slider shieldBar; // New slider for the shield
    public RectTransform healthBarTransform;

    [Header("Damage Feedback")]
    public Transform playerVisual;
    [Range(0.5f, 1f)] public float squishScale = 0.85f;
    public float squishDuration = 0.3f;
    public float springFrequency = 20f;
    public float springDamping = 8f;

    public Renderer playerRenderer;
    public Color damageFlashColor = Color.red;
    public int blinkCount = 3;
    public float blinkInterval = 0.1f;

    [Header("Health Bar Pulse")]
    public float barPulseScale = 1.1f;
    public float barPulseDuration = 0.2f;

    [Header("Shield Effects")]
    [Tooltip("The scale factor for the shield pulse effect.")]
    public float shieldPulseScale = 1.2f;
    [Tooltip("The duration of the shield pulse effect.")]
    public float shieldPulseDuration = 0.3f;
    [Tooltip("The renderer for the shield visual to change its color.")]
    public Renderer shieldRenderer;
    [Tooltip("The color to flash the shield when it takes damage.")]
    public Color shieldFlashColor = Color.cyan;
    [Tooltip("The duration of the shield damage flash.")]
    public float shieldFlashDuration = 0.1f;
    [Tooltip("The color the shield pulses to when active.")]
    public Color shieldPulseColor = new Color(0.5f, 0.5f, 1f, 0.7f);
    [Tooltip("The speed of the shield color pulse.")]
    public float shieldPulseSpeed = 1f;

    private Color originalColor;
    private Vector3 originalScale;
    private Vector3 healthBarOriginalScale;
    private Color originalShieldColor;
    
    // Coroutine references to manage multiple effects
    private Coroutine invincibilityCoroutine;
    private Coroutine flashCoroutine;
    private Coroutine shieldPulseCoroutine;
    private Coroutine shieldFlashCoroutine;
    private Coroutine shieldColorPulseCoroutine;

    void Start()
    {
        currentHealth = maxHealth;
        currentShieldHealth = 0f; // Player starts with no shield

        if (healthBar != null)
        {
            healthBar.maxValue = maxHealth;
            healthBar.value = currentHealth;
        }

        if (shieldBar != null)
        {
            shieldBar.maxValue = maxShieldHealth;
            shieldBar.value = currentShieldHealth;
        }
        
        // Ensure the shield visual is off at the start
        if (shieldVisual != null)
        {
            shieldVisual.SetActive(false);
        }

        // Use sharedMaterial to reference the asset material
        if (playerRenderer != null)
            originalColor = playerRenderer.sharedMaterial.color;

        if (playerVisual != null)
            originalScale = playerVisual.localScale;

        if (healthBarTransform != null)
            healthBarOriginalScale = healthBarTransform.localScale;
        
        // Store the shield's original color
        if (shieldRenderer != null)
            originalShieldColor = shieldRenderer.sharedMaterial.color;
    }

    public void TakeDamage(float amount)
    {
        if (isInvincible)
        {
            return;
        }

        float damageToApply = amount;

        // Check if shield has health and apply damage to it first
        if (currentShieldHealth > 0)
        {
            float damageToShield = Mathf.Min(damageToApply, currentShieldHealth);
            currentShieldHealth -= damageToShield;
            damageToApply -= damageToShield;

            if (shieldBar != null)
                shieldBar.value = currentShieldHealth;
            
            // Turn off the shield visual if its health drops to zero
            if (currentShieldHealth <= 0 && shieldVisual != null)
            {
                shieldVisual.SetActive(false);
                if (shieldColorPulseCoroutine != null)
                    StopCoroutine(shieldColorPulseCoroutine);
            }

            // Trigger shield pulse effect
            if (shieldPulseCoroutine != null) StopCoroutine(shieldPulseCoroutine);
            shieldPulseCoroutine = StartCoroutine(ShieldPulseEffect());

            // Trigger shield flash effect
            if (shieldFlashCoroutine != null) StopCoroutine(shieldFlashCoroutine);
            shieldFlashCoroutine = StartCoroutine(ShieldHitEffect());

            // If damage was fully absorbed by the shield, we don't proceed
            if (damageToApply <= 0)
            {
                // Trigger effects for being hit, even if shield absorbed all damage
                if (cameraImpulseSource != null)
                    cameraImpulseSource.GenerateImpulse();

                if (playerVisual != null)
                    StartCoroutine(SquishEffect());
                
                // Start the invincibility period
                if (invincibilityCoroutine != null) StopCoroutine(invincibilityCoroutine);
                if (flashCoroutine != null) StopCoroutine(flashCoroutine);
                invincibilityCoroutine = StartCoroutine(InvincibilityCoroutine());

                return;
            }
        }

        // Apply any remaining damage to the player's health
        currentHealth = Mathf.Clamp(currentHealth - damageToApply, 0f, maxHealth);

        Debug.Log($"Player Health: {currentHealth}/{maxHealth}");
        
        if (healthBar != null)
            healthBar.value = currentHealth;

        if (cameraImpulseSource != null)
            cameraImpulseSource.GenerateImpulse();

        if (playerVisual != null)
            StartCoroutine(SquishEffect());

        if (healthBarTransform != null)
            StartCoroutine(HealthBarPulse()); 

        if (currentHealth <= 0f)
        {
            Die();
        }
        else
        {
            // Stop any existing invincibility or flash coroutines
            if (invincibilityCoroutine != null) StopCoroutine(invincibilityCoroutine);
            if (flashCoroutine != null) StopCoroutine(flashCoroutine);
            
            // Start the invincibility period, which includes a visual effect
            invincibilityCoroutine = StartCoroutine(InvincibilityCoroutine());
        }
    }

    public void Heal(float amount)
    {
        currentHealth = Mathf.Clamp(currentHealth + amount, 0f, maxHealth);

        if (healthBar != null)
            healthBar.value = currentHealth;
    }

    /// <summary>
    /// Adds shield health to the player.
    /// </summary>
    /// <param name="amount">The amount of shield health to add.</param>
    public void AddShield(float amount)
    {
        // Check if the shield is being activated for the first time
        if (currentShieldHealth <= 0 && amount > 0 && shieldVisual != null)
        {
            shieldVisual.SetActive(true);
            if (shieldColorPulseCoroutine == null)
            {
                shieldColorPulseCoroutine = StartCoroutine(ShieldColorPulse());
            }
        }
        currentShieldHealth = Mathf.Clamp(currentShieldHealth + amount, 0f, maxShieldHealth);
        
        if (shieldBar != null)
            shieldBar.value = currentShieldHealth;
        
        // Start shield pulse effect on pickup
        if (shieldPulseCoroutine != null) StopCoroutine(shieldPulseCoroutine);
        shieldPulseCoroutine = StartCoroutine(ShieldPulseEffect());
    }

    private void Die()
    {
        Debug.Log("Player Died!");
        // TODO: Add respawn or game over logic
    }

    // -------------------------------------------------
    // Effects
    // -------------------------------------------------

    private IEnumerator SquishEffect()
    {
        float time = 0f;
        Vector3 baseScale = originalScale;

        while (time < squishDuration)
        {
            time += Time.deltaTime;
            float spring = 1f + (1f - squishScale) * Mathf.Exp(-springDamping * time) * Mathf.Sin(springFrequency * time);
            playerVisual.localScale = baseScale * spring;
            yield return null;
        }

        playerVisual.localScale = baseScale;
    }

    private IEnumerator DamageFlashEffect()
    {
        for (int i = 0; i < blinkCount; i++)
        {
            if (playerRenderer != null)
            {
                playerRenderer.sharedMaterial.color = damageFlashColor;
            }
            yield return new WaitForSeconds(blinkInterval);
            if (playerRenderer != null)
            {
                playerRenderer.sharedMaterial.color = originalColor;
            }
            yield return new WaitForSeconds(blinkInterval);
        }
        flashCoroutine = null;
    }

    private IEnumerator HealthBarPulse()
    {
        Vector3 startScale = healthBarOriginalScale;
        Vector3 peakScale = healthBarOriginalScale * barPulseScale;
        float halfDuration = barPulseDuration * 0.5f;

        // Scale up
        float t = 0f;
        while (t < halfDuration)
        {
            t += Time.deltaTime;
            float progress = t / halfDuration;
            healthBarTransform.localScale = Vector3.Lerp(startScale, peakScale, progress);
            yield return null;
        }

        // Scale down
        t = 0f;
        while (t < halfDuration)
        {
            t += Time.deltaTime;
            float progress = t / halfDuration;
            healthBarTransform.localScale = Vector3.Lerp(peakScale, startScale, progress);
            yield return null;
        }

        healthBarTransform.localScale = startScale;
    }

    private IEnumerator InvincibilityCoroutine()
    {
        isInvincible = true;
        
        // Start a separate coroutine for the visual flash on damage
        flashCoroutine = StartCoroutine(DamageFlashEffect());

        // Wait for the duration of the invincibility period
        yield return new WaitForSeconds(invincibilityDuration);
        
        // Reset back to normal after the duration
        isInvincible = false;
        if (playerRenderer != null)
        {
            playerRenderer.sharedMaterial.color = originalColor;
        }
        invincibilityCoroutine = null;
    }

    /// <summary>
    /// Handles the visual pulse effect for the shield.
    /// </summary>
    private IEnumerator ShieldPulseEffect()
    {
        if (shieldVisual == null) yield break;

        Vector3 originalShieldScale = shieldVisual.transform.localScale;
        Vector3 pulseScale = originalShieldScale * shieldPulseScale;
        float halfDuration = shieldPulseDuration * 0.5f;

        // Scale up
        float t = 0f;
        while (t < halfDuration)
        {
            t += Time.deltaTime;
            float progress = t / halfDuration;
            shieldVisual.transform.localScale = Vector3.Lerp(originalShieldScale, pulseScale, progress);
            yield return null;
        }

        // Scale down
        t = 0f;
        while (t < halfDuration)
        {
            t += Time.deltaTime;
            float progress = t / halfDuration;
            shieldVisual.transform.localScale = Vector3.Lerp(pulseScale, originalShieldScale, progress);
            yield return null;
        }

        shieldVisual.transform.localScale = originalShieldScale;
        shieldPulseCoroutine = null;
    }

    /// <summary>
    /// Handles the visual flash effect when the shield takes damage.
    /// </summary>
    private IEnumerator ShieldHitEffect()
    {
        if (shieldRenderer == null) yield break;

        // Briefly change the color to the flash color
        shieldRenderer.sharedMaterial.color = shieldFlashColor;
        
        // Wait for the flash duration
        yield return new WaitForSeconds(shieldFlashDuration);

        // Reset the color back to the original
        shieldRenderer.sharedMaterial.color = originalShieldColor;

        shieldFlashCoroutine = null;
    }

    /// <summary>
    /// Handles the continuous color pulsing effect for the shield.
    /// </summary>
    private IEnumerator ShieldColorPulse()
    {
        if (shieldRenderer == null) yield break;
        
        while (currentShieldHealth > 0)
        {
            // Pulse towards the shieldPulseColor
            float t = Mathf.PingPong(Time.time * shieldPulseSpeed, 1);
            shieldRenderer.sharedMaterial.color = Color.Lerp(originalShieldColor, shieldPulseColor, t);
            yield return null;
        }

        // Reset to original color if the loop is broken
        shieldRenderer.sharedMaterial.color = originalShieldColor;
        shieldColorPulseCoroutine = null;
    }
}
