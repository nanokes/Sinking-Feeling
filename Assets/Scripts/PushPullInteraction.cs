using System;
using UnityEngine;

// Grab with Interact, then push or pull by walking. Interact again (or walking out of range) lets go.
// The object needs a Dynamic Rigidbody2D; one is added if missing.
[Serializable]
public class PushPullInteraction : Interaction
{
    public float holdSpeedMultiplier = 0.5f;

    private Rigidbody2D rb;
    private SpriteRenderer sprite;
    private Color originalColor;
    private Player holder;

    // Not held: can still fall, but walking into it won't shove it.
    const RigidbodyConstraints2D Locked = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezeRotation;
    const RigidbodyConstraints2D Free = RigidbodyConstraints2D.FreezeRotation;

    public override void Init(Interactable owner)
    {
        base.Init(owner);
        if (!owner.TryGetComponent(out rb)) rb = owner.gameObject.AddComponent<Rigidbody2D>();
        rb.constraints = Locked;

        if (owner.TryGetComponent(out sprite)) originalColor = sprite.color;
    }

    public override void Interact(Player player)
    {
        if (holder == player) Release();
        else if (holder == null) Grab(player); // the other player can't steal it mid-push
    }

    public override void FocusLost(Player player)
    {
        if (holder == player) Release();
    }

    public override void FixedTick()
    {
        // Match the holder's horizontal speed: walking toward the box pushes it, away pulls it.
        if (holder != null) rb.linearVelocity = new Vector2(holder.Velocity.x, rb.linearVelocity.y);
    }

    public override void Stop()
    {
        Release(); // never leave a player stuck slow/unable to jump
    }

    void Grab(Player player)
    {
        holder = player;
        player.speedMultiplier = holdSpeedMultiplier;
        player.canJump = false;
        rb.constraints = Free;
        if (sprite != null && player.TryGetComponent(out SpriteRenderer playerSprite)) sprite.color = playerSprite.color;
    }

    void Release()
    {
        if (holder == null) return;
        holder.speedMultiplier = 1f;
        holder.canJump = true;
        holder = null;
        rb.constraints = Locked;
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        if (sprite != null) sprite.color = originalColor;
    }
}
