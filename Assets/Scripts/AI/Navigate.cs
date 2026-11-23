using UnityEngine;
using UnityEngine.AI;

public class Navigate : MonoBehaviour
{
    [SerializeField]
    public GameObject target;
    private bool hasRoute = false;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        NavMeshAgent agent = GetComponent<NavMeshAgent>();
        if (target != null && !hasRoute)
        {
            Debug.Log("----- Setting route");

            Debug.Log($"----- On navmesh? {agent.isOnNavMesh} ");

            agent.destination = target.transform.position;
            hasRoute = true;
        }

        // Debug.Log($"----- agent.pathPending {agent.pathPending}");
        //  Debug.Log($"----- agent.pathPending {agent.pathStatus.ToString()}");
    }
}
