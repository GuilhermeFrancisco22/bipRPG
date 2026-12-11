using UnityEngine;
using System.Collections.Generic;

// --- ESTADOS DE TRANSIÇÃO E REAÇÃO ---

public class SleepState : BossState
{
    public SleepState(BossController b) : base(b) { }
    public override void Enter()
    {
        base.Enter();
        boss.agent.isStopped = true;
    }

    protected override void OnTick()
    {
        if (boss.wakeUp) Go(new AwakenState(boss));
    }

    public override void Exit() => boss.agent.isStopped = false;
}

public class AwakenState : BossState
{
    public AwakenState(BossController b) : base(b) { }
    public override void Enter()
    {
        base.Enter();
        boss.health.invulnerable = true;
        boss.animator.SetTrigger("Awaken");
    }
    protected override void OnTick() => ChaseAfter(boss.awakenTime);
    public override void Exit() => boss.health.invulnerable = false;
}

// --- ESTADO PRINCIPAL DE MOVIMENTAÇÃO ---

public class ChaseState : BossState
{
    public ChaseState(BossController b) : base(b) { }
    protected override void OnTick()
    {
        if (!boss.player)
        {
            boss.wakeUp = false;
            Go(new SleepState(boss));
            return;
        }
        
        float dist = Vector3.Distance(boss.transform.position, boss.player.position);
        boss.SetDestinationInsideArena(boss.player.position);
        boss.animator.SetFloat("Speed", boss.agent.velocity.magnitude / boss.agent.speed);

        // Árvore de Decisão
        if (dist <= boss.shieldRange)
        {
            Go(new ShieldBashState(boss));
        }
        else if (boss.Phase == 2 && !boss.Summoned)
        {
            Go(new SummonState(boss));
        }
        else if (boss.Phase == 2 && Time.time >= boss.NextSpikes)
        {
            Go(new SpikeRainState(boss));
        }
        else if (dist > boss.shieldRange &&
                 dist <= boss.chargeRange &&
                 Time.time >= boss.NextCharge)
        {
            int charges = boss.Phase == 1 ? 1 : 2;
            Go(new ChargeState(boss, charges));
        }
    }
}

// --- ESTADOS DE ATAQUE ---

public class ShieldBashState : BossState
{
    private bool damaged;
    private BossAttackTelegraph warning;

    public ShieldBashState(BossController b) : base(b) { }
    public override void Enter()
    {
        base.Enter();
        boss.agent.isStopped = true;
        if (boss.agent.isOnNavMesh)
        {
            boss.agent.ResetPath();
            boss.agent.velocity = Vector3.zero;
        }
        boss.animator.SetTrigger("Strike");
        warning = BossAttackTelegraph.Create("BossShieldWarning");
        warning.DrawCircle(boss.transform.position + Vector3.up * 0.06f, 4.5f, 0.14f);
    }
    protected override void OnTick()
    {
        if (!damaged && time >= 1.0f)
        {
            boss.HitPlayer(boss.shieldDamage, 4.5f);
            damaged = true;
        }
        ChaseAfter(1.4f);
    }

    public override void Exit()
    {
        boss.agent.isStopped = false;
        if (warning != null)
        {
            Object.Destroy(warning.gameObject);
        }
    }
}

public class ChargeState : BossState
{
    private int remainingCharges;
    private Vector3 targetDir;
    private bool damagedInThisCharge;
    private bool isMoving;
    private BossAttackTelegraph warning;

    public ChargeState(BossController b, int count) : base(b) => remainingCharges = count;

    public override void Enter()
    {
        base.Enter();
        boss.agent.isStopped = true;
        if (boss.agent.isOnNavMesh)
        {
            boss.agent.ResetPath();
            boss.agent.velocity = Vector3.zero;
        }
        damagedInThisCharge = false;
        isMoving = false;
        boss.animator.SetTrigger("Charge");
        warning = BossAttackTelegraph.Create("BossChargeWarning");
    }

    protected override void OnTick()
    {
        if (!boss.player)
        {
            boss.wakeUp = false;
            Go(new SleepState(boss));
            return;
        }

        if (time < 1.0f) // Mira
        {
            boss.FacePlayer();
            UpdateWarning(boss.transform.forward);
        }
        else if (time < 2.8f) // Avanço (1s mira + 1.8s movimento)
        {
            if (!isMoving)
            {
                targetDir = boss.transform.forward;
                isMoving = true;
                boss.agent.isStopped = false;
            }

            UpdateWarning(targetDir);
            if (!boss.DashWithinArena(targetDir, boss.chargeSpeed))
            {
                FinishCharge();
                return;
            }

            float hitRange = boss.WorldHitboxRadius + 1f;
            if (!damagedInThisCharge &&
                Vector3.Distance(boss.transform.position, boss.player.position) < hitRange)
            {
                boss.HitPlayer(boss.chargeDamage, hitRange);
                damagedInThisCharge = true;
            }
        }
        else // Fim de uma investida
        {
            FinishCharge();
        }
    }

    public override void Exit()
    {
        if (boss.agent.isOnNavMesh)
        {
            boss.agent.ResetPath();
            boss.agent.velocity = Vector3.zero;
        }
        boss.agent.isStopped = false;
        if (warning != null)
        {
            Object.Destroy(warning.gameObject);
        }
    }

    private void UpdateWarning(Vector3 direction)
    {
        if (warning == null)
        {
            return;
        }

        direction.y = 0f;
        if (direction.sqrMagnitude <= 0.0001f)
        {
            return;
        }

        direction.Normalize();
        Vector3 start = boss.transform.position + Vector3.up * 0.08f;
        float distance = Mathf.Min(boss.chargeSpeed * 1.8f, boss.arenaRadius);
        Vector3 end = boss.LimitPositionToArena(start + direction * distance);
        warning.DrawLine(start, end, boss.chargeTelegraphWidth);
    }

    private void FinishCharge()
    {
        remainingCharges--;
        if (remainingCharges > 0)
        {
            Go(new ChargeState(boss, remainingCharges));
        }
        else
        {
            boss.NextCharge = Time.time + boss.chargeCooldown;
            Go(new RecoverState(boss));
        }
    }
}

// --- ESTADOS DE VULNERABILIDADE E REAÇÃO ---

public class RecoverState : BossState
{
    public RecoverState(BossController b) : base(b) { }
    public override void Enter()
    {
        base.Enter();
        boss.CanBeStunned = true;
    }
    protected override void OnTick() => ChaseAfter(1.5f);
    public override void Exit() => boss.CanBeStunned = false;
}

public class StunState : BossState
{
    public StunState(BossController b) : base(b) { }
    public override void Enter()
    {
        base.Enter();
        boss.agent.isStopped = true;
        boss.animator.SetTrigger("Stunned");
        boss.health.damageMultiplier = 2f;
    }
    protected override void OnTick() => ChaseAfter(3.0f);
    public override void Exit()
    {
        boss.agent.isStopped = false;
        boss.health.damageMultiplier = 1f;
    }
}

// --- FASE 2 E FINALIZAÇÃO ---

public class RoarState : BossState 
{ 
    public RoarState(BossController b) : base(b) { } 
    public override void Enter()
    {
        base.Enter();
        boss.agent.isStopped = true;
        boss.health.invulnerable = true;
        boss.animator.SetTrigger("Roar");
    }
    protected override void OnTick() => ChaseAfter(2.0f); 
    public override void Exit()
    {
        boss.health.invulnerable = false;
        boss.agent.isStopped = false;
    }
}

public class SpikeRainState : BossState 
{ 
    public SpikeRainState(BossController b) : base(b) { } 
    public override void Enter()
    {
        base.Enter();
        boss.agent.isStopped = true;
        if (boss.agent.isOnNavMesh)
        {
            boss.agent.ResetPath();
            boss.agent.velocity = Vector3.zero;
        }
        boss.animator.SetTrigger("Slam");
        boss.NextSpikes = Time.time + boss.spikeCooldown;

        if (boss.player && boss.spikePrefab)
        {
            for (int i = 0; i < 5; i++)
            {
                Vector2 randomCircle = Random.insideUnitCircle * 4f;
                Vector3 spawnPos = boss.player.position + new Vector3(randomCircle.x, 0, randomCircle.y);
                Object.Instantiate(boss.spikePrefab, spawnPos, Quaternion.identity);
            }
        }
    }
    protected override void OnTick() => ChaseAfter(1.2f);
    public override void Exit() => boss.agent.isStopped = false;
}

public class SummonState : BossState 
{ 
    public SummonState(BossController b) : base(b) { } 
    public override void Enter()
    {
        base.Enter();
        boss.animator.SetTrigger("Summon");
        boss.Summoned = true;
        boss.agent.isStopped = true;

        if (boss.guardPrefab && boss.summonPoints != null)
        {
            foreach (var point in boss.summonPoints)
            {
                if (!point) continue;
                GameObject guard = Object.Instantiate(boss.guardPrefab, point.position, point.rotation);
                Transform[] patrolWaypoints = GetPatrolWaypoints(guard.transform);
                GuardAI guardAI = guard.GetComponent<GuardAI>();
                if (guardAI != null)
                {
                    guardAI.patrolWaypoints = patrolWaypoints;
                }

                SentinelAI ai = guard.GetComponent<SentinelAI>();
                if (ai != null)
                {
                    ai.patrolWaypoints = patrolWaypoints;
                }
            }
        }
    }
    protected override void OnTick() => ChaseAfter(1.5f); 
    public override void Exit() => boss.agent.isStopped = false;

    private Transform[] GetPatrolWaypoints(Transform fallback)
    {
        List<Transform> waypoints = new List<Transform>();
        if (boss.summonPoints != null)
        {
            foreach (Transform point in boss.summonPoints)
            {
                if (point != null)
                {
                    waypoints.Add(point);
                }
            }
        }

        return waypoints.Count > 0 ? waypoints.ToArray() : new[] { fallback };
    }
}

public class DeathState : BossState 
{ 
    private const float DisappearDelay = 1.5f;
    private float elapsed;

    public DeathState(BossController b) : base(b) { } 
    public override void Enter() 
    { 
        base.Enter();
        elapsed = 0f;
        if (boss.animator != null)
        {
            boss.animator.updateMode = AnimatorUpdateMode.UnscaledTime;
        }

        boss.animator.SetTrigger("Death"); 
        boss.agent.isStopped = true;
        if (boss.agent.isOnNavMesh)
        {
            boss.agent.ResetPath();
        }

        foreach (Collider collider in boss.GetComponentsInChildren<Collider>(true))
        {
            collider.enabled = false;
        }

        QuestFlags.BossDefeated = true;

    }
    protected override void OnTick()
    {
        elapsed += Time.unscaledDeltaTime;
        if (elapsed >= DisappearDelay)
        {
            Object.Destroy(boss.gameObject);
        }
    }
}