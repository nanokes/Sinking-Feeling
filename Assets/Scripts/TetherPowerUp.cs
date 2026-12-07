using System;
using UnityEngine;

[Serializable]
public class TetherPowerUp : PowerUp
{
    public override PowerUpType Type => PowerUpType.Tether;

    public override void Equip(Player player)
    {
        base.Equip(player);

        Debug.Log(player.name + " gained the Tether ability.");
    }

    public override bool CanUse()
    {
        return base.CanUse() && !owner.moveLocked;
    }

    public override void Use()
    {
        if (!CanUse())
        {
            return;
        }

        Debug.Log(owner.name + " used the Tether ability.");

        // TODO: Implement tethering mechanics
    }

    public override void Unequip()
    {
        if (owner != null)
        {
            Debug.Log(owner.name + " lost the Tether ability.");
        }

        // TODO: Remove any active tether

        base.Unequip();
    }
}