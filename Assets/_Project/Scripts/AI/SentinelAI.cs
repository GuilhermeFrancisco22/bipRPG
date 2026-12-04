using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(Health))]
public class SentinelAI : MonoBehaviour
{
    public enum State
    {
        Patrol,
        Suspicion,
        Chase,
        Attack,
        Return
    }

    private static readonly int AttackTrigger = Animator.StringToHash("Attack");

    [Header("Patrulha")]
    public Transform[] patrolWaypoints = new Transform[0];

    [Header("Visão")]
    [Min(0.1f)] public float viewDistance = 12f;
    [Range(0f, 360f)] public float viewAngle = 120f;
    [Min(0f)] public float eyeHeight = 1.5f;
    [Min(0f)] public float playerTargetHeight = 1f;
    public LayerMask lineOfSightLayers = ~0;

    [Header("Tempos de estado")]
    [Min(0f)] public float suspicionConfirmDuration = 1f;
    [Min(0f)] public float suspicionLostDuration = 2f;
    [Min(0f)] public float chaseLostDuration = 4f;

    [Header("Combate")]
    [Min(0f)] public float attackRange = 2f;
    [Min(0f)] public float attackExitRange = 2.5f;
    [Min(0.01f)] public float attackInterval = 1f;
    [Range(0.01f, 1f)] public float playerMaxHealthDamageFraction = 0.25f;
    [Range(0.01f, 1f)] public float damageTakenPerPlayerHitFraction = 0.5f;
    public Animator animator;

    public State CurrentState { get; private set; }

    private NavMeshAgent agent;
    private Health health;
    private Transform player;
    private Health playerHealth;
    private int patrolIndex;
    private float suspicionVisibleTime;
    private float suspicionLostTime;
    private float chaseLostTime;
    private float nextAttackTime;
    private float nextPlayerSearchTime;
    private Vector3 lastKnownPlayerPosition;
    private Vector3 lastDestination;
    private bool hasEnteredState;
    private bool hasLastDestination;
    private bool hasAttackTrigger;
    private bool warnedMissingPlayerHealth;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        health = GetComponent<Health>();
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>(true);
        }

        hasAttackTrigger = HasAttackTrigger(animator);
    }

    private void Start()
    {
        if (patrolWaypoints == null || patrolWaypoints.Length == 0)
        {
            Debug.LogError("SentinelAI precisa de pelo menos um waypoint de patrulha.", this);
            enabled = false;
            return;
        }

        for (int i = 0; i < patrolWaypoints.Length; i++)
        {
            if (patrolWaypoints[i] == null)
            {
                Debug.LogError("SentinelAI encontrou um waypoint nulo na rota.", this);
                enabled = false;
                return;
            }
        }

        if (!PlaceAgentOnNavMesh())
        {
            enabled = false;
            return;
        }

        FindPlayer();
        EnterState(State.Patrol);
    }

    private void Update()
    {
        if (player == null && Time.time >= nextPlayerSearchTime)
        {
            FindPlayer();
        }

        bool canSeePlayer = CanSeePlayer();
        float playerDistance = canSeePlayer || player != null
            ? HorizontalDistanceToPlayer()
            : float.PositiveInfinity;

        if (canSeePlayer)
        {
            lastKnownPlayerPosition = player.position;
        }

        switch (CurrentState)
        {
            case State.Patrol:
                if (canSeePlayer)
                {
                    EnterState(State.Suspicion);
                }
                else
                {
                    UpdatePatrol();
                }
                break;

            case State.Suspicion:
                UpdateSuspicion(canSeePlayer);
                break;

            case State.Chase:
                UpdateChase(canSeePlayer, playerDistance);
                break;

            case State.Attack:
                UpdateAttack(playerDistance);
                break;

            case State.Return:
                if (canSeePlayer)
                {
                    EnterState(State.Chase);
                }
                else if (IsAtCurrentWaypoint())
                {
                    EnterState(State.Patrol);
                }
                break;
        }
    }

    public void TakePlayerHit()
    {
        if (health == null || health.Current <= 0)
        {
            return;
        }

        int damage = Mathf.Max(
            1,
            Mathf.CeilToInt(health.maxHealth * damageTakenPerPlayerHitFraction));
        health.TakeDamage(damage);
    }

    private void UpdateSuspicion(bool canSeePlayer)
    {
        FacePlayer();
        if (canSeePlayer)
        {
            suspicionLostTime = 0f;
            suspicionVisibleTime += Time.deltaTime;
            if (suspicionVisibleTime >= suspicionConfirmDuration)
            {
                EnterState(State.Chase);
            }

            return;
        }

        suspicionVisibleTime = 0f;
        suspicionLostTime += Time.deltaTime;
        if (suspicionLostTime >= suspicionLostDuration)
        {
            EnterState(State.Return);
        }
    }

    private void UpdateChase(bool canSeePlayer, float playerDistance)
    {
        if (canSeePlayer)
        {
            chaseLostTime = 0f;
            MoveAgent(lastKnownPlayerPosition);
            if (playerDistance <= attackRange)
            {
                EnterState(State.Attack);
            }

            return;
        }

        chaseLostTime += Time.deltaTime;
        MoveAgent(lastKnownPlayerPosition);
        if (chaseLostTime >= chaseLostDuration)
        {
            EnterState(State.Return);
        }
    }

    private void UpdateAttack(float playerDistance)
    {
        if (player == null)
        {
            EnterState(State.Return);
            return;
        }

        FacePlayer();
        if (playerDistance > attackExitRange)
        {
            EnterState(State.Chase);
            return;
        }

        if (Time.time >= nextAttackTime)
        {
            AttackPlayer();
        }
    }

    private void UpdatePatrol()
    {
        if (IsAtCurrentWaypoint())
        {
            patrolIndex = (patrolIndex + 1) % patrolWaypoints.Length;
            MoveAgent(patrolWaypoints[patrolIndex].position, true);
        }
    }

    private void EnterState(State newState)
    {
        if (hasEnteredState && CurrentState == newState)
        {
            return;
        }

        hasEnteredState = true;
        CurrentState = newState;
        suspicionVisibleTime = 0f;
        suspicionLostTime = 0f;
        chaseLostTime = 0f;

        if (agent == null || !agent.isOnNavMesh)
        {
            return;
        }

        switch (newState)
        {
            case State.Patrol:
                agent.isStopped = false;
                MoveAgent(patrolWaypoints[patrolIndex].position, true);
                break;

            case State.Suspicion:
            case State.Attack:
                agent.isStopped = true;
                agent.ResetPath();
                hasLastDestination = false;
                if (newState == State.Attack)
                {
                    nextAttackTime = Time.time;
                }
                break;

            case State.Chase:
                agent.isStopped = false;
                MoveAgent(lastKnownPlayerPosition, true);
                break;

            case State.Return:
                agent.isStopped = false;
                MoveAgent(patrolWaypoints[patrolIndex].position, true);
                break;
        }
    }

    private bool CanSeePlayer()
    {
        if (player == null || !player.gameObject.activeInHierarchy)
        {
            return false;
        }

        Vector3 horizontalDirection = player.position - transform.position;
        horizontalDirection.y = 0f;
        float distance = horizontalDirection.magnitude;
        if (distance > viewDistance)
        {
            return false;
        }

        Vector3 horizontalForward = transform.forward;
        horizontalForward.y = 0f;
        if (horizontalDirection.sqrMagnitude > 0.0001f &&
            Vector3.Angle(horizontalForward, horizontalDirection) > viewAngle * 0.5f)
        {
            return false;
        }

        Vector3 eyePosition = transform.position + Vector3.up * eyeHeight;
        Vector3 targetPosition = player.position + Vector3.up * playerTargetHeight;
        Vector3 rayDirection = targetPosition - eyePosition;
        float rayDistance = rayDirection.magnitude;
        if (rayDistance <= 0.0001f)
        {
            return true;
        }

        if (!Physics.Raycast(
                eyePosition,
                rayDirection / rayDistance,
                out RaycastHit hit,
                rayDistance,
                lineOfSightLayers,
                QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        return hit.collider.transform.root == player.root;
    }

    private void FindPlayer()
    {
        nextPlayerSearchTime = Time.time + 1f;
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject == null)
        {
            player = null;
            playerHealth = null;
            return;
        }

        player = playerObject.transform;
        playerHealth = playerObject.GetComponent<Health>();
        if (playerHealth == null)
        {
            playerHealth = playerObject.GetComponentInChildren<Health>();
        }

        if (playerHealth == null && !warnedMissingPlayerHealth)
        {
            Debug.LogError("A Sentinela encontrou o Bip, mas ele não possui Health.", playerObject);
            warnedMissingPlayerHealth = true;
        }
    }

    private void AttackPlayer()
    {
        if (hasAttackTrigger && animator != null)
        {
            animator.SetTrigger(AttackTrigger);
        }

        if (playerHealth != null)
        {
            int damage = Mathf.Max(
                1,
                Mathf.CeilToInt(playerHealth.maxHealth * playerMaxHealthDamageFraction));
            playerHealth.TakeDamage(damage);
        }

        nextAttackTime = Time.time + attackInterval;
    }

    private void FacePlayer()
    {
        if (player == null)
        {
            return;
        }

        Vector3 direction = player.position - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude <= 0.0001f)
        {
            return;
        }

        Quaternion targetRotation = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRotation,
            720f * Time.deltaTime);
    }

    private float HorizontalDistanceToPlayer()
    {
        Vector3 offset = player.position - transform.position;
        offset.y = 0f;
        return offset.magnitude;
    }

    private bool IsAtCurrentWaypoint()
    {
        if (agent == null || !agent.isOnNavMesh || patrolWaypoints.Length == 0)
        {
            return false;
        }

        Transform waypoint = patrolWaypoints[patrolIndex];
        if (agent.pathPending)
        {
            return false;
        }

        if (agent.hasPath)
        {
            return agent.remainingDistance <= agent.stoppingDistance + 0.15f;
        }

        return Vector3.Distance(transform.position, waypoint.position) <= agent.stoppingDistance + 0.15f;
    }

    private void MoveAgent(Vector3 destination, bool force = false)
    {
        if (agent == null || !agent.isOnNavMesh)
        {
            return;
        }

        if (!force && hasLastDestination &&
            (destination - lastDestination).sqrMagnitude < 0.16f)
        {
            return;
        }

        if (agent.SetDestination(destination))
        {
            lastDestination = destination;
            hasLastDestination = true;
        }
        else
        {
            Debug.LogWarning("A Sentinela não conseguiu definir o destino no NavMesh.", this);
        }
    }

    private bool PlaceAgentOnNavMesh()
    {
        if (agent.isOnNavMesh)
        {
            return true;
        }

        if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 2f, agent.areaMask) &&
            agent.Warp(hit.position))
        {
            return true;
        }

        Debug.LogError("A Sentinela não está próxima de um NavMesh válido. Gere o NavMesh e confira a posição.", this);
        return false;
    }

    private static bool HasAttackTrigger(Animator targetAnimator)
    {
        if (targetAnimator == null)
        {
            return false;
        }

        foreach (AnimatorControllerParameter parameter in targetAnimator.parameters)
        {
            if (parameter.nameHash == AttackTrigger &&
                parameter.type == AnimatorControllerParameterType.Trigger)
            {
                return true;
            }
        }

        return false;
    }
}
