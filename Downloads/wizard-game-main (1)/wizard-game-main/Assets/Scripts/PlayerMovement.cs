using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using System.Collections.Generic;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{

    //Movement parameters
    public float speed = 5f;
    public float originalSpeed = 5f;
    public float chargeFactor = 1f; // slow down when charging
    public float speedFactor = 1f;  // speed up with haste
    public float originalSpeedFactor = 1f;


    public float rotationSpeed = 10f;
    public float jumpForce = 6f;
    public float gravity = -9.8f;

    private CharacterController controller;
    private Animator anim;
    private Vector2 moveInput;
    private float verticalVelocity = 0f;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        anim = GetComponent<Animator>();
    }

    void Update()
    {
        if (controller == null) return;

        // Get camera forward/right (fallback to player forward if no camera)
        Vector3 camForward;
        Vector3 camRight;
        if (Camera.main != null)
        {
            camForward = Camera.main.transform.forward;
            camRight = Camera.main.transform.right;
        }
        else
        {
            camForward = transform.forward;
            camRight = transform.right;
        }

        camForward.y = 0f;
        camRight.y = 0f;
        camForward.Normalize();
        camRight.Normalize();

        Vector3 moveDir = camForward * moveInput.y + camRight * moveInput.x;
        Vector3 horizontalMove = moveDir;
        if (horizontalMove.magnitude > 1f) horizontalMove.Normalize();

        // Apply gravity first
        if (controller.isGrounded && verticalVelocity < 0f)
        {
            // Small negative to keep controller grounded
            verticalVelocity = -2f;
        }
        else
        {
            verticalVelocity += gravity * Time.deltaTime;
        }

        // Horizontal movement
        Vector3 movement = horizontalMove * speed;

        // Add vertical velocity
        movement.y = verticalVelocity;

        //Debug.Log("Movemeng vector: " + movement);
        // Move using CharacterController (frame-based)
        controller.Move(movement * Time.deltaTime);

        // Rotate towards movement direction (only horizontal)
        Vector3 flatMove = horizontalMove;
        flatMove.y = 0f;
        if (flatMove.sqrMagnitude >= 0.0001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(flatMove);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }

        //animation
        float currentSpeed = new Vector3(controller.velocity.x, 0, controller.velocity.z).magnitude;
        anim.SetFloat("Speed", currentSpeed);
    }

    public void OnMove(InputAction.CallbackContext context)
    {
        moveInput = context.ReadValue<Vector2>();
        // Debug.Log("Move Input: " + moveInput);
    }

    public void OnJump(InputAction.CallbackContext context)
    {
        if (context.performed && controller != null && controller.isGrounded)
        {
            verticalVelocity = jumpForce;
        }
    }

    public void RecalculateSpeed()
    {
        speed = originalSpeed * speedFactor * chargeFactor;
    }
}
