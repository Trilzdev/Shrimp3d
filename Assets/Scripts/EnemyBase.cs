using UnityEngine;
using System.Collections;

public class EnemyBase : MonoBehaviour
{
    [Header("Enemy Base Stats")]
    public float speed = 5f;
    public float rotationSpeed = 5f;
    public float stoppingDistance = 2f;
    
    // Store original position
    private Vector3 originalPosition;
    
    // Flag to control return behavior
    protected bool isReturningToOrigin = false;

    // References
    protected CharacterController controller;
    protected Transform player;
    protected PlayerHealth playerHealth;

    protected virtual void Awake()
    {
        controller = GetComponent<CharacterController>();
        originalPosition = transform.position;
    }
    
    protected virtual void Start()
    {
        player = GameObject.FindGameObjectWithTag("Player")?.transform;
        playerHealth = player?.GetComponent<PlayerHealth>();
    }
    
    protected virtual void Update()
    {
        // This is left intentionally empty to allow specific enemy types to define their own behavior.
    }
    
    protected virtual void FollowPlayer()
    {
        Vector3 toPlayer = player.position - transform.position;
        float distance = toPlayer.magnitude;

        if (distance > stoppingDistance)
        {
            controller.Move(toPlayer.normalized * speed * Time.deltaTime);
        }

        Vector3 lookDir = toPlayer;
        lookDir.y = 0f;
        if (lookDir.sqrMagnitude > 0.01f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(lookDir);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }
    }
    
    protected void ReturnToOrigin()
    {
        Vector3 toOrigin = originalPosition - transform.position;
        if (toOrigin.magnitude > 0.1f) 
        {
            Vector3 move = toOrigin.normalized * speed * Time.deltaTime;
            controller.Move(move);

            // ⭐ THE FIX: Flatten the rotation vector to prevent tilting
            Vector3 lookDir = toOrigin.normalized;
            lookDir.y = 0f;
            
            // Only rotate if there's a horizontal direction to look at
            if (lookDir.sqrMagnitude > 0.01f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(lookDir);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
            }
        }
        else
        {
            isReturningToOrigin = false; 
            transform.position = originalPosition;
        }
    }
}