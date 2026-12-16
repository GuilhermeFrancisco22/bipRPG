using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

public class BossController : MonoBehaviour, IStunnable
{
    [Header("Referências")]
    public Animator animator;
    public Health health;
    public NavMeshAgent agent;
    public Transform player;

    [Header("Combate - Alcance")]
    public float shieldRange = 4f;
    public float chargeRange = 10f;

    [Header("Combate - Valores")]
    public float chargeSpeed = 14f;
    public float chargeCooldown = 6f;
    public float spikeCooldown = 8f;
    public int shieldDamage = 20;
    public int chargeDamage = 30;
    [Min(0.1f)] public float chargeTelegraphWidth = 2f;

    [Header("Prefabs")]
    public GameObject spikePrefab;
    public GameObject guardPrefab;

    [Header("Configuração")]
    public Transform[] summonPoints;
    public bool wakeUp;
    public float awakenTime = 2f;

    [Header("Depuração")]
    public bool debugLogs = false;

    [Header("Limites da arena")]
    public Vector3 arenaCenter;
    [Min(1f)] public float arenaRadius = 14f;
    [Min(1f)] public float wakeRadius = 5f;

    public int Phase { get; private set; } = 1;
    public bool CanBeStunned { get; set; }
    public bool Summoned { get; set; }
    public float NextCharge { get; set; }
    public float NextSpikes { get; set; }

    private IState currentState;
    private CapsuleCollider bodyCollider;

    public float WorldHitboxRadius
    {
        get
        {
            if (bodyCollider == null)
            {
                bodyCollider = GetComponent<CapsuleCollider>();
            }

            if (bodyCollider == null)
            {
                return agent != null ? agent.radius : 0.5f;
            }

            Vector3 scale = transform.lossyScale;
            return bodyCollider.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
        }
    }

    private void Start()
    {
        if (agent == null)
        {
            agent = GetComponent<NavMeshAgent>();
        }

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>(true);
        }

        if (agent != null)
        {
            agent.updatePosition = true;
            if (agent.enabled && !agent.isOnNavMesh && !TryRecoverAgentToNavMesh())
            {
                Debug.LogError("Imperador Rubro precisa iniciar sobre o NavMesh para conseguir se mover.", this);
            }
        }

        if (animator != null)
        {
            animator.applyRootMotion = false;
        }

        if (health != null)
        {
            health.OnChanged.AddListener(CheckPhase);
            health.OnDeath.AddListener(() =>
            {
                if (currentState is not DeathState)
                    ChangeState(new DeathState(this));
            });
        }

        ChangeState(new SleepState(this));
    }

    private void Update()
    {
#if UNITY_EDITOR
        var keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.f1Key.wasPressedThisFrame)
                wakeUp = true;

            if (keyboard.f2Key.wasPressedThisFrame && health != null)
                health.TakeDamage(50);

            if (keyboard.f3Key.wasPressedThisFrame)
                TryStun();
        }
#endif

        currentState?.Tick();
        KeepInsideArena();
    }

    public void ChangeState(IState next)
    {
        if (currentState is DeathState && next is not DeathState) return;

        currentState?.Exit();
        currentState = next;
        if (debugLogs)
        {
            Debug.Log($"Boss: {next.GetType().Name}");
        }
        currentState.Enter();
    }

    private void CheckPhase(int current, int max)
    {
        if (health != null && health.Current <= 0) return;

        if (Phase == 1 && current <= max * 0.5f)
        {
            Phase = 2;
            ChangeState(new RoarState(this));
        }
    }

    public void TryStun()
    {
        if (CanBeStunned) ChangeState(new StunState(this));
    }

    public void FacePlayer()
    {
        if (!player) return;
        Vector3 dir = (player.position - transform.position).normalized;
        dir.y = 0;
        if (dir != Vector3.zero) transform.rotation = Quaternion.LookRotation(dir);
    }

    public bool IsInsideArena(Vector3 position)
    {
        if (arenaRadius <= 0f)
        {
            return true;
        }

        Vector2 offset = new Vector2(
            position.x - arenaCenter.x,
            position.z - arenaCenter.z);
        float allowedRadius = Mathf.Max(
            0f,
            arenaRadius - (agent != null ? agent.radius : 0f) - 0.25f);
        return offset.sqrMagnitude <= allowedRadius * allowedRadius;
    }

    public void SetDestinationInsideArena(Vector3 destination)
    {
        if (agent == null || !agent.isOnNavMesh)
        {
            return;
        }

        Vector3 target = ClampToArena(destination);
        if (!NavMesh.SamplePosition(target, out NavMeshHit hit, 2f, agent.areaMask))
        {
            agent.ResetPath();
            return;
        }

        agent.SetDestination(ClampToArena(hit.position));
    }

    public bool DashWithinArena(Vector3 direction, float speed)
    {
        if (agent == null || !agent.enabled || Time.deltaTime <= 0f)
        {
            return false;
        }

        if (!agent.isOnNavMesh && !TryRecoverAgentToNavMesh())
        {
            Debug.LogError("Dash do Imperador Rubro cancelado: o agente está fora do NavMesh.", this);
            return false;
        }

        direction.y = 0f;
        if (direction.sqrMagnitude <= 0.0001f)
        {
            return false;
        }

        direction.Normalize();
        Vector3 currentPosition = agent.nextPosition;
        agent.isStopped = false;
        agent.updatePosition = true;

        Vector3 target = ClampToArena(
            currentPosition + direction * Mathf.Max(0f, speed) * Time.deltaTime);
        if (NavMesh.Raycast(currentPosition, target, out NavMeshHit obstacle, agent.areaMask))
        {
            target = ClampToArena(obstacle.position);
        }

        Vector3 displacement = target - currentPosition;
        if (displacement.sqrMagnitude > 0.0001f)
        {
            agent.Move(displacement);
        }

        return true;
    }

    public Vector3 LimitPositionToArena(Vector3 position)
    {
        return ClampToArena(position);
    }

    private Vector3 ClampToArena(Vector3 position)
    {
        if (arenaRadius <= 0f)
        {
            return position;
        }

        Vector2 offset = new Vector2(
            position.x - arenaCenter.x,
            position.z - arenaCenter.z);
        float safeRadius = Mathf.Max(
            0f,
            arenaRadius - (agent != null ? agent.radius : 0f) - 0.25f);

        if (offset.sqrMagnitude > safeRadius * safeRadius)
        {
            offset = offset.normalized * safeRadius;
            position.x = arenaCenter.x + offset.x;
            position.z = arenaCenter.z + offset.y;
        }

        return position;
    }

    private void KeepInsideArena()
    {
        if (agent == null)
        {
            return;
        }

        if (!agent.isOnNavMesh && !TryRecoverAgentToNavMesh())
        {
            return;
        }

        if (IsInsideArena(transform.position))
        {
            return;
        }

        Vector3 target = ClampToArena(transform.position);
        if (!NavMesh.SamplePosition(target, out NavMeshHit hit, 2f, agent.areaMask))
        {
            return;
        }

        agent.Warp(ClampToArena(hit.position));
    }

    private bool TryRecoverAgentToNavMesh()
    {
        Vector3 target = ClampToArena(transform.position);
        if (!NavMesh.SamplePosition(target, out NavMeshHit hit, 2f, agent.areaMask))
        {
            return false;
        }

        return agent.Warp(hit.position);
    }

    public void HitPlayer(int damage, float range)
    {
        if (player && Vector3.Distance(transform.position, player.position) <= range)
        {
            Health pHp = player.GetComponent<Health>();
            if (pHp) pHp.TakeDamage(damage);
        }
    }
}

