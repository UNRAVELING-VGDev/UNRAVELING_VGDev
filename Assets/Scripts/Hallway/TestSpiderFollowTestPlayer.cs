using UnityEngine;
using UnityEngine.AI;

public class TestSpiderFollowPlayer : MonoBehaviour
{

    private GameObject destination;
    private NavMeshAgent agent;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        destination = null;
    }

    // Update is called once per frame
    void Update()
    {
        if (destination == null)
        {
            destination = GameObject.FindGameObjectWithTag("Player");
        }
        print(destination);
        agent.SetDestination(destination.transform.position);
    }
}