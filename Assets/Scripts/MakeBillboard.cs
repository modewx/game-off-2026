using UnityEngine;

public class MakeBillboard : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {

    }

    void LateUpdate()
    {
        // transform.LookAt(Camera.main.transform.position, Vector3.up);
        transform.rotation = Camera.main.transform.rotation;
    }
}
