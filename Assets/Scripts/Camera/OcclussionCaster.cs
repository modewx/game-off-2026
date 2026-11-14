using System.Collections.Generic;
using UnityEngine;

public class OcclussionCaster : MonoBehaviour
{
    [SerializeField]
    public List <Vector3> raycastPoints = new List<Vector3>();
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {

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
