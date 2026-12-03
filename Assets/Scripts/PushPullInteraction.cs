using System;
using System.Collections;
using UnityEngine;

// Grab with Interact, then push or pull by walking. Interact again (or walking out of range) lets go.
// The object needs a Dynamic Rigidbody2D (one is added if missing) and its own Collider2D for its body.
[Serializable]
public class PushPullInteraction : Interaction
{
    public float holdSpeedMultiplier = 0.5f;

    private Rigidbody2D rb;
    private Collider2D body;
    private SpriteRenderer sprite;
    private Color originalColor;
    private Player holder;
    private FixedJoint2D anchor;
    private Coroutine snapping;

    // Not held: can still fall, but walking into it won't shove it.
    const RigidbodyConstraints2D Locked = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezeRotation;
    const RigidbodyConstraints2D Free = RigidbodyConstraints2D.FreezeRotation;

    public override void Init(Interactable owner)
    {
        base.Init(owner);
        if (!owner.TryGetComponent(out rb)) rb = owner.gameObject.AddComponent<Rigidbody2D>();
        rb.constraints = Locked;
        body = owner.GetComponent<Collider2D>(); // the object's own collider, not the child zones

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

    public override void Stop()
    {
        Release(); // never leave a player stuck slow/unable to jump
    }

    void Grab(Player player)
    {
        holder = player;
        player.speedMultiplier = 0f; // no walking while sliding into place
        player.canJump = false;
        if (sprite != null && player.TryGetComponent(out SpriteRenderer playerSprite)) sprite.color = playerSprite.color;

        snapping = owner.StartCoroutine(SlideBesideThenAnchor(player));
    }

    // Moves the player flush against whichever side of the box they're on, then anchors the box to them.
    // Swap the walk loop for an animation later; the anchoring at the end stays the same.
    IEnumerator SlideBesideThenAnchor(Player player)
    {
        Rigidbody2D playerRb = player.GetComponent<Rigidbody2D>();
        Bounds playerBounds = player.GetComponent<Collider2D>().bounds;

        float targetCenterX = playerBounds.center.x < body.bounds.center.x
            ? body.bounds.min.x - playerBounds.extents.x
            : body.bounds.max.x + playerBounds.extents.x;

        float x = playerRb.position.x;
        float endX = x + (targetCenterX - playerBounds.center.x);

        // Walk there at the player's normal movement speed
        while (x != endX)
        {
            x = Mathf.MoveTowards(x, endX, player.speed * Time.fixedDeltaTime);
            playerRb.MovePosition(new Vector2(x, playerRb.position.y));
            yield return new WaitForFixedUpdate();
        }

        // Anchor at the now-flush offset: walking toward the box pushes, away pulls
        rb.constraints = Free;
        anchor = owner.gameObject.AddComponent<FixedJoint2D>();
        anchor.connectedBody = playerRb;
        anchor.frequency = 0f; // fully stiff, no spring

        player.speedMultiplier = holdSpeedMultiplier;
        snapping = null;
    }

    void Release()
    {
        if (holder == null) return;
        if (snapping != null) owner.StopCoroutine(snapping);
        snapping = null;

        holder.speedMultiplier = 1f;
        holder.canJump = true;
        holder = null;

        if (anchor != null) UnityEngine.Object.Destroy(anchor);
        anchor = null;
        rb.constraints = Locked;
        if (sprite != null) sprite.color = originalColor;
    }
}
