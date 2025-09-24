using UnityEngine;

public class Projectile : MonoBehaviour
{
    public float lifeTime = 5f;            // How long before the projectile destroys itself
    public GameObject hitEffectPrefab;     // Optional particle effect for impact
    public ParticleSystem bubbleTrail;     // Assign a Particle System prefab (bubbles)
    public float damage = 10f;             // How much damage the projectile does

    private void Start()
    {
        Destroy(gameObject, lifeTime);

        // Spawn bubble trail if assigned
        if (bubbleTrail != null)
        {
            ParticleSystem trailInstance = Instantiate(bubbleTrail, transform.position, transform.rotation, transform);
            trailInstance.Play();
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        // Step 1: Try to damage enemy
        EnemyHealth enemy = collision.collider.GetComponent<EnemyHealth>();
        if (enemy != null)
        {
            enemy.TakeDamage(damage);
        }

        // Step 2: Spawn hit effect
        if (hitEffectPrefab != null)
        {
            Instantiate(hitEffectPrefab, transform.position, Quaternion.identity);
        }

        // Step 3: Handle bubble trail cleanup
        if (bubbleTrail != null)
        {
            var trail = GetComponentInChildren<ParticleSystem>();
            if (trail != null)
            {
                trail.transform.parent = null;       // Detach
                Destroy(trail.gameObject, 2f);       // Let it fade
            }
        }

        // Step 4: Destroy projectile
        Destroy(gameObject);
    }
}
