using UnityEngine;

/// <summary>
/// A specific pickup item that adds a shield to the player.
/// This script inherits from the BasePickup class.
/// </summary>
public class ShieldPickup : BasePickup
{
    [Header("Shield Pickup Settings")]
    [Tooltip("The amount of shield health this pickup provides.")]
    public float shieldHealthAmount = 50f;

    /// <summary>
    /// The implementation of the abstract OnPickup method from the base class.
    /// This is where the specific shield health-related logic is added.
    /// </summary>
    /// <param name="player">The GameObject of the player that collected the item.</param>
    protected override void OnPickup(GameObject player)
    {
        // Get the PlayerHealth component from the player
        PlayerHealth playerHealth = player.GetComponent<PlayerHealth>();

        // If the player has a PlayerHealth component, add the shield health
        if (playerHealth != null)
        {
            playerHealth.AddShield(shieldHealthAmount);
        }
    }
}
