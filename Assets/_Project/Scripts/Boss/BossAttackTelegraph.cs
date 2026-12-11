using UnityEngine;

public class BossAttackTelegraph : MonoBehaviour
{
    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorProperty = Shader.PropertyToID("_Color");
    private static readonly Color WarningColor = new Color(1f, 0.035f, 0.025f, 1f);

    private LineRenderer line;
    private Material warningMaterial;

    public static BossAttackTelegraph Create(string objectName)
    {
        GameObject telegraphObject = new GameObject(objectName);
        return telegraphObject.AddComponent<BossAttackTelegraph>();
    }

    public void DrawLine(Vector3 start, Vector3 end, float width)
    {
        EnsureLine();
        if (line == null)
        {
            return;
        }

        line.loop = false;
        line.positionCount = 2;
        line.startWidth = width;
        line.endWidth = width;
        line.SetPosition(0, start);
        line.SetPosition(1, end);
    }

    public void DrawCircle(Vector3 center, float radius, float width)
    {
        EnsureLine();
        if (line == null)
        {
            return;
        }

        const int Segments = 48;
        line.loop = true;
        line.positionCount = Segments;
        line.startWidth = width;
        line.endWidth = width;

        for (int i = 0; i < Segments; i++)
        {
            float angle = i * Mathf.PI * 2f / Segments;
            line.SetPosition(
                i,
                center + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius));
        }
    }

    private void EnsureLine()
    {
        if (line != null)
        {
            return;
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null)
        {
            shader = Shader.Find("Sprites/Default");
        }

        if (shader == null)
        {
            Debug.LogError("Não foi encontrado um shader para desenhar o aviso vermelho do boss.", this);
            enabled = false;
            return;
        }

        warningMaterial = new Material(shader);
        warningMaterial.name = "BossAttackTelegraphMaterial";
        if (warningMaterial.HasProperty(BaseColor))
        {
            warningMaterial.SetColor(BaseColor, WarningColor);
        }
        if (warningMaterial.HasProperty(ColorProperty))
        {
            warningMaterial.SetColor(ColorProperty, WarningColor);
        }

        line = gameObject.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.alignment = LineAlignment.View;
        line.textureMode = LineTextureMode.Stretch;
        line.numCapVertices = 4;
        line.numCornerVertices = 4;
        line.startColor = WarningColor;
        line.endColor = WarningColor;
        line.sharedMaterial = warningMaterial;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.sortingOrder = 20;
    }

    private void OnDestroy()
    {
        if (warningMaterial != null)
        {
            Destroy(warningMaterial);
        }
    }
}
