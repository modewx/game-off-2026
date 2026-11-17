using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class CharacterMovement : MonoBehaviour
{
    [SerializeField]
    float moveSpeed;
    [SerializeField]
    float gravity = -0.0981f;

    [SerializeField]
    float runMultiplyer = 2.0f;

    [SerializeField]
    float gravityScale = 1.0f;

    [SerializeField]
    public bool running;
    private CharacterController characterController;
    private Camera camera;
    private CameraSettings cameraSettings;
    private float verticalVelocity;
    private float currentMoveSpeed;



    void Start()
    {
        characterController = this.GetComponent<CharacterController>();
        var camGO = GameObject.Find("Main Camera");
        camera = camGO?.GetComponent<Camera>();
        cameraSettings = camGO?.GetComponent<CameraSettings>();
    }

    private Vector2 moveDir;

    public void ApplyMoveDirection(Vector2 moveDirection)
    {
        moveDir = moveDirection;
    }

    public void OnShift(InputValue value)
    {
        running = value.isPressed;
        
    }


    void Update()
    {
        if (CharacterTime.World != TimeState.Running) return;

        if (characterController.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -0.00f;
        }
        currentMoveSpeed = running ? moveSpeed * runMultiplyer : moveSpeed;
        
        verticalVelocity += gravityScale * gravity * Time.deltaTime;
        characterController.Move(new Vector3(currentMoveSpeed * moveDir.x * Time.deltaTime, verticalVelocity, currentMoveSpeed * moveDir.y * Time.deltaTime));
        cameraSettings.MoveCameraWithOffsets(characterController.transform.position);
    }
}
