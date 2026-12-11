using System;
using System.Collections.Generic;
using UnityEngine;

// Press UsePowerUp three times: 1) lift the nearest object tagged Throwable (or Player) overhead, angle arrow starts rolling,
// 2) lock the angle, power starts rolling, 3) throw. Angle is within maxAngle of horizontal, toward where you face.
// The thrower can't move while aiming; a thrown player can steer left/right in the air, and walks again on landing.
// Objects using PushPullInteraction can also be thrown without requiring a Throwable tag.
[Serializable]
public class ThrowPowerUp : PowerUp
{
    public float maxAngle = 90f;
    public float minPower = 5f;
    public float maxPower = 18f;
    public float angleCycle = 1.5f; // seconds for one full up-and-down sweep
    public float powerCycle = 1f;
    public float arrowLength = 2f;
    public float airControl = 20f; // how fast a thrown player can steer left/right, in units/s²

    public float carryPadding = 0.05f;
    public float maxFlightTime = 10f;

    enum Phase { Idle, Angle, Power }

    private Phase phase;
    private float phaseStart;
    private float angle;
    private float facing;
    private Rigidbody2D held;
    private Vector2 heldOffset; // held collider centre relative to its rigidbody
    private float heldHalfHeight;
    private float heldGravity;
    private Player flying;
    private float launchTime;
    private LineRenderer arrow;

    // Save the object's original constraints so they can be restored after throwing
    private RigidbodyConstraints2D heldConstraints;
    private RigidbodyConstraints2D flyingConstraints;

    private Rigidbody2D flyingBody;
    private float flyingSpeedLimit;

    private Material arrowMaterial;

    // Prevent two players from carrying or throwing the same object
    private static readonly HashSet<Rigidbody2D> busyTargets =
        new HashSet<Rigidbody2D>();

    // Store collisions disabled during carrying and throwing
    private readonly List<(Collider2D, Collider2D)> ignoredCollisions =
        new List<(Collider2D, Collider2D)>();

    private readonly ContactPoint2D[] contacts = new ContactPoint2D[32];

    public override PowerUpType Type => PowerUpType.Throw;

    // Used by Player to prevent normal interactions while aiming
    public bool IsAiming => phase != Phase.Idle;

    // Used by Player and PushPullInteraction to check if an object is busy
    public static bool IsBusy(Rigidbody2D body)
    {
        return body != null && busyTargets.Contains(body);
    }

    public override void Equip(Player player)
    {
        base.Equip(player);
        // Get throw settings from the player's Inspector
        minPower = player.minThrowPower;
        maxPower = player.maxThrowPower;
        maxAngle = player.throwMaxAngle;
        angleCycle = player.throwAngleCycle;
        powerCycle = player.throwPowerCycle;
        airControl = player.throwAirControl;

        // Tapers from thick to thin so it reads as an arrow
        arrow = new GameObject("Throw Arrow").AddComponent<LineRenderer>();
        arrow.transform.SetParent(player.transform, false);
        arrow.positionCount = 2;
        arrow.useWorldSpace = true;
        arrow.startWidth = 0.12f;
        arrow.endWidth = 0.02f;

        Shader shader = Shader.Find("Sprites/Default");

        if (shader != null)
        {
            arrowMaterial = new Material(shader);
            arrow.material = arrowMaterial;
        }

        arrow.startColor = arrow.endColor = player.TryGetComponent(out SpriteRenderer s) ? s.color : Color.white;
        arrow.sortingOrder = 100;
        arrow.enabled = false;
    }

    // An aim in progress can always be advanced (we locked the owner ourselves); a new one needs a free owner
    public override bool CanUse()
    {
        return base.CanUse() &&
               flyingBody == null &&
               !IsBusy(owner.GetComponent<Rigidbody2D>()) &&
               (phase != Phase.Idle || !owner.moveLocked);
    }

    public override void Use()
    {
        if (!CanUse()) return;

        switch (phase)
        {
            case Phase.Idle:
                Begin();
                break;

            case Phase.Angle:
                angle = RolledAngle();
                phase = Phase.Power;
                phaseStart = Time.time;
                break;

            case Phase.Power:
                Launch(RolledPower());
                break;
        }
    }

    void Begin()
    {
        held = FindTarget();
        if (held == null) return;

        Collider2D heldCollider = held.GetComponent<Collider2D>();
        if (heldCollider == null)
        {
            held = null;
            return;
        }

        Bounds b = heldCollider.bounds;
        heldOffset = (Vector2)b.center - held.position;
        heldHalfHeight = b.extents.y;

        // Make sure there is enough space above the player to lift the object
        if (!CanCarry())
        {
            held = null;
            return;
        }

        // Mark the object as busy so nobody else can grab it
        busyTargets.Add(held);

        if (held.TryGetComponent(out Player p)) p.moveLocked = true;
        owner.moveLocked = true;

        heldGravity = held.gravityScale;
        heldConstraints = held.constraints;

        held.gravityScale = 0f;

        // Remove the box's frozen horizontal position while carrying
        held.constraints = RigidbodyConstraints2D.FreezeRotation;

        held.linearVelocity = Vector2.zero;
        held.angularVelocity = 0f;

        // Prevent the carried object from colliding with the thrower
        IgnoreOwnerCollisions();

        // Immediately move the object above the player's head
        held.position = GetCarryPosition();

        facing = owner.Facing;
        phase = Phase.Angle;
        phaseStart = Time.time;
        arrow.enabled = true;
    }

    // Nearest Throwable within the owner's interact radius that isn't busy
    // Also includes other players and objects using PushPullInteraction.
    Rigidbody2D FindTarget()
    {
        Vector2 position = owner.transform.position;
        Rigidbody2D best = null;
        float bestDistance = float.MaxValue;

        foreach (Collider2D hit in Physics2D.OverlapCircleAll(position, owner.interactRadius))
        {
            // Ignore interaction trigger colliders
            if (hit.isTrigger) continue;

            Rigidbody2D rb = hit.attachedRigidbody;
            if (rb == null || rb.gameObject == owner.gameObject) continue;

            // Only dynamic rigidbodies can be thrown
            if (rb.bodyType != RigidbodyType2D.Dynamic) continue;

            // Check whether the object is a player
            Player p = rb.GetComponent<Player>();

            // Check whether the object uses PushPullInteraction
            Interactable interactable = rb.GetComponent<Interactable>();

            PushPullInteraction pushPull = interactable != null
                ? interactable.interaction as PushPullInteraction
                : null;

            // Players, push/pull boxes, and objects tagged Throwable can be thrown
            bool isPlayer = p != null;
            bool isPushPull = pushPull != null;
            bool isThrowable = rb.gameObject.tag == "Throwable";

            if (!isPlayer && !isPushPull && !isThrowable) continue;

            // Prevent grabbing an object already being carried or thrown
            if (IsBusy(rb)) continue;

            // Holding a box, or still flying from a throw
            if (p != null && p.moveLocked) continue;

            // Prevent grabbing a box currently being pushed or pulled
            if (pushPull != null && pushPull.IsHeld) continue;

            // The target needs its own physical collider
            Collider2D body = rb.GetComponent<Collider2D>();
            if (body == null || body.isTrigger) continue;

            float distance = (hit.ClosestPoint(position) - position).sqrMagnitude;
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = rb;
            }
        }

        return best;
    }

    public override void Tick()
    {
        // Grace period so the launch frame itself can't count as landing
        if (flyingBody != null)
        {
            // Restore collisions once the thrown object clears the thrower
            if (TargetClearOfOwner())
            {
                RestoreOwnerCollisions();
            }

            if (!flyingBody.gameObject.activeInHierarchy ||
                (flying != null && !flying.isActiveAndEnabled))
            {
                FinishFlight();
            }
            else if (Time.time > launchTime + 0.1f &&
                     flyingBody.linearVelocity.y <= 0.1f &&
                     HasLanded())
            {
                FinishFlight();
            }
            // Safety timeout so a player cannot remain locked forever
            else if (Time.time > launchTime + maxFlightTime)
            {
                FinishFlight();
            }
        }
        else if (!ReferenceEquals(flyingBody, null))
        {
            // Clean up if the thrown object was destroyed
            FinishFlight();
        }

        if (phase == Phase.Idle) return;

        if (held == null || !held.gameObject.activeInHierarchy)
        {
            Cancel();
            return;
        }

        float a = phase == Phase.Angle ? RolledAngle() : angle;
        float length = phase == Phase.Power
            ? arrowLength * RolledPower() / Mathf.Max(maxPower, 0.01f)
            : arrowLength;

        Vector2 from = held.position + heldOffset;
        arrow.SetPosition(0, from);
        arrow.SetPosition(1, from + Direction(a) * length);
    }

    public override void FixedTick()
    {
        // Thrown player steers by nudging their velocity, so the throw's momentum carries on.
        // Can always slow down; can't speed up past the faster of the throw and walking speed.
        if (flying != null && flyingBody != null)
        {
            Rigidbody2D frb = flying.GetComponent<Rigidbody2D>();
            float limit = flyingSpeedLimit;
            float vx = frb.linearVelocity.x + flying.MoveInput * airControl * Time.fixedDeltaTime;
            frb.linearVelocity = new Vector2(Mathf.Clamp(vx, -limit, limit), frb.linearVelocity.y);
        }

        if (phase == Phase.Idle || held == null) return;

        // Thrower stands still (Player stops driving velocity while moveLocked)
        Rigidbody2D self = owner.GetComponent<Rigidbody2D>();
        self.linearVelocity = new Vector2(0f, self.linearVelocity.y);

        // Cancel the throw if the object no longer fits above the player's head
        if (!CanCarry())
        {
            Cancel();
            return;
        }

        // Carry the target just above the thrower's head
        held.position = GetCarryPosition();
        held.linearVelocity = Vector2.zero;
        held.angularVelocity = 0f;
    }

    // Calculate the position directly above the thrower's head
    Vector2 GetCarryPosition()
    {
        Bounds o = owner.GetComponent<Collider2D>().bounds;
        Vector2 top = new Vector2(o.center.x, o.max.y + heldHalfHeight + carryPadding);
        return top - heldOffset;
    }

    // Check for ceilings or other objects blocking the carrying position
    bool CanCarry()
    {
        if (held == null) return false;

        Bounds b = held.GetComponent<Collider2D>().bounds;

        Vector2 center = GetCarryPosition() + heldOffset;

        Vector2 size = new Vector2(
            Mathf.Max(b.size.x - 0.02f, 0.01f),
            Mathf.Max(b.size.y - 0.02f, 0.01f)
        );

        Rigidbody2D self = owner.GetComponent<Rigidbody2D>();

        foreach (Collider2D hit in Physics2D.OverlapBoxAll(center, size, 0f))
        {
            if (hit.isTrigger) continue;
            if (hit.attachedRigidbody == held) continue;
            if (hit.attachedRigidbody == self) continue;

            return false;
        }

        return true;
    }

    void Launch(float power)
    {
        if (held == null)
        {
            Cancel();
            return;
        }

        held.gravityScale = heldGravity;

        // Allow the object to move freely during the throw
        held.constraints = heldConstraints &
            ~(RigidbodyConstraints2D.FreezePositionX |
              RigidbodyConstraints2D.FreezePositionY);

        held.linearVelocity = Direction(angle) * power;

        // Track thrown boxes as well as thrown players
        flyingBody = held;
        flyingConstraints = heldConstraints;
        launchTime = Time.time;

        // Stays locked until it lands, or Player.FixedUpdate would cancel its horizontal speed
        if (held.TryGetComponent(out Player p))
        {
            if (flying != null) flying.moveLocked = false;
            flying = p;
            launchTime = Time.time;

            flyingSpeedLimit = Mathf.Max(
                Mathf.Abs(held.linearVelocity.x),
                flying.speed
            );
        }

        held = null;
        phase = Phase.Idle;
        owner.moveLocked = false;
        arrow.enabled = false;
    }

    // Check whether a thrown player or object has landed
    bool HasLanded()
    {
        if (flyingBody == null) return false;

        if (flying != null)
        {
            return flying.IsGrounded;
        }

        // Check for a solid surface underneath a thrown box
        int count = flyingBody.GetContacts(contacts);

        for (int i = 0; i < count; i++)
        {
            if (contacts[i].normal.y > 0.5f)
            {
                return true;
            }
        }

        return false;
    }

    // Restore normal movement and physics once the thrown target lands
    void FinishFlight()
    {
        if (flyingBody != null)
        {
            Vector2 velocity = flyingBody.linearVelocity;

            // Stop movement along axes that are about to be frozen again
            if ((flyingConstraints & RigidbodyConstraints2D.FreezePositionX) != 0)
            {
                velocity.x = 0f;
            }

            if ((flyingConstraints & RigidbodyConstraints2D.FreezePositionY) != 0)
            {
                velocity.y = 0f;
            }

            flyingBody.linearVelocity = velocity;
            flyingBody.constraints = flyingConstraints;
        }

        if (flying != null)
        {
            flying.moveLocked = false;
        }

        // Make the object available to other players again
        busyTargets.Remove(flyingBody);

        flyingBody = null;
        flying = null;

        RestoreOwnerCollisions();
    }

    // Prevent physical collisions between the thrower and the carried object
    void IgnoreOwnerCollisions()
    {
        Collider2D[] ownerColliders = owner.GetComponentsInChildren<Collider2D>();
        Collider2D[] heldColliders = held.GetComponentsInChildren<Collider2D>();

        foreach (Collider2D a in ownerColliders)
        {
            if (a == null || a.isTrigger) continue;

            foreach (Collider2D b in heldColliders)
            {
                if (b == null || b.isTrigger) continue;

                // Preserve any collisions already ignored by another system
                if (Physics2D.GetIgnoreCollision(a, b)) continue;

                Physics2D.IgnoreCollision(a, b, true);
                ignoredCollisions.Add((a, b));
            }
        }
    }

    // Check whether the thrown target has separated from the thrower
    bool TargetClearOfOwner()
    {
        foreach (var pair in ignoredCollisions)
        {
            Collider2D a = pair.Item1;
            Collider2D b = pair.Item2;

            if (a == null || b == null) continue;

            if (a.bounds.Intersects(b.bounds))
            {
                return false;
            }
        }

        return true;
    }

    // Restore collisions that were disabled by the Throw power-up
    void RestoreOwnerCollisions()
    {
        foreach (var pair in ignoredCollisions)
        {
            Collider2D a = pair.Item1;
            Collider2D b = pair.Item2;

            if (a != null && b != null)
            {
                Physics2D.IgnoreCollision(a, b, false);
            }
        }

        ignoredCollisions.Clear();
    }

    // Drop an aim in progress without throwing
    void Cancel()
    {
        if (phase == Phase.Idle) return;

        if (held != null)
        {
            held.gravityScale = heldGravity;
            held.linearVelocity = Vector2.zero;
            held.constraints = heldConstraints;

            if (held.TryGetComponent(out Player p)) p.moveLocked = false;
        }

        // Make the dropped object available again
        busyTargets.Remove(held);

        RestoreOwnerCollisions();

        held = null;
        phase = Phase.Idle;

        if (owner != null) owner.moveLocked = false;
        if (arrow != null) arrow.enabled = false;
    }

    Vector2 Direction(float degrees)
    {
        float r = degrees * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(r) * facing, Mathf.Sin(r));
    }

    float RolledAngle() => Mathf.Lerp(-maxAngle, maxAngle, Roll(angleCycle));
    float RolledPower() => Mathf.Lerp(minPower, maxPower, Roll(powerCycle));
    float Roll(float cycle) => Mathf.PingPong((Time.time - phaseStart) * 2f / Mathf.Max(cycle, 0.01f), 1f);

    public override void Unequip()
    {
        Cancel();

        // Restore any target that is still flying when the ability is removed
        FinishFlight();

        if (arrowMaterial != null)
        {
            UnityEngine.Object.Destroy(arrowMaterial);
        }

        if (arrow != null)
        {
            UnityEngine.Object.Destroy(arrow.gameObject);
        }

        arrowMaterial = null;
        arrow = null;

        base.Unequip();
    }
}