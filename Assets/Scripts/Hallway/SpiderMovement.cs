using UnityEngine;
using UnityEngine.AI;

public class SpiderMovement : MonoBehaviour
{

    private GameObject destination;
    private NavMeshAgent agent;
    private Transform cameraTransform;  
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        destination = GameObject.FindGameObjectWithTag("Player");
        // billboarding
        cameraTransform = Camera.main.transform;
        transform.LookAt(cameraTransform);
    }

    // Update is called once per frame
    void Update()
    {
        agent.SetDestination(destination.transform.position);
    }
}
