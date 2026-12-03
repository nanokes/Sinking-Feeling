using System;
using UnityEngine;

// Flips the object's tint each interact. Placeholder for levers, switches, etc.
[Serializable]
public class ToggleInteraction : Interaction
{
    public Color onColor = Color.yellow;

    public override void Interact(Player player)
    {
        if (owner.TryGetComponent(out SpriteRenderer sprite))
            sprite.color = sprite.color == onColor ? Color.white : onColor;
    }
}
