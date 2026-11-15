using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class MoveCharacter : MonoBehaviour
{
    [SerializeField]
    float moveSpeed;
    [SerializeField]
    float gravity = -9.81f;

    [SerializeField]
    float gravityScale = 1.0f;
    private CharacterController characterController;
    private Camera camera;
    private CameraSettings cameraSettings;
    private float verticalVelocity;
    void Start()
    {
        characterController = this.GetComponent<CharacterController>();
        var camGO = GameObject.Find("Main Camera");
        camera = camGO?.GetComponent<Camera>();
        cameraSettings = camGO?.GetComponent<CameraSettings>();
    }

    private Vector2 moveDir;

    public void OnMove(InputValue value)
    {
        // var mDir = eventData.moveDir;
        // switch (mDir) {
        //     case MoveDirection.Left:
        //         moveDir.x = -1;
        //         break;
        //     case MoveDirection.Right:
        //         moveDir.x = 1;
        //         break;
        //     case MoveDirection.Down:
        //         moveDir.z = -1;
        //         break;
        //     case MoveDirection.Up:
        //         moveDir.z = 1;
        //         break;

        // }
        Debug.Log($"---- Move {value.Get<Vector2>()}");
        moveDir = value.Get<Vector2>();
    }


    void Update()
    {
        if (characterController.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -0.001f;
        }
        verticalVelocity += gravityScale * gravity * Time.deltaTime;
        characterController.Move(new Vector3(moveSpeed * moveDir.x * Time.deltaTime, verticalVelocity, moveSpeed * moveDir.y * Time.deltaTime));
        cameraSettings.MoveCameraWithOffsets(characterController.transform.position);
    }
}
