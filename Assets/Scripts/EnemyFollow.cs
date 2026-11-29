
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
    private bool useLevel2Animations;
    private int idleState;
    private static readonly int WalkState = Animator.StringToHash("Base Layer.Walk");
    private static readonly int AttackState = Animator.StringToHash("Base Layer.Basic Attack");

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

        if (useLevel2Animations)
            UpdateLevel2Animation(distance);
    }

    public void UseLevel2Animations()
    {
        if (anim == null || anim.runtimeAnimatorController == null)
            return;

        idleState = Animator.StringToHash("Base Layer.Idle");
        if (!anim.HasState(0, idleState))
            idleState = Animator.StringToHash("Base Layer.Idle01");

        useLevel2Animations = anim.HasState(0, idleState) &&
            anim.HasState(0, WalkState) && anim.HasState(0, AttackState);
    }

    private void UpdateLevel2Animation(float distance)
    {
        AnimatorStateInfo current = anim.GetCurrentAnimatorStateInfo(0);
        if (current.fullPathHash == AttackState && current.normalizedTime < 1f)
            return;

        if (distance <= stopDistance)
        {
            Vector3 direction = Vector3.ProjectOnPlane(player.position - transform.position, Vector3.up);
            if (direction.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.LookRotation(direction);
            anim.Play(AttackState, 0, 0f);
            return;
        }

        int next = agent.velocity.sqrMagnitude > 0.01f ? WalkState : idleState;
        if (current.fullPathHash != next)
            anim.Play(next, 0, 0f);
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
