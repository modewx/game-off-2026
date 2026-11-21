using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInput : MonoBehaviour
{
    private CharacterMovement moveCharacter;
    private Camera camera;

    void Start()
    {
        moveCharacter = this.GetComponent<CharacterMovement>();
        camera = GameObject.Find("Main Camera").GetComponent<Camera>();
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
        // Debug.Log($"---- Move {value.Get<Vector2>()}");
        var inputDir = value.Get<Vector2>();

        // var dir = new Vector2(moveCharacter.transform.forward.x, moveCharacter.transform.forward.z);

        // var dotdir = new Vector2(
        //     Vector2.Dot(camera.transform.forward, Vector3.forward),
        //     Vector2.Dot(camera.transform.right, Vector3.right)
        // );
        // var dir = new Vector2(
        //     camera.transform.forward.x,
        //     camera.transform.forward.z
        // );
        // dir.Normalize();
       Vector3 right = Vector3.ProjectOnPlane(camera.transform.right, Vector3.up).normalized;
        Vector3 forward = Vector3.Cross(right, Vector3.up);
        Vector3 world = forward * inputDir.y + right * inputDir.x;
        moveCharacter.ApplyMoveDirection(new Vector2(world.x, world.z));
        

        //  Debug.Log($"----- Camera Forward {camera.transform.forward} forward {forward} right { right}");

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
