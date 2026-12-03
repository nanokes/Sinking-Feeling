using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform player1;
    public Transform player2;

    public float edgePadding = 1f;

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
        // Calculate the horizontal camera boundaries
        float halfWidth = cam.orthographicSize * cam.aspect;

        float leftEdge = transform.position.x - halfWidth + edgePadding;
        float rightEdge = transform.position.x + halfWidth - edgePadding;

        float leftmost = Mathf.Min(player1.position.x, player2.position.x);
        float rightmost = Mathf.Max(player1.position.x, player2.position.x);

        Vector3 cameraPosition = transform.position;

        // Move camera to the right
        if (rightmost > rightEdge)
        {
            cameraPosition.x += rightmost - rightEdge;
        }

        // Move camera to the left
        else if (leftmost < leftEdge)
        {
            cameraPosition.x -= leftEdge - leftmost;
        }

        transform.position = cameraPosition;

        // Recalculate boundaries after moving the camera
        leftEdge = transform.position.x - halfWidth + edgePadding;
        rightEdge = transform.position.x + halfWidth - edgePadding;

        // Keep both players inside the camera
        KeepPlayerInside(rb1, leftEdge, rightEdge);
        KeepPlayerInside(rb2, leftEdge, rightEdge);
    }

    void KeepPlayerInside(Rigidbody2D rb, float leftEdge, float rightEdge)
    {
        Vector2 position = rb.position;

        position.x = Mathf.Clamp(position.x, leftEdge, rightEdge);

        rb.position = position;
    }
}