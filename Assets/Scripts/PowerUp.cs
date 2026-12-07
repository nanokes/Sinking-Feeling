using System;
using UnityEngine;

public enum PowerUpType
{
    Throw,
    Tether
}

[Serializable]
public abstract class PowerUp
{
    protected Player owner;

    public abstract PowerUpType Type { get; }

    // Create a power-up based on its type
    public static PowerUp Create(PowerUpType type) => type switch
    {
        PowerUpType.Throw => new ThrowPowerUp(),
        PowerUpType.Tether => new TetherPowerUp(),
        _ => throw new ArgumentOutOfRangeException(nameof(type))
    };

    // Called when a player obtains the power-up
    public virtual void Equip(Player player)
    {
        owner = player;
    }

    // Determine if the ability can currently be used
    public virtual bool CanUse()
    {
        return owner != null;
    }

    // Activate the power-up's ability
    public abstract void Use();

    // Called every frame while equipped
    public virtual void Tick() { }

    // Called every physics step while equipped
    public virtual void FixedTick() { }

    // Called when the player loses or replaces the power-up
    public virtual void Unequip()
    {
        owner = null;
    }
}