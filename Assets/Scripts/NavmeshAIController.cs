using System.Numerics;
using UnityEngine;
using UnityEngine.AI;

public class NavmeshAIController : MonoBehaviour
{
    public NavMeshAgent agent;
    public GameObject player;
    

    // Update is called once per frame
    void Update()
    {
        UnityEngine.Vector3 pos = player.transform.position;
        agent.SetDestination(pos);


        UnityEngine.Vector3 dir = agent.velocity;
        dir.y = 0;

        float turnSpeed = 10f;
        if (dir.sqrMagnitude > 0.01f)
        {
            UnityEngine.Quaternion target = UnityEngine.Quaternion.LookRotation(dir);
            transform.rotation = UnityEngine.Quaternion.Slerp(transform.rotation, target, turnSpeed*Time.deltaTime);
        }
    }
}
