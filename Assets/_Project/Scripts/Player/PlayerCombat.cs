using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerCombat : MonoBehaviour
{
    private static readonly int AttackTrigger = Animator.StringToHash("Attack");
    private const string AttackActionPath = "Player/Attack";
    private const string PulseActionPath = "Player/Pulse";

    [Header("Combate corpo a corpo")]
    public Animator animator;
    public Transform hitPoint;
    public LayerMask enemyLayers;
    [Min(0.1f)] public float meleeRadius = 0.8f;
    [Min(1)] public int meleeDamage = 20;

    [Header("Pulso de Luz")]
    public Transform firePoint;
    public GameObject lightPulsePrefab;
    [Min(0f)] public float pulseCooldown = 0.5f;
    [Min(0f)] public float pulseSpeed = 36f;

    private readonly HashSet<Health> damagedEnemies = new HashSet<Health>();
    private InputAction attackAction;
    private InputAction pulseAction;
    private float nextPulseTime;
    private bool enabledAttackAction;
    private bool enabledPulseAction;

    private void Awake()
    {
        if (GetComponentInParent<TrainingDummy>() != null || !IsPlayerHierarchy())
        {
            Debug.LogError("PlayerCombat só pode ser usado no Bip.", this);
            enabled = false;
            return;
        }

        if (animator == null)
            animator = GetComponent<Animator>();

        if (animator == null || hitPoint == null || firePoint == null || lightPulsePrefab == null)
        {
            Debug.LogError("PlayerCombat precisa do Animator, HitPoint, FirePoint e prefab do LightPulse vinculados.", this);
            enabled = false;
            return;
        }

        if (enemyLayers.value == 0)
        {
            Debug.LogError("PlayerCombat precisa da camada Enemy configurada em enemyLayers.", this);
            enabled = false;
            return;
        }

        InputActionAsset actions = InputSystem.actions;
        if (actions == null)
        {
            Debug.LogError("Não há um Input Actions Asset configurado no projeto.", this);
            enabled = false;
            return;
        }

        attackAction = actions.FindAction(AttackActionPath, false);
        pulseAction = actions.FindAction(PulseActionPath, false);
        if (attackAction == null || pulseAction == null)
        {
            Debug.LogError("As ações Player/Attack e Player/Pulse precisam existir no Input Actions Asset.", this);
            enabled = false;
        }
    }

    private bool IsPlayerHierarchy()
    {
        Transform ancestor = transform;
        while (ancestor != null)
        {
            if (ancestor.CompareTag("Player") || ancestor.name == "Bip")
                return true;
            ancestor = ancestor.parent;
        }
        return false;
    }

    private void OnEnable()
    {
        EnableAction(attackAction, ref enabledAttackAction);
        EnableAction(pulseAction, ref enabledPulseAction);
    }

    private void OnDisable()
    {
        DisableAction(attackAction, ref enabledAttackAction);
        DisableAction(pulseAction, ref enabledPulseAction);
    }

    private void Update()
    {
        if (!QuestFlags.HasCombat)
            return;

        if (attackAction.WasPressedThisFrame())
            Attack();

        if (pulseAction.WasPressedThisFrame())
            Pulse();
    }

    public void Attack()
    {
        if (!QuestFlags.HasCombat) return;
        animator.SetTrigger(AttackTrigger);
    }

    public void DealMeleeDamage()
    {
        if (!QuestFlags.HasCombat) return;

        Collider[] hits = Physics.OverlapSphere(hitPoint.position, meleeRadius, enemyLayers);

        damagedEnemies.Clear();
        foreach (Collider hit in hits)
        {
            Health health = hit.GetComponentInParent<Health>();
            if (health != null && damagedEnemies.Add(health))
            {
                GuardAI guard = health.GetComponent<GuardAI>();
                if (guard != null)
                {
                    guard.TakePlayerHit();
                }
                else
                {
                    SentinelAI sentinel = health.GetComponent<SentinelAI>();
                    if (sentinel != null)
                    {
                        sentinel.TakePlayerHit();
                    }
                    else
                    {
                        health.TakeDamage(meleeDamage);
                    }
                }
            }
        }
    }

    public void Pulse()
    {
        if (!QuestFlags.HasCombat || !QuestFlags.HasLightPulse || Time.time < nextPulseTime)
            return;

        GameObject pulse = Instantiate(lightPulsePrefab, firePoint.position, firePoint.rotation);
        Rigidbody body = pulse.GetComponent<Rigidbody>();
        if (body == null)
        {
            Debug.LogError("O prefab LightPulse precisa de um Rigidbody.", pulse);
            Destroy(pulse);
            return;
        }

        body.linearVelocity = firePoint.forward * pulseSpeed;
        nextPulseTime = Time.time + pulseCooldown;
    }

    private static void EnableAction(InputAction action, ref bool enabledByThisComponent)
    {
        if (action != null && !action.enabled)
        {
            action.Enable();
            enabledByThisComponent = true;
        }
    }

    private static void DisableAction(InputAction action, ref bool enabledByThisComponent)
    {
        if (action != null && enabledByThisComponent)
        {
            action.Disable();
            enabledByThisComponent = false;
        }
    }
}
