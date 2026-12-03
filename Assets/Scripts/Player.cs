using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Users;


public class Player : MonoBehaviour
{
    public float speed = 5f;
    public float jumpForce = 7f;

    private Rigidbody2D rb;
    private float moveInput;
    private bool isGrounded;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    void Start()
    {
        // Allow both players to share the same keyboard
        PlayerInput playerInput = GetComponent<PlayerInput>();

        InputUser.PerformPairingWithDevice(
            Keyboard.current, playerInput.user
        );

        playerInput.ActivateInput();
    }

    public void OnMove(InputValue value)
    {
        // Get horizontal movement input
        moveInput = value.Get<float>();
    }

    public void OnJump(InputValue value)
    {
        // Jump if the player is grounded
        if (value.isPressed && isGrounded)
        {
            rb.linearVelocity = new Vector2(
                rb.linearVelocity.x, jumpForce
            );

            isGrounded = false;
        }
    }

    void FixedUpdate()
    {
        // Apply horizontal movement
        rb.linearVelocity = new Vector2(
            moveInput * speed,
            rb.linearVelocity.y
        );
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        // Detect when the player touches the ground
        if (collision.gameObject.CompareTag("Ground"))
        {
            isGrounded = true;
        }
    }

    void OnCollisionExit2D(Collision2D collision)
    {
        // Detect when the player leaves the ground
        if (collision.gameObject.CompareTag("Ground"))
        {
            isGrounded = false;
        }
    }
}
