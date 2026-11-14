using UnityEngine;

public class CameraSettings : MonoBehaviour
{
    [SerializeField]
    public Vector3 offset;

    [SerializeField]
    public Vector3 rotation;

    [SerializeField]
    public Transform target;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        target = GameObject.Find("Main Character").transform;
    }

    // Update is called once per frame
    void Update()
    {

    }

    public void MoveCameraWithOffsets(Vector3 targetPosition)
    {
        var newPosition = targetPosition + offset;
        
        this.transform.position = newPosition;
    }
    

}
