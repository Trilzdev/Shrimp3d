using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class PlayerShooting : MonoBehaviour
{
    [Header("Shooting Settings")]
    public GameObject projectilePrefab;   // Assign your projectile prefab
    public Transform firePoint;           // Where bullets spawn
    public float projectileSpeed = 40f;   // How fast bullets move
    public float fireRate = 0.25f;        // Time between shots
    public bool autoFire = false;         // Hold button for continuous fire
    public float maxAimDistance = 100f;   // How far the raycast checks

    [Header("AOE Attack")]
    [Tooltip("The radius of the Area of Effect attack.")]
    public float aoeRadius = 5f;
    [Tooltip("The amount of damage the AOE attack deals.")]
    public float aoeDamage = 50f;
    [Tooltip("The cooldown time in seconds between AOE attacks.")]
    public float aoeCooldown = 5f;
    [Tooltip("The visual effect that will play when the AOE attack is used.")]
    public ParticleSystem aoeEffect;

    [Header("References")]
    public Camera playerCamera;           // The camera used for aiming

    [Header("Effects")]
    public AudioSource shootSound;
    public ParticleSystem muzzleFlash;

    private float nextFireTime = 0f;
    private float nextAoeTime = 0f;

    void Update()
    {
        bool firePressed = autoFire ? Input.GetButton("Fire1") : Input.GetButtonDown("Fire1");
        bool aoePressed = Input.GetButtonDown("Fire2");

        if (firePressed && Time.time >= nextFireTime)
        {
            Shoot();
            nextFireTime = Time.time + fireRate;
        }

        if (aoePressed && Time.time >= nextAoeTime)
        {
            AoeAttack();
            nextAoeTime = Time.time + aoeCooldown;
        }
    }

    void Shoot()
    {
        if (projectilePrefab == null || firePoint == null || playerCamera == null)
        {
            Debug.LogWarning("PlayerShooting: Missing projectilePrefab, firePoint, or playerCamera!");
            return;
        }

        // Step 1. Compute where the camera is aiming
        Vector3 aimPoint;
        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);

        if (Physics.Raycast(ray, out RaycastHit hit, maxAimDistance))
        {
            aimPoint = hit.point; // We hit something
        }
        else
        {
            aimPoint = playerCamera.transform.position + playerCamera.transform.forward * maxAimDistance; // Aim far ahead
        }

        // Optional: clamp minimum shoot distance so close walls don't cause crazy back angles
        float minShootDistance = 1f;
        if (Vector3.Distance(firePoint.position, aimPoint) < minShootDistance)
        {
            aimPoint = firePoint.position + playerCamera.transform.forward * minShootDistance;
        }

        // Step 2. Compute safe shoot direction from the fire point
        Vector3 shootDirection = (aimPoint - firePoint.position).normalized;

        // Step 3. Spawn the projectile at the fire point
        GameObject projectile = Instantiate(projectilePrefab, firePoint.position, Quaternion.LookRotation(shootDirection));

        // Step 4. Apply velocity if Rigidbody exists
        Rigidbody rb = projectile.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = shootDirection * projectileSpeed;
        }

        // Step 5. Effects
        if (shootSound != null) shootSound.Play();
        if (muzzleFlash != null) muzzleFlash.Play();
    }

    /// <summary>
    /// Executes an Area of Effect attack.
    /// </summary>
    void AoeAttack()
    {
        // Play the AOE visual effect
        if (aoeEffect != null)
        {
            aoeEffect.Play();
        }

        // Find all colliders within the specified radius
        Collider[] hitColliders = Physics.OverlapSphere(transform.position, aoeRadius);

        // Iterate through all found colliders
        foreach (var hitCollider in hitColliders)
        {
            // Check if the collider belongs to an enemy
            EnemyHealth enemyHealth = hitCollider.GetComponent<EnemyHealth>();
            if (enemyHealth != null)
            {
                // Deal damage to the enemy
                enemyHealth.TakeDamage(aoeDamage);
                Debug.Log($"AOE Attack hit {hitCollider.name} for {aoeDamage} damage.");
            }
        }
    }

    // (Optional) Draw gizmos to visualize aiming rays and AOE radius in Scene view
    void OnDrawGizmosSelected()
    {
        if (playerCamera != null)
        {
            Gizmos.color = Color.cyan;
            Vector3 origin = playerCamera.transform.position;
            Vector3 dir = playerCamera.transform.forward * maxAimDistance;
            Gizmos.DrawRay(origin, dir);
        }
        
        // Draw the AOE attack radius
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, aoeRadius);
    }
}
