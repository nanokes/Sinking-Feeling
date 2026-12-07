using System;
using UnityEngine;

// One entry per Interaction strategy, so it can be picked from a dropdown on Interactable.
public enum InteractionType
{
    Toggle,
    PushPull,
    PowerUp
}

// Strategy for what an Interactable does. Add a new kind by subclassing this and adding it to the enum + Create.
[Serializable]
public abstract class Interaction
{
    protected Interactable owner;

    public static Interaction Create(InteractionType type) => type switch
    {
        InteractionType.PushPull => new PushPullInteraction(),
        InteractionType.PowerUp => new PowerUpInteraction(),
        _ => new ToggleInteraction(),
    };

    public virtual void Init(Interactable owner)
    {
        this.owner = owner;
    }

    public abstract void Interact(Player player);

    // Runs every physics step, from the Interactable's FixedUpdate.
    public virtual void FixedTick() { }

    // The player walked or fell out of range of this object.
    public virtual void FocusLost(Player player) { }

    // The object was disabled or destroyed: undo anything still applied to a player.
    public virtual void Stop() { }
}