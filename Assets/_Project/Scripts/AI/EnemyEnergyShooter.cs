using UnityEngine;

public class EnemyEnergyShooter : MonoBehaviour
{
    [Header("Ataque à distância")]
    [Min(1f)] public float range = 12f;
    [Min(0.1f)] public float shotCooldown = 4f;
    [Min(0.1f)] public float projectileSpeed = 14f;
    [Min(1)] public int damage = 12;
    [Min(0.1f)] public float projectileLifetime = 3f;

    private static Material redProjectileMaterial;

    private SentinelAI sentinel;
    private GuardAI guard;
    private Health ownerHealth;
    private Transform player;
    private GameObject projectilePrefab;
    private float nextPlayerSearchTime;
    private float nextShotTime;
    private bool loggedMissingPrefab;

    private void Awake()
    {
        sentinel = GetComponent<SentinelAI>();
        guard = GetComponent<GuardAI>();
        ownerHealth = GetComponent<Health>();
    }

    private void Update()
    {
        if (ownerHealth != null && ownerHealth.Current <= 0)
        {
            return;
        }

        if (player == null || Time.time >= nextPlayerSearchTime)
        {
            FindPlayer();
        }

        if (player == null ||
            projectilePrefab == null ||
            Time.time < nextShotTime ||
            !IsInCombatState())
        {
            return;
        }

        Vector3 origin = GetShotOrigin();
        Vector3 target = GetPlayerAimPoint();
        Vector3 offset = target - origin;
        float distance = offset.magnitude;
        float effectiveRange = Mathf.Min(range, GetViewDistance());
        if (distance <= 0.01f ||
            distance > effectiveRange ||
            !IsWithinViewAngle(offset))
        {
            return;
        }

        Vector3 direction = offset / distance;
        int obstructionMask = Physics.DefaultRaycastLayers;
        int playerLayer = LayerMask.NameToLayer("Player");
        int enemyLayer = LayerMask.NameToLayer("Enemy");
        if (playerLayer >= 0)
        {
            obstructionMask &= ~(1 << playerLayer);
        }

        if (enemyLayer >= 0)
        {
            obstructionMask &= ~(1 << enemyLayer);
        }

        if (Physics.Raycast(
                origin,
                direction,
                distance,
                obstructionMask,
                QueryTriggerInteraction.Ignore))
        {
            return;
        }

        FireProjectile(origin, direction);
        nextShotTime = Time.time + Mathf.Max(0.1f, shotCooldown);
    }

    private Vector3 GetShotOrigin()
    {
        Collider body = GetComponent<Collider>();
        if (body == null)
        {
            return transform.position + Vector3.up * 0.65f + transform.forward * 0.6f;
        }

        Bounds bounds = body.bounds;
        Vector3 origin = bounds.center;
        origin.y += Mathf.Min(0.2f, bounds.extents.y * 0.35f);
        origin += transform.forward * (Mathf.Max(bounds.extents.x, bounds.extents.z) + 0.1f);
        return origin;
    }

    private Vector3 GetPlayerAimPoint()
    {
        CharacterController characterController = player.GetComponent<CharacterController>();
        if (characterController == null)
        {
            characterController = player.GetComponentInChildren<CharacterController>(true);
        }

        if (characterController != null)
        {
            return characterController.bounds.center + Vector3.down * 0.2f;
        }

        Collider playerCollider = player.GetComponent<Collider>();
        if (playerCollider == null)
        {
            playerCollider = player.GetComponentInChildren<Collider>(true);
        }

        return playerCollider != null
            ? playerCollider.bounds.center + Vector3.down * 0.2f
            : player.position + Vector3.up * 0.5f;
    }

    private void FindPlayer()
    {
        nextPlayerSearchTime = Time.time + 1f;
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject == null)
        {
            player = null;
            projectilePrefab = null;
            return;
        }

        player = playerObject.transform;
        PlayerCombat playerCombat = playerObject.GetComponent<PlayerCombat>();
        if (playerCombat == null)
        {
            playerCombat = playerObject.GetComponentInChildren<PlayerCombat>(true);
        }

        projectilePrefab = playerCombat != null ? playerCombat.lightPulsePrefab : null;
        if (projectilePrefab == null && !loggedMissingPrefab)
        {
            loggedMissingPrefab = true;
            Debug.LogError("EnemyEnergyShooter precisa do prefab LightPulse configurado no PlayerCombat do Bip.", this);
        }
    }

    private bool IsInCombatState()
    {
        if (sentinel != null)
        {
            return sentinel.CurrentState == SentinelAI.State.Chase ||
                   sentinel.CurrentState == SentinelAI.State.Attack;
        }

        if (guard != null)
        {
            return guard.CurrentState == GuardAI.State.Chase ||
                   guard.CurrentState == GuardAI.State.Attack;
        }

        return false;
    }

    private float GetViewDistance()
    {
        if (sentinel != null)
        {
            return sentinel.viewDistance;
        }

        return guard != null ? guard.viewDistance : range;
    }

    private bool IsWithinViewAngle(Vector3 direction)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude <= 0.0001f)
        {
            return true;
        }

        float viewAngle = sentinel != null
            ? sentinel.viewAngle
            : guard != null ? guard.viewAngle : 360f;
        return Vector3.Angle(transform.forward, direction) <= viewAngle * 0.5f;
    }

    private void FireProjectile(Vector3 origin, Vector3 direction)
    {
        GameObject projectile = Instantiate(
            projectilePrefab,
            origin,
            Quaternion.LookRotation(direction));
        projectile.name = "EnemyEnergyBall";

        foreach (LightPulse playerProjectile in projectile.GetComponentsInChildren<LightPulse>(true))
        {
            playerProjectile.enabled = false;
        }

        foreach (Renderer projectileRenderer in projectile.GetComponentsInChildren<Renderer>(true))
        {
            Material redMaterial = GetRedProjectileMaterial(projectileRenderer.sharedMaterial);
            if (redMaterial != null)
            {
                projectileRenderer.sharedMaterial = redMaterial;
            }
        }

        EnemyEnergyBall energyBall = projectile.GetComponent<EnemyEnergyBall>();
        if (energyBall == null)
        {
            energyBall = projectile.AddComponent<EnemyEnergyBall>();
        }

        energyBall.owner = gameObject;
        energyBall.damage = damage;
        energyBall.lifetime = projectileLifetime;
        IgnoreOwnerCollisions(projectile);

        Rigidbody body = projectile.GetComponent<Rigidbody>();
        if (body == null)
        {
            Debug.LogError("O prefab LightPulse precisa de um Rigidbody para o disparo dos inimigos.", projectile);
            Destroy(projectile);
            return;
        }

        body.useGravity = false;
        body.linearVelocity = direction * Mathf.Max(0.1f, projectileSpeed);
    }

    private void IgnoreOwnerCollisions(GameObject projectile)
    {
        Collider[] projectileColliders = projectile.GetComponentsInChildren<Collider>(true);
        IgnoreCollisions(projectileColliders, GetComponentsInChildren<Collider>(true));
        IgnoreCollisions(projectileColliders, GetComponentsInParent<Collider>(true));
    }

    private static void IgnoreCollisions(Collider[] projectileColliders, Collider[] ownerColliders)
    {
        foreach (Collider projectileCollider in projectileColliders)
        {
            foreach (Collider ownerCollider in ownerColliders)
            {
                if (projectileCollider != null && ownerCollider != null)
                {
                    Physics.IgnoreCollision(projectileCollider, ownerCollider);
                }
            }
        }
    }

    private static Material GetRedProjectileMaterial(Material source)
    {
        if (redProjectileMaterial != null)
        {
            return redProjectileMaterial;
        }

        if (source != null)
        {
            redProjectileMaterial = new Material(source);
        }
        else
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            if (shader == null)
            {
                Debug.LogError("Não foi encontrado um shader para as bolas de energia dos inimigos.");
                return null;
            }

            redProjectileMaterial = new Material(shader);
        }

        redProjectileMaterial.name = "EnemyEnergyBall_Red";
        Color red = new Color(0.95f, 0.025f, 0.04f, 1f);
        if (redProjectileMaterial.HasProperty("_BaseColor"))
        {
            redProjectileMaterial.SetColor("_BaseColor", red);
        }

        if (redProjectileMaterial.HasProperty("_Color"))
        {
            redProjectileMaterial.SetColor("_Color", red);
        }

        if (redProjectileMaterial.HasProperty("_EmissionColor"))
        {
            redProjectileMaterial.EnableKeyword("_EMISSION");
            redProjectileMaterial.SetColor("_EmissionColor", red * 3f);
        }

        return redProjectileMaterial;
    }
}
