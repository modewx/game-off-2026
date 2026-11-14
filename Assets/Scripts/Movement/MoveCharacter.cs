using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class MoveCharacter : MonoBehaviour
{
    [SerializeField]
    float moveSpeed;
    private CharacterController characterController;
    private Camera camera;
    private CameraSettings cameraSettings;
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
        characterController.Move(new Vector3(moveSpeed * moveDir.x * Time.deltaTime, 0.0f, moveSpeed * moveDir.y * Time.deltaTime));
        cameraSettings.MoveCameraWithOffsets(characterController.transform.position);
    }
}
