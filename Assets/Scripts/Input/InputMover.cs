using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInput : MonoBehaviour
{
    private CharacterMovement moveCharacter;

    void Start()
    {
        moveCharacter = this.GetComponent<CharacterMovement>();
    }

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
        var moveDir = value.Get<Vector2>();
        moveCharacter.ApplyMoveDirection(moveDir);
    }


    public void OnShift(InputValue value)
    {
        moveCharacter.running = value.isPressed;
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
