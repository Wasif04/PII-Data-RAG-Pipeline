using UnityEngine;

public class ThirdPersonCameraFollow : MonoBehaviour
{
    public Transform target; //insert player
    public Vector3 offset = new Vector3(0, 2, -4);

    public float mouseSensitivity = 3f;
    public float distance = 4f;
    public float minY = -20f;
    public float maxY = 60f;

    private float yaw = 0f;
    private float pitch = 20f;

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void LateUpdate()
    {
        if (!target)
        {
            Debug.LogWarning("ThirdPersonCameraFollow: No target assigned!");
            return;
        }

        // Mouse input
        yaw += Input.GetAxis("Mouse X") * mouseSensitivity;
        pitch -= Input.GetAxis("Mouse Y") * mouseSensitivity;
        pitch = Mathf.Clamp(pitch, minY, maxY);

        // Calculate rotation based on mouse input
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0);

        // Position the camera behind the player at the specified distance
        Vector3 targetPosition = target.position + Vector3.up * offset.y;
        Vector3 desiredPosition = targetPosition - (rotation * Vector3.forward * distance);
        
        transform.position = desiredPosition;
        transform.LookAt(targetPosition);
    }
}