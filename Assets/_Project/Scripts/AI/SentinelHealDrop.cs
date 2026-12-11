using UnityEngine;

public class SentinelHealDrop : MonoBehaviour
{
    private static Material healMaterial;

    [Header("Drop de cura")]
    [Min(1)] public int healAmount = 25;

    private Health health;
    private bool dropped;
    private bool isSubscribed;

    private void Awake()
    {
        health = GetComponent<Health>();
        if (health == null)
        {
            Debug.LogError("SentinelHealDrop precisa de um componente Health.", this);
            enabled = false;
            return;
        }

        health.OnDeath.AddListener(DropNow);
        isSubscribed = true;
    }

    private void OnDestroy()
    {
        if (isSubscribed && health != null)
        {
            health.OnDeath.RemoveListener(DropNow);
        }
    }

    public void DropNow()
    {
        if (dropped)
        {
            return;
        }

        Material material = GetHealMaterial();
        if (material == null)
        {
            return;
        }

        dropped = true;
        GameObject orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        orb.name = "SentinelHealOrb";
        orb.transform.position = transform.position + Vector3.up * 0.35f;
        orb.transform.localScale = Vector3.one * 0.35f;
        orb.GetComponent<Renderer>().sharedMaterial = material;

        SphereCollider trigger = orb.GetComponent<SphereCollider>();
        trigger.isTrigger = true;

        Rigidbody body = orb.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;

        SentinelHealOrb pickup = orb.AddComponent<SentinelHealOrb>();
        pickup.healAmount = healAmount;
    }

    private static Material GetHealMaterial()
    {
        if (healMaterial != null)
        {
            return healMaterial;
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        if (shader == null)
        {
            Debug.LogError("Não foi encontrado um shader para a esfera de cura.");
            return null;
        }

        healMaterial = new Material(shader)
        {
            name = "SentinelHealOrb_Green",
            hideFlags = HideFlags.HideAndDontSave
        };
        Color green = new Color(0.08f, 0.95f, 0.35f, 1f);
        if (healMaterial.HasProperty("_BaseColor"))
        {
            healMaterial.SetColor("_BaseColor", green);
        }

        if (healMaterial.HasProperty("_Color"))
        {
            healMaterial.SetColor("_Color", green);
        }

        if (healMaterial.HasProperty("_EmissionColor"))
        {
            healMaterial.EnableKeyword("_EMISSION");
            healMaterial.SetColor("_EmissionColor", green * 1.5f);
        }

        return healMaterial;
    }
}
