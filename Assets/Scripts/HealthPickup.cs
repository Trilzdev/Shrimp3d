using UnityEngine;

/// <summary>
/// A specific pickup item that heals the player.
/// This script inherits from the BasePickup class.
/// </summary>
public class HealthPickup : BasePickup
{
    [Header("Health Pickup Settings")]
    [Tooltip("The amount of health this pickup provides.")]
    public float healAmount = 25f;

    /// <summary>
    /// The implementation of the abstract OnPickup method from the base class.
    /// This is where the specific health-related logic is added.
    /// </summary>
    /// <param name="player">The GameObject of the player that collected the item.</param>
    protected override void OnPickup(GameObject player)
    {
        // Get the PlayerHealth component from the player
        PlayerHealth playerHealth = player.GetComponent<PlayerHealth>();

        // If the player has a PlayerHealth component, heal them
        if (playerHealth != null)
        {
            playerHealth.Heal(healAmount);
        }
    }
}
