using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Users;

public class Player : MonoBehaviour
{
    public float speed = 5f;
    public float jumpForce = 7f;
    public float interactRadius = 1f;

    // Set by interactions (e.g. PushPullInteraction): no jumping, focus stays on what you're holding,
    // and the interaction drives your horizontal velocity from MoveInput.
    [HideInInspector] public bool moveLocked;

    public float MoveInput => moveInput;
    public bool IsGrounded => isGrounded;

    // 1 = right, -1 = left: the last direction the player walked
    public float Facing { get; private set; } = 1f;

    private Rigidbody2D rb;
    private PlayerInput playerInput;

    private InputAction leftAction;
    private InputAction rightAction;
    private InputAction jumpAction;
    private InputAction interactAction;
    private InputAction usePowerUpAction;

    private Interactable closestInteractable;

    private float moveInput;
    private bool isGrounded;

    // Currently equipped power-up
    private PowerUp currentPowerUp;

    public PowerUp CurrentPowerUp => currentPowerUp;
    public bool HasPowerUp => currentPowerUp != null;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        playerInput = GetComponent<PlayerInput>();
    }

    void Start()
    {
        // Allow both players to share the same keyboard
        InputUser.PerformPairingWithDevice(
            Keyboard.current, playerInput.user
        );

        playerInput.ActivateInput();

        // Get actions from the player's action map
        leftAction = playerInput.currentActionMap.FindAction("Left");
        rightAction = playerInput.currentActionMap.FindAction("Right");
        jumpAction = playerInput.currentActionMap.FindAction("Jump");
        interactAction = playerInput.currentActionMap.FindAction("Interact");

        // Optional action for activating the equipped power-up
        usePowerUpAction = playerInput.currentActionMap.FindAction("UsePowerUp");
    }

    void Update()
    {
        // Get horizontal movement input
        moveInput = 0f;

        if (leftAction.IsPressed())
        {
            moveInput -= 1f;
        }

        if (rightAction.IsPressed())
        {
            moveInput += 1f;
        }

        if (moveInput != 0f && !moveLocked)
        {
            Facing = moveInput;
        }

        // Jump if the player is grounded
        if (jumpAction.WasPressedThisFrame() && isGrounded && !moveLocked)
        {
            rb.linearVelocity = new Vector2(
                rb.linearVelocity.x, jumpForce
            );

            isGrounded = false;
        }

        // Tell the old and new closest interactable so they can show/hide their prompt
        Interactable closest = ClosestInteractable();

        // While locked, keep focus on the held object so Interact lets go of it
        if (!moveLocked && closest != closestInteractable)
        {
            if (closestInteractable != null)
                closestInteractable.SetFocused(this, false);

            if (closest != null)
                closest.SetFocused(this, true);

            closestInteractable = closest;
        }

        if (interactAction.WasPressedThisFrame() && closestInteractable != null)
        {
            closestInteractable.Interact(this);
        }

        // Activate the currently equipped power-up
        if (usePowerUpAction != null &&
            usePowerUpAction.WasPressedThisFrame())
        {
            UsePowerUp();
        }

        // Update the currently equipped power-up
        currentPowerUp?.Tick();
    }

    // Equip a new power-up
    public void EquipPowerUp(PowerUp powerUp)
    {
        // Remove the previous power-up first
        RemovePowerUp();

        currentPowerUp = powerUp;

        currentPowerUp?.Equip(this);
    }

    // Activate the currently equipped power-up
    public void UsePowerUp()
    {
        if (currentPowerUp != null && currentPowerUp.CanUse())
        {
            currentPowerUp.Use();
        }
    }

    // Remove the currently equipped power-up
    public void RemovePowerUp()
    {
        currentPowerUp?.Unequip();

        currentPowerUp = null;
    }

    // Returns the nearest Interactable within interactRadius, or null if there is none
    Interactable ClosestInteractable()
    {
        Vector2 position = transform.position;
        Interactable closest = null;
        float closestDistance = float.MaxValue;

        foreach (Collider2D hit in Physics2D.OverlapCircleAll(position, interactRadius))
        {
            // The collider may be a child of the Interactable, and must be one it interacts through
            Interactable interactable = hit.GetComponentInParent<Interactable>();

            if (interactable == null || !interactable.Uses(hit))
            {
                continue;
            }

            // Measure to the collider's nearest edge, not its centre, so big boxes work
            float distance = (hit.ClosestPoint(position) - position).sqrMagnitude;

            if (distance < closestDistance)
            {
                closestDistance = distance;
                closest = interactable;
            }
        }

        return closest;
    }

    // "E" for player 1, "Right Shift" for player 2; shown by the Interactable's prompt
    public string InteractKey => interactAction.GetBindingDisplayString();

    void OnDisable()
    {
        // Don't leave a prompt stuck on screen if this player is disabled or destroyed
        if (closestInteractable != null)
            closestInteractable.SetFocused(this, false);

        closestInteractable = null;

        // Clean up the equipped power-up
        RemovePowerUp();
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.DrawWireSphere(transform.position, interactRadius);
    }

    void FixedUpdate()
    {
        // Reset grounded state before physics simulation
        isGrounded = false;

        // Apply horizontal movement (an interaction drives it while locked)
        if (!moveLocked)
        {
            rb.linearVelocity = new Vector2(
                moveInput * speed,
                rb.linearVelocity.y
            );
        }

        // Update any physics-based power-up functionality
        currentPowerUp?.FixedTick();
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        CheckGrounded(collision);
    }

    void OnCollisionStay2D(Collision2D collision)
    {
        CheckGrounded(collision);
    }

    void CheckGrounded(Collision2D collision)
    {
        // Prevent jumping off other players
        if (collision.gameObject.GetComponentInParent<Player>() != null)
        {
            return;
        }

        // Check if a surface is underneath the player
        foreach (ContactPoint2D contact in collision.contacts)
        {
            if (contact.normal.y > 0.5f)
            {
                isGrounded = true;
                break;
            }
        }
    }
}