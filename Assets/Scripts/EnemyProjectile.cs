using UnityEngine;
using System.Collections;

[RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
public class EnemyProjectile : MonoBehaviour
{
    [Header("Settings")]
    public float speed = 15f;
    public float lifeTime = 5f;

    [Header("Effects")]
    public GameObject splashEffectPrefab;
    public GameObject trailEffectPrefab;

    [Header("Explosion Settings")]
    public float explosionRadius = 3f;
    public float directHitDamage = 50f;
    public float splashDamage = 20f;
    public LayerMask damageLayers;

    private Rigidbody rb;
    private GameObject activeTrail;
    private bool hasExploded = false;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = true;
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

    private void OnCollisionEnter(Collision collision)
    {
        if (hasExploded) return;
        
        // Use collision.gameObject.layer here
        if (((1 << collision.gameObject.layer) & damageLayers) != 0)
        {
            Explode(collision.collider);
        }
    }

    private void Explode(Collider hitObject)
    {
        hasExploded = true;

        PlayerHealth player = hitObject.GetComponent<PlayerHealth>();
        if (player != null)
        {
            player.TakeDamage(directHitDamage);
        }

        Collider[] hitColliders = Physics.OverlapSphere(transform.position, explosionRadius);
        foreach (Collider col in hitColliders)
        {
            PlayerHealth p = col.GetComponent<PlayerHealth>();
            if (p != null && p != player)
            {
                p.TakeDamage(splashDamage);
            }
        }

        SpawnSplash();
        DestroyProjectile();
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
    
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, explosionRadius);
    }
}