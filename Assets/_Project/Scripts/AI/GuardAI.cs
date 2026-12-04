using UnityEngine;
using UnityEngine.AI;

public enum GuardState
{
    Patrol,
    Suspicious,
    Chase,
    Attack,
    Return
}

[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(Health))]
public class GuardAI : MonoBehaviour
{
    private static readonly int SpeedParameter = Animator.StringToHash("Speed");

    [Header("Patrulha")]
    public Transform[] waypoints = new Transform[0];
    [Min(0.1f)] public float patrolSpeed = 2f;

    [Header("Visão")]
    [Min(0.1f)] public float viewDistance = 12f;
    [Range(0f, 360f)] public float viewAngle = 60f;
    [Min(0f)] public float eyeHeight = 1.5f;
    [Min(0f)] public float targetHeight = 1f;
    public LayerMask obstacleMask = ~0;

    [Header("Tempos")]
    [Min(0f)] public float suspiciousConfirmTime = 1f;
    [Min(0f)] public float suspiciousLostTime = 2f;
    [Min(0f)] public float chaseLostTime = 4f;

    [Header("Perseguição")]
    [Min(0.1f)] public float chaseSpeed = 4.5f;
    [Min(0f)] public float attackRange = 2f;
    [Min(0f)] public float attackExitRange = 2.5f;

    [Header("Ataque")]
    [Min(1)] public int attackDamage = 10;
    [Min(0.01f)] public float attackInterval = 1.5f;

    [Header("Dano recebido")]
    [Range(0.01f, 1f)] public float damageTakenPerPlayerHitFraction = 0.5f;

    [Header("Referências")]
    public Animator animator;

    public GuardState CurrentState { get; private set; }

    private NavMeshAgent agent;
    private Health health;
    private Transform player;
    private Health playerHealth;
    private int waypointIndex;
    private int effectiveObstacleMask;
    private float visibleTime;
    private float lostTime;
    private float nextAttackTime;
    private float nextPlayerSearchTime;
    private Vector3 lastSeenPosition;
    private Vector3 lastDestination;
    private bool hasState;
    private bool hasLastDestination;
    private bool hasSpeedParameter;
    private bool warnedMissingPlayerHealth;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        health = GetComponent<Health>();
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>(true);
        }

        hasSpeedParameter = HasFloatParameter(animator, SpeedParameter);
        effectiveObstacleMask = GetObstacleMaskWithoutPlayer();
    }

    private void OnValidate()
    {
        int playerLayer = LayerMask.NameToLayer("Player");
        if (playerLayer >= 0)
        {
            obstacleMask = obstacleMask.value & ~(1 << playerLayer);
        }
    }

    private void Start()
    {
        if (waypoints == null || waypoints.Length == 0)
        {
            Debug.LogError("GuardAI precisa de pelo menos um waypoint.", this);
            enabled = false;
            return;
        }

        for (int i = 0; i < waypoints.Length; i++)
        {
            if (waypoints[i] == null)
            {
                Debug.LogError("GuardAI encontrou um waypoint nulo.", this);
                enabled = false;
                return;
            }
        }

        if (!PlaceAgentOnNavMesh())
        {
            enabled = false;
            return;
        }

        if (animator != null && !hasSpeedParameter)
        {
            Debug.LogWarning("O Animator do guarda não possui o parâmetro float Speed.", animator);
        }

        FindPlayer();
        lastSeenPosition = transform.position;
        ChangeState(GuardState.Patrol);
    }

    private void Update()
    {
        if (player == null && Time.time >= nextPlayerSearchTime)
        {
            FindPlayer();
        }

        bool canSeePlayer = CanSeePlayer();
        float playerDistance = player != null
            ? HorizontalDistanceToPlayer()
            : float.PositiveInfinity;
        if (canSeePlayer)
        {
            lastSeenPosition = player.position;
        }

        switch (CurrentState)
        {
            case GuardState.Patrol:
                if (canSeePlayer)
                {
                    ChangeState(GuardState.Suspicious);
                }
                else
                {
                    UpdatePatrol();
                }
                break;

            case GuardState.Suspicious:
                UpdateSuspicious(canSeePlayer);
                break;

            case GuardState.Chase:
                UpdateChase(canSeePlayer, playerDistance);
                break;

            case GuardState.Attack:
                UpdateAttack(playerDistance);
                break;

            case GuardState.Return:
                if (canSeePlayer)
                {
                    ChangeState(GuardState.Chase);
                }
                else if (IsAtCurrentWaypoint())
                {
                    ChangeState(GuardState.Patrol);
                }
                break;
        }

        UpdateAnimatorSpeed();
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

    private void UpdatePatrol()
    {
        if (!IsAtCurrentWaypoint())
        {
            return;
        }

        waypointIndex = (waypointIndex + 1) % waypoints.Length;
        MoveAgent(waypoints[waypointIndex].position, true);
    }

    private void UpdateSuspicious(bool canSeePlayer)
    {
        FacePosition(lastSeenPosition);
        if (canSeePlayer)
        {
            lostTime = 0f;
            visibleTime += Time.deltaTime;
            if (visibleTime >= suspiciousConfirmTime)
            {
                ChangeState(GuardState.Chase);
            }

            return;
        }

        visibleTime = 0f;
        lostTime += Time.deltaTime;
        if (lostTime >= suspiciousLostTime)
        {
            ChangeState(GuardState.Return);
        }
    }

    private void UpdateChase(bool canSeePlayer, float playerDistance)
    {
        agent.speed = chaseSpeed;
        MoveAgent(lastSeenPosition);
        if (canSeePlayer)
        {
            lostTime = 0f;
            if (playerDistance <= attackRange)
            {
                ChangeState(GuardState.Attack);
            }

            return;
        }

        lostTime += Time.deltaTime;
        if (lostTime >= chaseLostTime)
        {
            ChangeState(GuardState.Return);
        }
    }

    private void UpdateAttack(float playerDistance)
    {
        if (player == null)
        {
            ChangeState(GuardState.Return);
            return;
        }

        FacePosition(player.position);
        if (playerDistance > attackExitRange)
        {
            ChangeState(GuardState.Chase);
            return;
        }

        if (Time.time >= nextAttackTime)
        {
            AttackPlayer();
        }
    }

    private void ChangeState(GuardState next)
    {
        if (hasState && CurrentState == next)
        {
            return;
        }

        string previous = hasState ? CurrentState.ToString() : "None";
        CurrentState = next;
        hasState = true;
        visibleTime = 0f;
        lostTime = 0f;
        Debug.Log(name + ": " + previous + " -> " + next, this);

        if (agent == null || !agent.isOnNavMesh)
        {
            return;
        }

        switch (next)
        {
            case GuardState.Patrol:
                agent.speed = patrolSpeed;
                agent.isStopped = false;
                MoveAgent(waypoints[waypointIndex].position, true);
                break;

            case GuardState.Suspicious:
                agent.isStopped = true;
                agent.ResetPath();
                hasLastDestination = false;
                break;

            case GuardState.Chase:
                agent.speed = chaseSpeed;
                agent.isStopped = false;
                MoveAgent(lastSeenPosition, true);
                break;

            case GuardState.Attack:
                agent.isStopped = true;
                agent.ResetPath();
                hasLastDestination = false;
                nextAttackTime = Time.time;
                break;

            case GuardState.Return:
                agent.speed = patrolSpeed;
                agent.isStopped = false;
                MoveAgent(waypoints[waypointIndex].position, true);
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
        Vector3 targetPosition = player.position + Vector3.up * targetHeight;
        return !Physics.Linecast(
            eyePosition,
            targetPosition,
            effectiveObstacleMask,
            QueryTriggerInteraction.Ignore);
    }

    private int GetObstacleMaskWithoutPlayer()
    {
        int mask = obstacleMask.value;
        int playerLayer = LayerMask.NameToLayer("Player");
        int enemyLayer = LayerMask.NameToLayer("Enemy");
        if (playerLayer >= 0)
        {
            mask &= ~(1 << playerLayer);
        }

        if (enemyLayer >= 0)
        {
            mask &= ~(1 << enemyLayer);
        }

        return mask;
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
            Debug.LogError("O guarda encontrou o Bip, mas ele não possui Health.", playerObject);
            warnedMissingPlayerHealth = true;
        }
    }

    private void AttackPlayer()
    {
        if (playerHealth == null)
        {
            if (!warnedMissingPlayerHealth)
            {
                Debug.LogError("O guarda não pode causar dano: o Bip não possui Health.", this);
                warnedMissingPlayerHealth = true;
            }
        }
        else
        {
            playerHealth.TakeDamage(attackDamage);
        }

        nextAttackTime = Time.time + attackInterval;
    }

    private void FacePosition(Vector3 position)
    {
        Vector3 direction = position - transform.position;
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
        if (!agent.isOnNavMesh || waypoints.Length == 0)
        {
            return false;
        }

        Transform waypoint = waypoints[waypointIndex];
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
        if (!agent.isOnNavMesh)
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
            Debug.LogWarning("O guarda não conseguiu definir o destino no NavMesh.", this);
        }
    }

    private void UpdateAnimatorSpeed()
    {
        if (animator == null || !hasSpeedParameter || agent == null)
        {
            return;
        }

        float normalizedSpeed = agent.isStopped
            ? 0f
            : Mathf.Clamp01(agent.velocity.magnitude / Mathf.Max(chaseSpeed, 0.01f));
        animator.SetFloat(SpeedParameter, normalizedSpeed);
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

        Debug.LogError("O guarda precisa estar sobre um NavMesh válido.", this);
        return false;
    }

    private static bool HasFloatParameter(Animator targetAnimator, int parameterHash)
    {
        if (targetAnimator == null)
        {
            return false;
        }

        foreach (AnimatorControllerParameter parameter in targetAnimator.parameters)
        {
            if (parameter.nameHash == parameterHash &&
                parameter.type == AnimatorControllerParameterType.Float)
            {
                return true;
            }
        }

        return false;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Vector3 origin = transform.position + Vector3.up * eyeHeight;
        Vector3 forward = transform.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude <= 0.0001f)
        {
            forward = Vector3.forward;
        }

        forward.Normalize();
        int segments = 24;
        Vector3 previousPoint = origin;
        for (int i = 0; i <= segments; i++)
        {
            float angle = Mathf.Lerp(-viewAngle * 0.5f, viewAngle * 0.5f, i / (float)segments);
            Vector3 direction = Quaternion.AngleAxis(angle, Vector3.up) * forward;
            Vector3 point = origin + direction * viewDistance;
            if (i == 0 || i == segments)
            {
                Gizmos.DrawLine(origin, point);
            }

            if (i > 0)
            {
                Gizmos.DrawLine(previousPoint, point);
            }

            previousPoint = point;
        }
    }
}
