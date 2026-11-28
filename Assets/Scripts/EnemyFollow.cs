
using UnityEngine;
using UnityEngine.AI;

public class EnemyFollow : MonoBehaviour
{
    [Header("Player")]
    [SerializeField] private Transform player;

    [Header("Movement")]
    [SerializeField] private float detectionDistance = 15f;
    [SerializeField] private float stopDistance = 2f;

    private NavMeshAgent agent;
    private Animator anim;
    private bool following = true;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        anim = GetComponentInChildren<Animator>();
    }

    void Update()
    {
        if (!following || player == null)
            return;

        if (agent == null || !agent.enabled || !agent.isOnNavMesh)
            return;

        float currentSpeed = agent.velocity.magnitude;

        if (anim != null)
            anim.SetFloat("Speed", currentSpeed);

        float distance = Vector3.Distance(
            transform.position,
            player.position
        );

        bool shouldStop =
            distance > detectionDistance ||
            distance <= stopDistance;

        if (agent.isStopped != shouldStop)
        {
            agent.isStopped = shouldStop;
        }

        if (!shouldStop)
        {
            agent.SetDestination(player.position);
        }
    }

    public void StopFollowing()
    {
        following = false;

        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;
        }
    }

    public void SetPlayer(Transform target)
    {
        player = target;
    }
}
