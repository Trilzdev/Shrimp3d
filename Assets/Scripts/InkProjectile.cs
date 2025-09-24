using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
public class InkProjectile : MonoBehaviour
{
    [Header("Settings")]
    public float speed = 15f;
    public float lifeTime = 5f;
    // ⭐ NEW: Damage value for the projectile
    public int damage = 10;

    [Header("Effects")]
    public GameObject splashEffectPrefab;   // Shown on hit
    public GameObject trailEffectPrefab;    // Optional particle trail

    private Rigidbody rb;
    private GameObject activeTrail;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.isKinematic = false;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
    }

    private void Start()
    {
        if (trailEffectPrefab != null)
        {
            activeTrail = Instantiate(trailEffectPrefab, transform.position, Quaternion.identity, transform);
        }
        Destroy(gameObject, lifeTime);
    }

    public void SetDirection(Vector3 dir)
    {
        rb.linearVelocity = dir.normalized * speed;
    }

    private void OnTriggerEnter(Collider other)
    {
        // Ignore triggers on self
        if (other.isTrigger) return;

        // Player hit
        if (other.CompareTag("Player"))
        {
            // ⭐ NEW: Cause damage to the player's health
            PlayerHealth playerHealth = other.GetComponent<PlayerHealth>();
            if (playerHealth != null)
            {
                playerHealth.TakeDamage(damage);
            }

            // Get the BlindnessArea script from the player's GameObject
            BlindnessArea blindnessArea = other.GetComponent<BlindnessArea>();
            if (blindnessArea != null)
            {
                blindnessArea.TriggerBlindness();
            }

            SpawnSplash();
            DestroyProjectile();
        }
        else
        {
            // Hit wall, floor, environment, etc.
            SpawnSplash();
            DestroyProjectile();
        }
    }

    private void SpawnSplash()
    {
        if (splashEffectPrefab != null)
        {
            GameObject splash = Instantiate(splashEffectPrefab, transform.position, Quaternion.identity);
            Destroy(splash, 2f);
        }
    }

    private void DestroyProjectile()
    {
        if (activeTrail != null)
        {
            activeTrail.transform.parent = null;
            var ps = activeTrail.GetComponent<ParticleSystem>();
            if (ps != null) ps.Stop();
            Destroy(activeTrail, 2f);
        }

        Destroy(gameObject);
    }
}