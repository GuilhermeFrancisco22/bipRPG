using UnityEngine;

public class SpikeMarker : MonoBehaviour
{
    private static Mesh spikeMesh;
    private static Material spikeMaterial;

    [Header("Configuração")]
    [Min(1f)] public float warningDuration = 1.0f;
    public float damageDuration = 0.6f;
    public float damageRadius = 1.2f;
    public int damage = 15;
    public GameObject spikesVisual;

    private float timer;
    private bool spikesActive;
    private bool damaged;
    private BossAttackTelegraph warning;

    private void Start()
    {
        warningDuration = Mathf.Max(1f, warningDuration);
        spikesVisual = CreateSpikesVisual();

        warning = BossAttackTelegraph.Create("SpikeWarning");
        warning.DrawCircle(transform.position + Vector3.up * 0.06f, damageRadius, 0.12f);
    }

    private void Update()
    {
        timer += Time.deltaTime;

        if (!spikesActive && timer >= warningDuration)
        {
            spikesActive = true;
            if (warning != null)
            {
                Destroy(warning.gameObject);
                warning = null;
            }
            if (spikesVisual) spikesVisual.SetActive(true);
        }

        if (spikesActive && !damaged)
        {
            Collider[] hits = Physics.OverlapSphere(transform.position, damageRadius);
            foreach (var hit in hits)
            {
                if (hit.CompareTag("Player") || hit.transform.root.CompareTag("Player"))
                {
                    Health h = hit.GetComponentInParent<Health>();
                    if (h) h.TakeDamage(damage);
                    damaged = true;
                    break;
                }
            }
        }

        if (timer >= warningDuration + damageDuration)
        {
            Destroy(gameObject);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, damageRadius);
    }

    private void OnDestroy()
    {
        if (warning != null)
        {
            Destroy(warning.gameObject);
        }
    }

    private GameObject CreateSpikesVisual()
    {
        if (spikesVisual != null)
        {
            spikesVisual.SetActive(false);
        }

        GameObject visual = new GameObject("SpikesVisual");
        visual.transform.SetParent(transform, false);

        Vector3 rootScale = transform.localScale;
        Vector3 inverseScale = new Vector3(
            InverseScale(rootScale.x),
            InverseScale(rootScale.y),
            InverseScale(rootScale.z));
        visual.transform.localPosition = new Vector3(0f, 0.5f, 0f);
        visual.transform.localScale = inverseScale;

        CreateSpike(visual.transform, inverseScale, "Spike_Center", Vector3.zero, new Vector3(0.72f, 2.1f, 0.72f));
        CreateSpike(visual.transform, inverseScale, "Spike_North", new Vector3(0f, 0f, 0.42f), new Vector3(0.48f, 1.45f, 0.48f));
        CreateSpike(visual.transform, inverseScale, "Spike_South", new Vector3(0f, 0f, -0.42f), new Vector3(0.48f, 1.6f, 0.48f));
        CreateSpike(visual.transform, inverseScale, "Spike_East", new Vector3(0.42f, 0f, 0f), new Vector3(0.48f, 1.35f, 0.48f));
        CreateSpike(visual.transform, inverseScale, "Spike_West", new Vector3(-0.42f, 0f, 0f), new Vector3(0.48f, 1.55f, 0.48f));

        visual.SetActive(false);
        return visual;
    }

    private static void CreateSpike(
        Transform parent,
        Vector3 parentScale,
        string spikeName,
        Vector3 position,
        Vector3 scale)
    {
        Mesh mesh = GetSpikeMesh();
        Material material = GetSpikeMaterial();
        if (mesh == null || material == null)
        {
            return;
        }

        GameObject spike = new GameObject(spikeName);
        spike.transform.SetParent(parent, false);
        spike.transform.localPosition = new Vector3(
            position.x / parentScale.x,
            position.y / parentScale.y,
            position.z / parentScale.z);
        spike.transform.localScale = new Vector3(
            scale.x / parentScale.x,
            scale.y / parentScale.y,
            scale.z / parentScale.z);

        MeshFilter filter = spike.AddComponent<MeshFilter>();
        filter.sharedMesh = mesh;
        MeshRenderer renderer = spike.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
    }

    private static Mesh GetSpikeMesh()
    {
        if (spikeMesh != null)
        {
            return spikeMesh;
        }

        spikeMesh = new Mesh
        {
            name = "BossSpikePyramid",
            hideFlags = HideFlags.HideAndDontSave,
            vertices = new[]
            {
                new Vector3(-0.5f, 0f, -0.5f),
                new Vector3(0.5f, 0f, -0.5f),
                new Vector3(0.5f, 0f, 0.5f),
                new Vector3(-0.5f, 0f, 0.5f),
                new Vector3(0f, 1f, 0f)
            },
            triangles = new[]
            {
                3, 2, 4,
                2, 1, 4,
                1, 0, 4,
                0, 3, 4,
                0, 1, 2,
                0, 2, 3
            }
        };
        spikeMesh.RecalculateNormals();
        spikeMesh.RecalculateBounds();
        return spikeMesh;
    }

    private static Material GetSpikeMaterial()
    {
        if (spikeMaterial != null)
        {
            return spikeMaterial;
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        if (shader == null)
        {
            Debug.LogError("Não foi encontrado um shader para os espinhos do boss.");
            return null;
        }

        spikeMaterial = new Material(shader)
        {
            name = "BossSpike_Red",
            hideFlags = HideFlags.HideAndDontSave
        };
        Color spikeColor = new Color(0.24f, 0.025f, 0.04f, 1f);
        if (spikeMaterial.HasProperty("_BaseColor"))
        {
            spikeMaterial.SetColor("_BaseColor", spikeColor);
        }

        if (spikeMaterial.HasProperty("_Color"))
        {
            spikeMaterial.SetColor("_Color", spikeColor);
        }

        if (spikeMaterial.HasProperty("_EmissionColor"))
        {
            spikeMaterial.EnableKeyword("_EMISSION");
            spikeMaterial.SetColor("_EmissionColor", new Color(0.8f, 0.025f, 0.015f) * 1.5f);
        }

        return spikeMaterial;
    }

    private static float InverseScale(float value)
    {
        return Mathf.Abs(value) > 0.0001f ? 1f / value : 1f;
    }
}
