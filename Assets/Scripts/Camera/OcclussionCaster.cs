using System.Collections.Generic;
using UnityEngine;

public class OcclussionCaster : MonoBehaviour
{
    [SerializeField]
    public List <Vector3> raycastPoints = new List<Vector3>();

    private Camera camera;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        camera = GameObject.Find("Main Camera").GetComponent<Camera>();
    }

    // Update is called once per frame
    void Update()
    {
        foreach (var point in raycastPoints)
        {
            var pointWorld = this.transform.TransformPoint(point);
            var d = camera.transform.position - pointWorld;
            RaycastHit raycastHit;
            var len = d.magnitude;
            ///Physics.RaycastAll(pointWorld, camera.transform)
        }
    }

    void OnDrawGizmos()
    {
    Gizmos.color = new Color(0.7f, 0.7f, 0f, 1.0f); 
        foreach (var raycastPoint in raycastPoints)
        {
          Gizmos.DrawWireSphere(this.transform.TransformPoint(raycastPoint), 0.01f);   
        }
       
    }
}
