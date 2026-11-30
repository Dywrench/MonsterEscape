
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
    private bool useCombatAnimations;
    private bool hasSpeedParameter;
    private bool healthBarShown;
    private int idleState;
    private static readonly int WalkState = Animator.StringToHash("Base Layer.Walk");
    private static readonly int AttackState = Animator.StringToHash("Base Layer.Basic Attack");

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        anim = GetComponentInChildren<Animator>();
        ConfigureAnimations();
    }

    void Update()
    {
        if (!following || player == null)
            return;

        if (agent == null || !agent.enabled || !agent.isOnNavMesh)
            return;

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
            if (agent.SetDestination(player.position))
                ShowHealthBar();
        }
        else if (distance <= stopDistance && distance <= detectionDistance)
        {
            ShowHealthBar();
        }

        if (hasSpeedParameter)
            anim.SetFloat("Speed", shouldStop ? 0f : agent.velocity.magnitude);
        if (useCombatAnimations)
            UpdateCombatAnimation(distance);
    }

    private void ShowHealthBar()
    {
        if (healthBarShown)
            return;

        ObjectResistance resistance = GetComponent<ObjectResistance>();
        if (resistance == null)
            resistance = GetComponentInChildren<ObjectResistance>();
        if (resistance == null)
            resistance = gameObject.AddComponent<ObjectResistance>();

        resistance.ShowDragonHealth(transform);
        healthBarShown = true;
    }

    private void ConfigureAnimations()
    {
        if (anim == null || anim.runtimeAnimatorController == null)
            return;

        idleState = Animator.StringToHash("Base Layer.Idle");
        if (!anim.HasState(0, idleState))
            idleState = Animator.StringToHash("Base Layer.Idle01");

        foreach (AnimatorControllerParameter parameter in anim.parameters)
        {
            if (parameter.name == "Speed" && parameter.type == AnimatorControllerParameterType.Float)
                hasSpeedParameter = true;
        }

        useCombatAnimations = anim.HasState(0, idleState) &&
            anim.HasState(0, WalkState) && anim.HasState(0, AttackState);
    }

    private void UpdateCombatAnimation(float distance)
    {
        AnimatorStateInfo current = anim.GetCurrentAnimatorStateInfo(0);
        if (distance <= stopDistance && distance <= detectionDistance)
        {
            Vector3 direction = Vector3.ProjectOnPlane(player.position - transform.position, Vector3.up);
            if (direction.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.LookRotation(direction);
            if (current.fullPathHash != AttackState || current.normalizedTime >= 1f)
                anim.Play(AttackState, 0, 0f);
            return;
        }

        int next = !agent.isStopped && agent.velocity.sqrMagnitude > 0.01f ? WalkState : idleState;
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
