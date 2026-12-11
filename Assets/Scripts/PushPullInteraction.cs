using System;
using UnityEngine;

// Grab with Interact, then walk to push or pull. One holder per side, so two players can work a box together.
// You let go when you press Interact again, fall, get separated from the box, the box falls,
// or the other player grabs your side (you swap places).
// No joint: FixedJoint2D is a spring and stretches/oscillates. Instead the box sets its own velocity from the
// holders' input and drives each holder's horizontal velocity to stay flush against its side.
// The object needs a Dynamic Rigidbody2D (one is added if missing) and its own Collider2D for its body.
[Serializable]
public class PushPullInteraction : Interaction
{
    [Tooltip("Fraction of the player's normal speed while holding")]
    public float holdSpeedMultiplier = 0.3f;

    [Tooltip("Let go when the player or the box falls faster than this")]
    public float fallReleaseSpeed = 2f;

    [Tooltip("Furthest a player's side can be from the box's side to grab, and how far apart before letting go")]
    public float breakDistance = 1f;

    const float FlushTolerance = 0.05f;

    private Rigidbody2D rb;
    private Collider2D body;
    private SpriteRenderer sprite;
    private Color originalColor;
    private Player left;  // holding the box's left side
    private Player right; // holding the box's right side

    // Used by ThrowPowerUp to check if the box is currently being held.
    public bool IsHeld => left != null || right != null;

    // Not held: can still fall, but walking into it won't shove it.
    const RigidbodyConstraints2D Locked = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezeRotation;
    const RigidbodyConstraints2D Free = RigidbodyConstraints2D.FreezeRotation;

    public override void Init(Interactable owner)
    {
        base.Init(owner);
        if (!owner.TryGetComponent(out rb)) rb = owner.gameObject.AddComponent<Rigidbody2D>();
        rb.constraints = Locked;
        // Must match the players' Interpolate, or the gap to a holder looks wider/narrower with speed
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        body = owner.GetComponent<Collider2D>(); // the object's own collider, not the child zones

        if (owner.TryGetComponent(out sprite)) originalColor = sprite.color;
    }

    public override void Interact(Player player)
    {
        // Prevent players from grabbing the box while it is being carried or thrown.
        if (ThrowPowerUp.IsBusy(rb)) return;

        if (player == left || player == right)
        {
            Release(player);
            return;
        }

        // Already holding something else, mid-air, standing on top, too far, or the box is falling
        bool onLeft = OnLeft(player);
        if (player.moveLocked || !player.IsGrounded) return;
        if (player.GetComponent<Collider2D>().bounds.min.y > body.bounds.max.y - FlushTolerance) return;
        if (Mathf.Abs(Gap(player, onLeft)) > breakDistance) return;
        if (rb.linearVelocity.y < -fallReleaseSpeed) return;

        // The other player already holds this side: take their spot, they get yours
        Player current = onLeft ? left : right;
        if (current != null)
        {
            SwapX(current, player);
            Release(current);
        }

        if (onLeft) left = player;
        else right = player;

        player.moveLocked = true;
        Tint();
    }

    public override void FocusLost(Player player)
    {
        Release(player);
    }

    public override void Stop()
    {
        // Never leave a player stuck locked
        Release(left);
        Release(right);
    }

    public override void FixedTick()
    {
        // Let ThrowPowerUp control the box's physics while it is being carried or thrown.
        if (ThrowPowerUp.IsBusy(rb)) return;

        if (left == null && right == null) return;

        bool boxFalling = rb.linearVelocity.y < -fallReleaseSpeed;
        if (left != null && ShouldLetGo(left, true, boxFalling)) Release(left);
        if (right != null && ShouldLetGo(right, false, boxFalling)) Release(right);
        if (left == null && right == null) return;

        // Holders still sliding into place don't move the box yet. Pushing together isn't faster;
        // pushing against each other cancels out.
        float boxSpeed = Effort(left, true) + Effort(right, false);
        float max = Mathf.Max(MaxSpeed(left), MaxSpeed(right));
        boxSpeed = Mathf.Clamp(boxSpeed, -max, max);
        // Frozen on X unless someone is actually moving it, so a player bumping it can't shove it
        rb.constraints = boxSpeed == 0f ? Locked : Free;
        rb.linearVelocity = new Vector2(boxSpeed, rb.linearVelocity.y);

        if (left != null) Follow(left, true, boxSpeed);
        if (right != null) Follow(right, false, boxSpeed);
    }

    bool ShouldLetGo(Player player, bool onLeft, bool boxFalling)
    {
        return boxFalling
            || player.GetComponent<Rigidbody2D>().linearVelocity.y < -fallReleaseSpeed
            || Mathf.Abs(Gap(player, onLeft)) > breakDistance;
    }

    float Effort(Player player, bool onLeft)
    {
        if (player == null || Mathf.Abs(Gap(player, onLeft)) > FlushTolerance) return 0f;
        return player.MoveInput * MaxSpeed(player);
    }

    float MaxSpeed(Player player) => player == null ? 0f : player.speed * holdSpeedMultiplier;

    // Moves with the box, plus whatever closes the gap to its side (this is also the slide-in on grab,
    // at normal walking speed). Any velocity the player had when grabbing is overwritten here.
    void Follow(Player player, bool onLeft, float boxSpeed)
    {
        Rigidbody2D playerRb = player.GetComponent<Rigidbody2D>();
        float catchUp = Mathf.Clamp(Gap(player, onLeft) / Time.fixedDeltaTime, -player.speed, player.speed);
        playerRb.linearVelocity = new Vector2(boxSpeed + catchUp, playerRb.linearVelocity.y);
    }

    // How far the player must move on X to sit just beside the given side of the box. It stops a contact
    // offset short of touching: the box moves by its own velocity, and contact would make them shove each other.
    float Gap(Player player, bool onLeft)
    {
        Bounds p = player.GetComponent<Collider2D>().bounds;
        float skin = 2f * Physics2D.defaultContactOffset;
        float target = onLeft ? body.bounds.min.x - p.extents.x - skin : body.bounds.max.x + p.extents.x + skin;
        return target - p.center.x;
    }

    bool OnLeft(Player player) => player.GetComponent<Collider2D>().bounds.center.x < body.bounds.center.x;

    static void SwapX(Player a, Player b)
    {
        Rigidbody2D ra = a.GetComponent<Rigidbody2D>();
        Rigidbody2D rbb = b.GetComponent<Rigidbody2D>();
        float x = ra.position.x;
        ra.position = new Vector2(rbb.position.x, ra.position.y);
        rbb.position = new Vector2(x, rbb.position.y);
    }

    void Release(Player player)
    {
        if (player == null || (player != left && player != right)) return;

        if (player == left) left = null;
        else right = null;
        player.moveLocked = false;

        // Do not freeze the box's horizontal movement while it is being thrown.
        if (left == null && right == null && !ThrowPowerUp.IsBusy(rb))
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            rb.constraints = Locked;
        }
        Tint();
    }

    // Box shows a holder's colour (or its own when nobody holds it)
    void Tint()
    {
        if (sprite == null) return;
        Player shown = left != null ? left : right;
        sprite.color = shown != null && shown.TryGetComponent(out SpriteRenderer s) ? s.color : originalColor;
    }
}