using UnityEngine;

public class BossWakeTrigger : MonoBehaviour
{
    public BossController boss;

    private void Awake()
    {
        if (boss == null)
        {
            boss = GetComponentInParent<BossController>();
        }

        if (boss == null)
        {
            Debug.LogError("BossWakeTrigger não encontrou um BossController no objeto pai.", this);
            enabled = false;
            return;
        }

        bool hasTriggerCollider = false;
        foreach (Collider triggerCollider in GetComponents<Collider>())
        {
            if (triggerCollider.isTrigger)
            {
                hasTriggerCollider = true;
                break;
            }
        }

        if (!hasTriggerCollider)
        {
            Debug.LogError("BossWakeTrigger precisa de um Collider marcado como Is Trigger.", this);
            enabled = false;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        TryWakeBoss(other);
    }

    private void OnTriggerStay(Collider other)
    {
        TryWakeBoss(other);
    }

    private void TryWakeBoss(Collider other)
    {
        if (!boss || boss.wakeUp) return;

        if (other.GetComponentInParent<TrainingDummy>() != null)
        {
            return;
        }

        PlayerMovement playerMovement = other.GetComponentInParent<PlayerMovement>();
        Transform player = playerMovement != null ? playerMovement.transform : other.transform;
        while (player != null &&
            !player.CompareTag("Player") &&
            playerMovement == null)
        {
            player = player.parent;
        }

        if (player == null) return;
        if (!boss.IsInsideArena(player.position)) return;

        boss.player = player;
        boss.wakeUp = true;
        Debug.Log("Boss despertado pela entrada do Bip na Arena.", boss);
    }
}
