using System;
using UnityEngine;

[Serializable]
public class ThrowPowerUp : PowerUp
{
    public float throwForce = 10f;

    public override PowerUpType Type => PowerUpType.Throw;

    public override void Equip(Player player)
    {
        base.Equip(player);

        Debug.Log(player.name + " gained the Throw ability.");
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

        Debug.Log(owner.name + " used the Throw ability.");

        // TODO: Implement throwing mechanics
    }

    public override void Unequip()
    {
        if (owner != null)
        {
            Debug.Log(owner.name + " lost the Throw ability.");
        }

        base.Unequip();
    }
}