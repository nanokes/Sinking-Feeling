using System;
using UnityEngine;

[Serializable]
public class PowerUpInteraction : Interaction
{
    public PowerUpType powerUpType = PowerUpType.Throw;
    public bool destroyOnPickup = true;

    private bool collected;

    public override void Interact(Player player)
    {
        // Prevent the same consumable pickup from being collected twice
        if (collected || player == null)
        {
            return;
        }

        if (destroyOnPickup)
        {
            collected = true;
        }

        // Create and equip the selected power-up
        PowerUp powerUp = PowerUp.Create(powerUpType);

        player.EquipPowerUp(powerUp);

        // Remove the pickup from the scene
        if (destroyOnPickup)
        {
            UnityEngine.Object.Destroy(owner.gameObject);
        }
    }
}