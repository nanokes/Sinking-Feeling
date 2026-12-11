using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform player1;
    public Transform player2;

    public float edgePadding = 1f;

    // Higher values zoom the camera out
    public float zoomSize = 8f;

    // How far from the center players can move before the camera follows
    public float followDistance = 3f;

    // How quickly the camera follows the players
    public float followSpeed = 8f;

    private Camera cam;
    private Rigidbody2D rb1;
    private Rigidbody2D rb2;

    void Start()
    {
        cam = GetComponent<Camera>();

        rb1 = player1.GetComponent<Rigidbody2D>();
        rb2 = player2.GetComponent<Rigidbody2D>();
    }

    void LateUpdate()
    {
        // Set the camera's zoom level
        cam.orthographicSize = zoomSize;

        // Calculate camera boundaries
        float halfWidth = cam.orthographicSize * cam.aspect;

        float leftEdge = transform.position.x - halfWidth + edgePadding;
        float rightEdge = transform.position.x + halfWidth - edgePadding;

        float leftmost = Mathf.Min(rb1.position.x, rb2.position.x);
        float rightmost = Mathf.Max(rb1.position.x, rb2.position.x);

        Vector3 cameraPosition = transform.position;

        // Calculate the midpoint between both players
        float midpoint = (leftmost + rightmost) / 2f;

        float targetX = cameraPosition.x;

        // Move camera to the right
        if (rightmost > rightEdge)
        {
            targetX += rightmost - rightEdge;
        }

        // Move camera to the left
        else if (leftmost < leftEdge)
        {
            targetX -= leftEdge - leftmost;
        }

        // Follow both players before they reach the screen boundaries
        else if (midpoint > cameraPosition.x + followDistance)
        {
            targetX = midpoint - followDistance;
        }
        else if (midpoint < cameraPosition.x - followDistance)
        {
            targetX = midpoint + followDistance;
        }

        // Move immediately at the screen boundary,
        // otherwise follow smoothly
        if (rightmost > rightEdge || leftmost < leftEdge)
        {
            cameraPosition.x = targetX;
        }
        else
        {
            cameraPosition.x = Mathf.Lerp(
                cameraPosition.x,
                targetX,
                1f - Mathf.Exp(-followSpeed * Time.deltaTime)
            );
        }

        transform.position = cameraPosition;

        // Recalculate camera boundaries
        leftEdge = transform.position.x - halfWidth + edgePadding;
        rightEdge = transform.position.x + halfWidth - edgePadding;

        // Drag players only when necessary
        KeepPlayerInside(rb1, leftEdge, rightEdge);
        KeepPlayerInside(rb2, leftEdge, rightEdge);
    }

    void KeepPlayerInside(Rigidbody2D rb, float leftEdge, float rightEdge)
    {
        // Drag player to the right
        if (rb.position.x < leftEdge)
        {
            rb.position = new Vector2(leftEdge, rb.position.y);
        }

        // Drag player to the left
        else if (rb.position.x > rightEdge)
        {
            rb.position = new Vector2(rightEdge, rb.position.y);
        }
    }
}