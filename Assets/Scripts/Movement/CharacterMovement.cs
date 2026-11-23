using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class CharacterMovement : MonoBehaviour
{
    [SerializeField]
    public float moveSpeed;
    [SerializeField]
    float gravity = -0.0981f;

    [SerializeField]
    public float runMultiplyer = 4.0f;

    [SerializeField]
    float gravityScale = 1.0f;

    [SerializeField]
    public bool running;
    private CharacterController characterController;
    private Camera camera;
    private float verticalVelocity;
    private float currentMoveSpeed;

    // private Vector2 moveDirExtra;
    // private Vector2 moveDirExtra;

    private bool controlsEnabled = true;



    void Start()
    {
        characterController = this.GetComponent<CharacterController>();
        characterController.Move(Vector3.down * 100f);
        var camGO = GameObject.Find("Main Camera");
        camera = camGO?.GetComponent<Camera>();
    }

    private Vector2 moveDir;

    public void ApplyMoveDirection(Vector2 moveDirection)
    {
        if (controlsEnabled)
        {
            moveDir = moveDirection;
        }
    }

    
    public void SetSpeed(float speed)
    {

        moveSpeed = speed;   
    }



    // public void SetMove(Vector2 moveDirection, float moveSpeed)
    // {
    //     this.moveDir = moveDirection;
    //     this.moveSpeed = moveSpeed;
    // }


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
    }
}
