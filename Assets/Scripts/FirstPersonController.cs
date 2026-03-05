using UnityEngine;
using UnityEngine.InputSystem; // Required for the New Input System

[RequireComponent(typeof(CharacterController))]
public class FirstPersonController : MonoBehaviour
{
    [Header("State")]
    public bool canMove = true;
    public bool canLook = true;

    [Header("Movement Settings")]
    public float walkSpeed = 5f;
    public float runSpeed = 8f;
    public float crouchSpeed = 2.5f;
    public float jumpHeight = 1.2f;
    public float gravity = -9.81f;

    [Header("Look Settings")]
    public float mouseSensitivity = 10.0f; // Higher default for New Input System
    public float lookXLimit = 80.0f;

    [Header("Crouch Settings")]
    public float crouchHeight = 1.0f;
    public float standingHeight = 2.0f;
    public float timeToCrouch = 0.25f;

    [Header("References")]
    public Camera playerCamera;

    // Internal Variables
    private CharacterController characterController;
    private Vector3 moveDirection = Vector3.zero;
    private float rotationX = 0;
    private Vector3 defaultCenter;

    void Start()
    {
        characterController = GetComponent<CharacterController>();

        // Lock cursor
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        // Set default heights
        characterController.height = standingHeight;
        defaultCenter = characterController.center;
    }

    void Update()
    {
        // Safety check: if no keyboard/mouse connected, do nothing
        if (Keyboard.current == null || Mouse.current == null) return;

        // 1. Handle Camera Rotation (Look)
        if (canLook && playerCamera != null)
        {
            // Read raw mouse delta
            Vector2 mouseDelta = Mouse.current.delta.ReadValue();
            
            // Apply sensitivity and Time.deltaTime to make it frame-rate independent
            float lookX = mouseDelta.x * mouseSensitivity * Time.deltaTime;
            float lookY = mouseDelta.y * mouseSensitivity * Time.deltaTime;

            rotationX += -lookY;
            rotationX = Mathf.Clamp(rotationX, -lookXLimit, lookXLimit);
            
            playerCamera.transform.localRotation = Quaternion.Euler(rotationX, 0, 0);
            transform.rotation *= Quaternion.Euler(0, lookX, 0);
        }

        // 2. Handle Movement
        bool isRunning = Keyboard.current.leftShiftKey.isPressed;
        bool isCrouching = Keyboard.current.leftCtrlKey.isPressed;
        
        // Manual WASD Reading
        float inputVertical = 0;
        float inputHorizontal = 0;

        if (canMove)
        {
            if (Keyboard.current.wKey.isPressed) inputVertical += 1;
            if (Keyboard.current.sKey.isPressed) inputVertical -= 1;
            if (Keyboard.current.aKey.isPressed) inputHorizontal -= 1;
            if (Keyboard.current.dKey.isPressed) inputHorizontal += 1;
        }

        // Determine target speed
        float targetSpeed = isCrouching ? crouchSpeed : (isRunning ? runSpeed : walkSpeed);

        Vector3 forward = transform.TransformDirection(Vector3.forward);
        Vector3 right = transform.TransformDirection(Vector3.right);

        // Calculate movement vectors
        float curSpeedX = inputVertical * targetSpeed;
        float curSpeedY = inputHorizontal * targetSpeed;

        float movementDirectionY = moveDirection.y;
        moveDirection = (forward * curSpeedX) + (right * curSpeedY);

        // 3. Jumping
        if (characterController.isGrounded)
        {
            // Note: wasPressedThisFrame handles the "single click" logic
            if (Keyboard.current.spaceKey.wasPressedThisFrame && canMove && !isCrouching)
            {
                moveDirection.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
            }
            else
            {
                moveDirection.y = -2f; // Stick to ground
            }
        }
        else
        {
            moveDirection.y = movementDirectionY + (gravity * Time.deltaTime);
        }

        // Apply movement
        characterController.Move(moveDirection * Time.deltaTime);

        // 4. Handle Crouching Logic
        if (isCrouching && canMove)
        {
            characterController.height = Mathf.Lerp(characterController.height, crouchHeight, Time.deltaTime / timeToCrouch);
            characterController.center = Vector3.Lerp(characterController.center, new Vector3(0, crouchHeight / 2, 0), Time.deltaTime / timeToCrouch);
        }
        else
        {
            characterController.height = Mathf.Lerp(characterController.height, standingHeight, Time.deltaTime / timeToCrouch);
            characterController.center = Vector3.Lerp(characterController.center, defaultCenter, Time.deltaTime / timeToCrouch);
        }
    }
}