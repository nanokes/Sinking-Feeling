using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Users;

public class Player : MonoBehaviour
{
    public float speed = 5f;
    public float jumpForce = 7f;

    private Rigidbody2D rb;
    private PlayerInput playerInput;

    private InputAction leftAction;
    private InputAction rightAction;
    private InputAction jumpAction;

    private float moveInput;
    private bool isGrounded;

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

        // Jump if the player is grounded
        if (jumpAction.WasPressedThisFrame() && isGrounded)
        {
            rb.linearVelocity = new Vector2(
                rb.linearVelocity.x, jumpForce
            );

            isGrounded = false;
        }
    }

    void FixedUpdate()
    {
        // Reset grounded state before physics simulation
        isGrounded = false;

        // Apply horizontal movement
        rb.linearVelocity = new Vector2(
            moveInput * speed,
            rb.linearVelocity.y
        );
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