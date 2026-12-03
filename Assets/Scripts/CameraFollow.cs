using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform player1;
    public Transform player2;

    public float followSpeed = 5f;
    public float deadZone = 3f;

    void LateUpdate()
    {
        // Find the midpoint between both players
        float midpoint = (player1.position.x + player2.position.x) / 2f;

        Vector3 targetPosition = transform.position;

        // Check if the players move too far to the right
        if (midpoint > transform.position.x + deadZone)
        {
            targetPosition.x = midpoint - deadZone;
        }

        // Check if the players move too far to the left
        else if (midpoint < transform.position.x - deadZone)
        {
            targetPosition.x = midpoint + deadZone;
        }

        // Smoothly move the camera horizontally
        transform.position = Vector3.Lerp(
            transform.position,
            targetPosition,
            followSpeed * Time.deltaTime
        );
    }
}