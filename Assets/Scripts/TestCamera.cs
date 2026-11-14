using UnityEngine;
using UnityEngine.InputSystem;

public class TestCamera : MonoBehaviour
{
    private Vector2 moveDir;
    // private Vector2 moveAmount;
    private Camera camera;
    [SerializeField] float CameraSpeed;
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

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        camera = GameObject.Find("Main Camera").GetComponent<Camera>();
    }

    // Update is called once per frame
    void Update()
    {
        var currentCamPos = camera.transform.position;
        var newCampPos = new Vector3(currentCamPos.x + CameraSpeed * moveDir.x * Time.deltaTime, currentCamPos.y, currentCamPos.z + CameraSpeed * moveDir.y * Time.deltaTime);
        camera.transform.position = newCampPos;
    }
}
