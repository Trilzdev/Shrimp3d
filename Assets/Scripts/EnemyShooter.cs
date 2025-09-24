using UnityEngine;
using System.Collections;

[RequireComponent(typeof(CharacterController))]
public class EnemyShooter : EnemyBase
{
    [Header("Detection")]
    public float detectionRange = 15f;

    [Header("Shooting Settings")]
    public GameObject inkProjectilePrefab;
    public Transform shootPoint;
    public float shootRange = 10f;
    public float shootCooldown = 2f;

    [Header("Return to Origin")]
    public float returnToOriginDelay = 5f;
    private float returnTimer = 0f;

    [Header("Hover/Swim Movement")]
    public float hoverRadius = 5f;
    public float hoverHeight = 2f;
    public float hoverSpeed = 2f;
    public float moveLerpSpeed = 3f;

    [Header("Animator (Optional)")]
    public Animator animator;

    private float lastShootTime;
    private float hoverAngle;

    protected override void Start()
    {
        base.Start();
        hoverAngle = Random.Range(0f, 360f);
    }

    protected override void Update()
    {
        if (player == null) return;

        float distance = Vector3.Distance(transform.position, player.position);

        if (distance > detectionRange)
        {
            if (!isReturningToOrigin)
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
        
        hoverAngle += hoverSpeed * Time.deltaTime;
        if (hoverAngle > 360f) hoverAngle -= 360f;

        Vector3 orbitOffset = new Vector3(Mathf.Cos(hoverAngle), 0, Mathf.Sin(hoverAngle)) * hoverRadius;

        float noiseX = (Mathf.PerlinNoise(Time.time * 0.5f, 0f) - 0.5f) * 2f;
        float noiseY = (Mathf.PerlinNoise(0f, Time.time * 0.5f) - 0.5f) * 2f;
        float noiseZ = (Mathf.PerlinNoise(Time.time * 0.5f, Time.time * 0.5f) - 0.5f) * 2f;

        Vector3 randomOffset = new Vector3(noiseX, noiseY, noiseZ) * 2f;

        Vector3 targetPos = player.position + orbitOffset + randomOffset + Vector3.up * hoverHeight;

        Vector3 move = targetPos - transform.position;
        controller.Move(move.normalized * Mathf.Min(move.magnitude, moveLerpSpeed) * Time.deltaTime);

        Vector3 lookDir = (player.position - transform.position).normalized;
        if (lookDir.sqrMagnitude > 0.01f)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookDir), rotationSpeed * Time.deltaTime);
        }

        if (distance <= shootRange && Time.time >= lastShootTime + shootCooldown)
        {
            lastShootTime = Time.time;
            Vector3 aimDir = (player.position - shootPoint.position).normalized;
            ShootInk(aimDir);
        }

        if (animator != null)
        {
            animator.SetBool("isShooting", (Time.time < lastShootTime + 0.3f));
            animator.SetFloat("MoveSpeed", controller.velocity.magnitude);
        }
    }

    private void ShootInk(Vector3 direction)
    {
        if (inkProjectilePrefab == null) return;

        GameObject ink = Instantiate(inkProjectilePrefab, shootPoint.position, Quaternion.identity);
        InkProjectile inkScript = ink.GetComponent<InkProjectile>();

        if (inkScript != null)
        {
            inkScript.SetDirection(direction);
        }
    }
}