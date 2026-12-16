using UnityEngine;
using UnityEngine.AI;
using System.Linq;

[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(Health))]
public class GuardAI : MonoBehaviour
{
    public enum State { Patrol, Suspicion, Chase, Attack, Return }

    [Header("Patrulha")]
    public Transform[] patrolWaypoints = new Transform[0];

    [Header("Visão")]
    [Min(0.1f)] public float viewDistance = 12f;
    [Range(0f, 360f)] public float viewAngle = 60f;
    [Min(0f)] public float eyeHeight = 1.5f;
    [Min(0f)] public float targetHeight = 1f;
    public LayerMask obstacleMask = ~0;

    [Header("Tempos")]
    [Min(0f)] public float suspicionConfirmDuration = 1f;
    [Min(0f)] public float suspicionLostDuration = 2f;
    [Min(0f)] public float chaseLostDuration = 4f;

    [Header("Combate")]
    [Min(0f)] public float attackRange = 2f;
    [Min(0f)] public float attackExitRange = 2.5f;
    [Min(0.01f)] public float attackInterval = 1.5f;
    [Range(0.01f, 1f)] public float damagePerHitFraction = 0.5f;
    [Min(1)] public int attackDamage = 10;
    public Animator animator;

    [Header("Depuração")]
    public bool debugLogs = false;

    public State CurrentState { get; private set; }

    private NavMeshAgent agent;
    private Health health;
    private Transform player;
    private Health playerHealth;
    private int patrolIndex;
    private float suspicionTimer;
    private float chaseTimer;
    private float nextAttackTime;
    private float nextSearchTime;
    private Vector3 lastSeenPos;
    private static readonly int SpeedParameter = Animator.StringToHash("Speed");
    private bool hasEnteredState;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        health = GetComponent<Health>();
        if (animator == null)
            animator = GetComponentInChildren<Animator>(true);

        if (GetComponent<SentinelHealthBar>() == null)
        {
            gameObject.AddComponent<SentinelHealthBar>();
        }

        if (GetComponent<EnemyEnergyShooter>() == null)
        {
            gameObject.AddComponent<EnemyEnergyShooter>();
        }

        if (GetComponent<SentinelHealDrop>() == null)
        {
            gameObject.AddComponent<SentinelHealDrop>();
        }
    }

    private void Start()
    {
        ResolvePatrolWaypoints();

        if (patrolWaypoints == null || patrolWaypoints.Length == 0)
        {
            Debug.LogError("GuardAI precisa de pelo menos um waypoint.", this);
            enabled = false;
            return;
        }

        if (!agent.isOnNavMesh)
        {
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 5f, NavMesh.AllAreas))
            {
                agent.Warp(hit.position);
            }
            else
            {
                Debug.LogError("GuardAI precisa estar sobre um NavMesh.", this);
                enabled = false;
                return;
            }
        }

        FindClosestWaypoint();
        EnterState(State.Patrol);
    }

    private void Update()
    {
        if (player == null && Time.time >= nextSearchTime)
            FindPlayer();

        bool seesPlayer = CanSeePlayer();
        float dist = player != null ? HorizontalDistanceToPlayer() : float.PositiveInfinity;

        if (seesPlayer)
            lastSeenPos = player.position;

        switch (CurrentState)
        {
            case State.Patrol:
                if (seesPlayer) EnterState(State.Suspicion);
                else UpdatePatrol();
                break;

            case State.Suspicion:
                UpdateSuspicion(seesPlayer);
                break;

            case State.Chase:
                UpdateChase(seesPlayer, dist);
                break;

            case State.Attack:
                UpdateAttack(dist);
                break;

            case State.Return:
                if (seesPlayer) EnterState(State.Chase);
                else if (IsAtWaypoint()) EnterState(State.Patrol);
                break;
        }
    }

    public void TakePlayerHit()
    {
        if (health == null || health.Current <= 0) return;
        int dmg = Mathf.Max(1, Mathf.CeilToInt(health.maxHealth * damagePerHitFraction));
        health.TakeDamage(dmg);
    }

    private void UpdatePatrol()
    {
        if (patrolWaypoints == null || patrolWaypoints.Length == 0)
        {
            ResolvePatrolWaypoints();
            if (patrolWaypoints == null || patrolWaypoints.Length == 0)
            {
                agent.isStopped = true;
                return;
            }
        }

        if (IsAtWaypoint())
        {
            patrolIndex = (patrolIndex + 1) % patrolWaypoints.Length;
            MoveTo(patrolWaypoints[patrolIndex].position);
        }

        if (animator != null)
        {
            animator.SetFloat(SpeedParameter, agent.velocity.magnitude);
        }
    }

    private void UpdateSuspicion(bool seesPlayer)
    {
        FacePlayer();
        if (seesPlayer)
        {
            chaseTimer = 0f;
            suspicionTimer += Time.deltaTime;
            if (suspicionTimer >= suspicionConfirmDuration)
                EnterState(State.Chase);
        }
        else
        {
            suspicionTimer = 0f;
            chaseTimer += Time.deltaTime;
            if (chaseTimer >= suspicionLostDuration)
                EnterState(State.Return);
        }
    }

    private void UpdateChase(bool seesPlayer, float dist)
    {
        if (seesPlayer)
        {
            chaseTimer = 0f;
            MoveTo(lastSeenPos);
            if (dist <= attackRange) EnterState(State.Attack);
        }
        else
        {
            chaseTimer += Time.deltaTime;
            MoveTo(lastSeenPos);
            if (chaseTimer >= chaseLostDuration) EnterState(State.Return);
        }
    }

    private void UpdateAttack(float dist)
    {
        if (player == null) { EnterState(State.Return); return; }

        FacePlayer();
        if (dist > attackExitRange) { EnterState(State.Chase); return; }

        if (Time.time >= nextAttackTime)
            AttackPlayer();
    }

    private void EnterState(State newState)
    {
        if (hasEnteredState && CurrentState == newState) return;
        hasEnteredState = true;
        CurrentState = newState;
        suspicionTimer = 0f;
        chaseTimer = 0f;

        switch (newState)
        {
            case State.Patrol:
                agent.isStopped = false;
                MoveTo(patrolWaypoints[patrolIndex].position);
                break;
            case State.Suspicion:
            case State.Attack:
                agent.isStopped = true;
                agent.ResetPath();
                break;
            case State.Chase:
                agent.isStopped = false;
                MoveTo(lastSeenPos);
                break;
            case State.Return:
                agent.isStopped = false;
                MoveTo(patrolWaypoints[patrolIndex].position);
                break;
        }

        if (debugLogs)
        {
            Debug.Log($"{name}: estado = {newState}");
        }
    }

    private bool CanSeePlayer()
    {
        if (player == null || !player.gameObject.activeInHierarchy) return false;

        Vector3 dir = player.position - transform.position;
        dir.y = 0f;
        float d = dir.magnitude;
        if (d > viewDistance) return false;

        Vector3 forward = transform.forward; forward.y = 0f;
        if (dir.sqrMagnitude > 0.0001f &&
            Vector3.Angle(forward, dir) > viewAngle * 0.5f) return false;

        Vector3 eye = transform.position + Vector3.up * eyeHeight;
        Vector3 target = player.position + Vector3.up * targetHeight;
        Vector3 rayDir = target - eye;
        float rayDist = rayDir.magnitude;
        if (rayDist <= 0.0001f) return true;

        int mask = obstacleMask.value;
        int playerLayer = LayerMask.NameToLayer("Player");
        if (playerLayer >= 0) mask &= ~(1 << playerLayer);

        return !Physics.Linecast(eye, target, mask, QueryTriggerInteraction.Ignore);
    }

    private void FindPlayer()
    {
        nextSearchTime = Time.time + 1f;
        GameObject go = GameObject.FindGameObjectWithTag("Player");
        if (go == null) { player = null; playerHealth = null; return; }

        player = go.transform;
        playerHealth = go.GetComponent<Health>() ?? go.GetComponentInChildren<Health>();
    }

    private void AttackPlayer()
    {
        if (playerHealth != null)
        {
            playerHealth.TakeDamage(attackDamage);
        }

        nextAttackTime = Time.time + attackInterval;
    }

    private void FacePlayer()
    {
        if (player == null) return;
        Vector3 dir = player.position - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude <= 0.0001f) return;

        Quaternion rot = Quaternion.LookRotation(dir);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, rot, 720f * Time.deltaTime);
    }

    private float HorizontalDistanceToPlayer()
    {
        Vector3 off = player.position - transform.position;
        off.y = 0f;
        return off.magnitude;
    }

    private bool IsAtWaypoint()
    {
        if (!agent.isOnNavMesh || patrolWaypoints.Length == 0) return false;
        if (agent.pathPending) return false;

        Transform wp = patrolWaypoints[patrolIndex];
        if (agent.hasPath)
            return agent.remainingDistance <= agent.stoppingDistance + 0.15f;

        return Vector3.Distance(transform.position, wp.position) <= agent.stoppingDistance + 0.15f;
    }

    private void MoveTo(Vector3 destination)
    {
        if (!agent.isOnNavMesh) return;
        agent.SetDestination(destination);
    }

    private void FindClosestWaypoint()
    {
        patrolIndex = 0;
        float bestDist = float.PositiveInfinity;
        for (int i = 0; i < patrolWaypoints.Length; i++)
        {
            float d = (transform.position - patrolWaypoints[i].position).sqrMagnitude;
            if (d < bestDist) { bestDist = d; patrolIndex = i; }
        }
    }

    private void ResolvePatrolWaypoints()
    {
        if (patrolWaypoints != null && patrolWaypoints.Length > 0)
        {
            return;
        }

        Transform patio = null;
        foreach (GameObject root in gameObject.scene.GetRootGameObjects())
        {
            foreach (Transform candidate in root.GetComponentsInChildren<Transform>(true))
            {
                if (candidate.name == "Zona2_Patio")
                {
                    patio = candidate;
                    break;
                }
            }

            if (patio != null)
            {
                break;
            }
        }

        if (patio == null)
        {
            return;
        }

        string routeName;
        if (name.EndsWith("_A")) routeName = "Route_A";
        else if (name.EndsWith("_B")) routeName = "Route_B";
        else if (name.EndsWith("_C")) routeName = "Route_C";
        else if (name.EndsWith("_D")) routeName = "Route_D";
        else routeName = null;

        if (routeName == null)
        {
            return;
        }

        Transform route = patio.Find(routeName);
        if (route == null)
        {
            return;
        }

        patrolWaypoints = route.GetComponentsInChildren<Transform>(true)
            .Where(transform => transform.parent == route)
            .ToArray();
    }
}
