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

    void LateUpdate()
    {
        if (target != null) transform.position = target.position + offset;
    }


}
