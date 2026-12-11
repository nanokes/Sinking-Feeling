using System;
using UnityEngine;

// Press UsePowerUp three times: 1) lift the nearest object tagged Throwable (or Player) overhead, angle arrow starts rolling,
// 2) lock the angle, power starts rolling, 3) throw. Angle is within maxAngle of horizontal, toward where you face.
// The thrower can't move while aiming; a thrown player can steer left/right in the air, and walks again on landing.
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

    public override PowerUpType Type => PowerUpType.Throw;

    public override void Equip(Player player)
    {
        base.Equip(player);

        // Tapers from thick to thin so it reads as an arrow
        arrow = new GameObject("Throw Arrow").AddComponent<LineRenderer>();
        arrow.transform.SetParent(player.transform, false);
        arrow.positionCount = 2;
        arrow.startWidth = 0.12f;
        arrow.endWidth = 0.02f;
        arrow.material = new Material(Shader.Find("Sprites/Default"));
        arrow.startColor = arrow.endColor = player.TryGetComponent(out SpriteRenderer s) ? s.color : Color.white;
        arrow.sortingOrder = 100;
        arrow.enabled = false;
    }

    // An aim in progress can always be advanced (we locked the owner ourselves); a new one needs a free owner
    public override bool CanUse()
    {
        return base.CanUse() && (phase != Phase.Idle || !owner.moveLocked);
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

        if (held.TryGetComponent(out Player p)) p.moveLocked = true;
        owner.moveLocked = true;

        Bounds b = held.GetComponent<Collider2D>().bounds;
        heldOffset = (Vector2)b.center - held.position;
        heldHalfHeight = b.extents.y;
        heldGravity = held.gravityScale;
        held.gravityScale = 0f;

        facing = owner.Facing;
        phase = Phase.Angle;
        phaseStart = Time.time;
        arrow.enabled = true;
    }

    // Nearest Throwable within the owner's interact radius that isn't busy
    Rigidbody2D FindTarget()
    {
        Vector2 position = owner.transform.position;
        Rigidbody2D best = null;
        float bestDistance = float.MaxValue;

        foreach (Collider2D hit in Physics2D.OverlapCircleAll(position, owner.interactRadius))
        {
            Rigidbody2D rb = hit.attachedRigidbody;
            if (rb == null || rb.gameObject == owner.gameObject) continue;
            if (!rb.CompareTag("Throwable") && !rb.CompareTag("Player")) continue;

            // Holding a box, or still flying from a throw
            if (rb.TryGetComponent(out Player p) && p.moveLocked) continue;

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
        if (flying != null && Time.time > launchTime + 0.1f && flying.IsGrounded)
        {
            flying.moveLocked = false;
            flying = null;
        }

        if (phase == Phase.Idle) return;

        if (held == null)
        {
            Cancel();
            return;
        }

        float a = phase == Phase.Angle ? RolledAngle() : angle;
        float length = phase == Phase.Power ? arrowLength * RolledPower() / maxPower : arrowLength;
        Vector2 from = held.position + heldOffset;
        arrow.SetPosition(0, from);
        arrow.SetPosition(1, from + Direction(a) * length);
    }

    public override void FixedTick()
    {
        // Thrown player steers by nudging their velocity, so the throw's momentum carries on.
        // Can always slow down; can't speed up past the faster of the throw and walking speed.
        if (flying != null)
        {
            Rigidbody2D frb = flying.GetComponent<Rigidbody2D>();
            float limit = Mathf.Max(Mathf.Abs(frb.linearVelocity.x), flying.speed);
            float vx = frb.linearVelocity.x + flying.MoveInput * airControl * Time.fixedDeltaTime;
            frb.linearVelocity = new Vector2(Mathf.Clamp(vx, -limit, limit), frb.linearVelocity.y);
        }

        if (phase == Phase.Idle || held == null) return;

        // Thrower stands still (Player stops driving velocity while moveLocked)
        Rigidbody2D self = owner.GetComponent<Rigidbody2D>();
        self.linearVelocity = new Vector2(0f, self.linearVelocity.y);

        // Carry the target just above the thrower's head
        Bounds o = owner.GetComponent<Collider2D>().bounds;
        Vector2 top = new Vector2(o.center.x, o.max.y + heldHalfHeight + 0.05f);
        held.position = top - heldOffset;
        held.linearVelocity = Vector2.zero;
    }

    void Launch(float power)
    {
        held.gravityScale = heldGravity;
        held.linearVelocity = Direction(angle) * power;

        // Stays locked until it lands, or Player.FixedUpdate would cancel its horizontal speed
        if (held.TryGetComponent(out Player p))
        {
            if (flying != null) flying.moveLocked = false;
            flying = p;
            launchTime = Time.time;
        }

        held = null;
        phase = Phase.Idle;
        owner.moveLocked = false;
        arrow.enabled = false;
    }

    // Drop an aim in progress without throwing
    void Cancel()
    {
        if (phase == Phase.Idle) return;

        if (held != null)
        {
            held.gravityScale = heldGravity;
            if (held.TryGetComponent(out Player p)) p.moveLocked = false;
        }

        held = null;
        phase = Phase.Idle;
        owner.moveLocked = false;
        if (arrow != null) arrow.enabled = false;
    }

    Vector2 Direction(float degrees)
    {
        float r = degrees * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(r) * facing, Mathf.Sin(r));
    }

    float RolledAngle() => Mathf.Lerp(-maxAngle, maxAngle, Roll(angleCycle));
    float RolledPower() => Mathf.Lerp(minPower, maxPower, Roll(powerCycle));
    float Roll(float cycle) => Mathf.PingPong((Time.time - phaseStart) * 2f / cycle, 1f);

    public override void Unequip()
    {
        if (owner != null)
        {
            Cancel();

            if (flying != null) flying.moveLocked = false;
            flying = null;

            if (arrow != null)
            {
                UnityEngine.Object.Destroy(arrow.material);
                UnityEngine.Object.Destroy(arrow.gameObject);
            }
        }

        base.Unequip();
    }
}
