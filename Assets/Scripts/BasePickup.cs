using UnityEngine;

/// <summary>
/// A base class for all pickup items in the game.
/// Handles detection, effects, and self-destruction.
/// </summary>
public abstract class BasePickup : MonoBehaviour
{
    [Header("Base Pickup Settings")]
    [Tooltip("The particle effect to play when the item is collected.")]
    public GameObject pickupEffect;

    [Header("Attraction Settings")]
    [Tooltip("The distance at which the pickup will start moving towards the player.")]
    public float attractionDistance = 3f;
    [Tooltip("The speed at which the pickup moves towards the player.")]
    public float attractionSpeed = 10f;

    private Transform playerTransform;
    private bool isAttracted = false;

    // Use a trigger collider for the pickup
    protected virtual void OnTriggerEnter(Collider other)
    {
        // Check if the collided object is the player
        if (other.CompareTag("Player"))
        {
            playerTransform = other.transform;
            // The attraction starts here
            isAttracted = true;
        }
    }

    // Update is called once per frame
    private void Update()
    {
        if (isAttracted && playerTransform != null)
        {
            // Move the pickup towards the player
            transform.position = Vector3.MoveTowards(transform.position, playerTransform.position, attractionSpeed * Time.deltaTime);

            // If the pickup is close enough, it has been "collected"
            if (Vector3.Distance(transform.position, playerTransform.position) < 0.5f)
            {
                // This is the collection logic
                OnPickup(playerTransform.gameObject);
                SpawnEffect();
                Destroy(gameObject);
            }
        }
    }

    /// <summary>
    /// This method is called when the pickup is collected.
    /// Derived classes must implement this to define what happens.
    /// </summary>
    /// <param name="player">The GameObject of the player that collected the item.</param>
    protected abstract void OnPickup(GameObject player);

    /// <summary>
    /// Spawns the visual pickup effect and schedules it for destruction.
    /// </summary>
    private void SpawnEffect()
    {
        if (pickupEffect != null)
        {
            GameObject effect = Instantiate(pickupEffect, transform.position, Quaternion.identity);
            Destroy(effect, 2f);
        }
    }
}
