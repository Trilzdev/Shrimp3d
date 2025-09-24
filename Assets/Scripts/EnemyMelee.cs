using UnityEngine;
using System.Collections;

[RequireComponent(typeof(CharacterController))]
public class EnemyMelee : EnemyBase
{
    [Header("Detection")]
    public float detectionRange = 15f;

    [Header("Return to Origin")]
    public float returnToOriginDelay = 5f;
    private float returnTimer = 0f;

    [Header("Ram VFX")]
    public ParticleSystem ramEffect;

    [Header("Reposition Settings")]
    public float repositionDistance = 4f;
    public float repositionSpeed = 4f;
    private bool isRepositioning = false;

    [Header("Melee Attack")]
    public float attackCooldown = 1.5f;
    public int damage = 10;

    [Header("Movement Inertia")]
    public float acceleration = 8f;
    public float deceleration = 6f;
    private Vector3 currentVelocity;

    [Header("Ram Attack")]
    public float attackRange = 3f;
    public float ramForce = 12f;
    public float windupTime = 0.6f;
    public float ramDuration = 0.8f;
    [Range(0f, 1f)] public float verticalWeight = 1f;

    [Header("Push Back")]
    public float pushBackForce = 5f;

    [Header("Animator")]
    public Animator animator;

    private bool isWindingUp = false;
    private bool isRamming = false;
    private float ramTimer = 0f;
    private Vector3 ramDirection;
    private float lastAttackTime;

    private PlayerFlyingMovement playerMovement;

    protected override void Start()
    {
        base.Start();
        if (player != null)
        {
            playerMovement = player.GetComponent<PlayerFlyingMovement>();
        }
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

        if (!isRamming && !isWindingUp && !isRepositioning)
        {
            if (distance < repositionDistance)
            {
                isRepositioning = true;
            }
            else
            {
                ChasePlayer(distance);
            }
        }
        else if (isRepositioning)
        {
            RepositionAway();
        }
        else if (isWindingUp)
        {
            Windup();
        }
        else if (isRamming)
        {
            PerformRam();
        }
    }

    private void ChasePlayer(float distance)
    {
        Vector3 desiredVelocity = Vector3.zero;
        if (distance > stoppingDistance)
        {
            Vector3 dir = (player.position - transform.position).normalized;
            desiredVelocity = dir * speed;
        }

        currentVelocity = Vector3.MoveTowards(
            currentVelocity,
            desiredVelocity,
            ((desiredVelocity.magnitude > currentVelocity.magnitude) ? acceleration : deceleration) * Time.deltaTime
        );

        controller.Move(currentVelocity * Time.deltaTime);

        Vector3 lookDir = player.position - transform.position;
        lookDir.y = 0f;
        if (lookDir.sqrMagnitude > 0.01f)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation,
                Quaternion.LookRotation(lookDir),
                rotationSpeed * Time.deltaTime);
        }

        if (animator != null)
        {
            animator.SetBool("isWalking", currentVelocity.magnitude > 0.1f);
            animator.SetBool("isRamming", false);
            animator.SetBool("isWindup", false);
        }

        if (distance <= attackRange && Time.time >= lastAttackTime + attackCooldown)
        {
            lastAttackTime = Time.time;
            StartCoroutine(RamAttack());
        }
    }

    private void RepositionAway()
    {
        Vector3 dirAway = (transform.position - player.position).normalized;
        Vector3 desiredVelocity = dirAway * repositionSpeed;

        currentVelocity = Vector3.MoveTowards(
            currentVelocity,
            desiredVelocity,
            ((desiredVelocity.magnitude > currentVelocity.magnitude) ? acceleration : deceleration) * Time.deltaTime
        );

        controller.Move(currentVelocity * Time.deltaTime);

        Vector3 lookDir = player.position - transform.position;
        if (lookDir.sqrMagnitude > 0.01f)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation,
                Quaternion.LookRotation(lookDir),
                rotationSpeed * Time.deltaTime);
        }

        if (animator != null)
        {
            animator.SetBool("isWalking", true);
            animator.SetBool("isRamming", false);
            animator.SetBool("isWindup", false);
        }

        if (Vector3.Distance(transform.position, player.position) >= repositionDistance)
        {
            isRepositioning = false;
        }
    }

    private void Windup()
    {
        currentVelocity = Vector3.MoveTowards(currentVelocity, Vector3.zero, deceleration * Time.deltaTime);
        controller.Move(currentVelocity * Time.deltaTime);

        if (player != null)
        {
            Vector3 lookDir = (player.position - transform.position).normalized;
            if (lookDir.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.LookRotation(lookDir),
                    rotationSpeed * Time.deltaTime);
            }
        }

        if (animator != null)
        {
            animator.SetBool("isWindup", true);
            animator.SetBool("isWalking", false);
            animator.SetBool("isRamming", false);
        }
    }

    private void PerformRam()
    {
        ramTimer += Time.deltaTime;
        controller.Move(ramDirection * ramForce * Time.deltaTime);

        if (ramDirection.sqrMagnitude > 0.01f)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation,
                Quaternion.LookRotation(ramDirection),
                rotationSpeed * Time.deltaTime);
        }

        if (animator != null)
        {
            animator.SetBool("isRamming", true);
            animator.SetBool("isWalking", false);
            animator.SetBool("isWindup", false);
        }

        if (ramTimer >= ramDuration)
        {
            isRamming = false;
            ramTimer = 0f;

            if (ramEffect != null && ramEffect.isPlaying)
                ramEffect.Stop();
        }
    }

    private IEnumerator RamAttack()
    {
        isWindingUp = true;
        yield return new WaitForSeconds(windupTime);

        if (player != null)
        {
            Vector3 fullDir = player.position - transform.position;
            fullDir.y *= verticalWeight;
            ramDirection = fullDir.normalized;
        }
        else
        {
            ramDirection = transform.forward;
        }

        isWindingUp = false;
        isRamming = true;
        ramTimer = 0f;

        // ⭐ FIXED: Start particles right when the ram begins
        if (ramEffect != null)
            ramEffect.Play();
    }

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (isRamming && hit.transform == player)
        {
            if (playerHealth != null)
            {
                playerHealth.TakeDamage(damage);
            }
            
            if (playerMovement != null)
            {
                Vector3 pushDir = ramDirection.normalized;
                playerMovement.ApplyKnockback(pushDir, pushBackForce);
            }

            isRamming = false;
            ramTimer = 0f;
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, stoppingDistance);
        
        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(transform.position, detectionRange);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}