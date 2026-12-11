using System.Collections;
using UnityEngine;

public class ArenaGateController : MonoBehaviour
{
    [Header("Portas")]
    public Transform leftDoor;
    public Transform rightDoor;
    [Min(0.01f)] public float openDuration = 1.5f;
    [Range(0f, 180f)] public float openAngle = 95f;

    [Header("Sentinelas")]
    public Health[] sentinels;

    [Header("Parede invisível")]
    public Collider[] blockers;

    private Quaternion leftClosedRotation;
    private Quaternion rightClosedRotation;
    private bool isOpening;
    private bool isOpen;

    private void Start()
    {
        if (leftDoor == null || rightDoor == null)
        {
            Debug.LogError("O portão da Arena precisa das duas portas vinculadas.", this);
            enabled = false;
            return;
        }

        if (sentinels == null || sentinels.Length == 0)
        {
            Debug.LogError("O portão da Arena precisa de pelo menos uma Sentinela vinculada.", this);
            enabled = false;
            return;
        }

        leftClosedRotation = leftDoor.localRotation;
        rightClosedRotation = rightDoor.localRotation;

        foreach (Health sentinel in sentinels)
        {
            if (sentinel != null)
            {
                sentinel.OnDeath.AddListener(CheckSentinels);
            }
        }

        CheckSentinels();
    }

    private void OnDestroy()
    {
        if (sentinels == null)
        {
            return;
        }

        foreach (Health sentinel in sentinels)
        {
            if (sentinel != null)
            {
                sentinel.OnDeath.RemoveListener(CheckSentinels);
            }
        }
    }

    private void Update()
    {
        if (!isOpening && !isOpen)
        {
            CheckSentinels();
        }
    }

    private void CheckSentinels()
    {
        foreach (Health sentinel in sentinels)
        {
            if (sentinel != null &&
                sentinel.gameObject.activeInHierarchy &&
                sentinel.Current > 0)
            {
                return;
            }
        }

        OpenGate();
    }

    private void OpenGate()
    {
        if (isOpening || isOpen)
        {
            return;
        }

        isOpening = true;
        int disabledBlockers = 0;
        if (blockers != null)
        {
            foreach (Collider blocker in blockers)
            {
                if (blocker != null && blocker.enabled)
                {
                    blocker.enabled = false;
                    disabledBlockers++;
                }
            }
        }

        disabledBlockers += DisableCollidersSpanningOpening();
        Physics.SyncTransforms();
        Debug.Log("Bloqueios físicos removidos da abertura: " + disabledBlockers + ".", this);

        StartCoroutine(AnimateDoors());
    }

    private int DisableCollidersSpanningOpening()
    {
        int disabledCount = 0;
        Collider[] sceneColliders = FindObjectsByType<Collider>();
        foreach (Collider candidate in sceneColliders)
        {
            if (candidate == null ||
                !candidate.enabled ||
                candidate.isTrigger ||
                candidate.gameObject.scene != gameObject.scene ||
                BelongsToDoor(candidate.transform) ||
                candidate.GetComponentInParent<Health>() != null ||
                candidate.GetComponentInParent<PlayerMovement>() != null)
            {
                continue;
            }

            Bounds localBounds = TransformBoundsToLocal(candidate.bounds);
            Vector3 center = localBounds.center;
            Vector3 size = localBounds.size;
            bool spansOpening =
                Mathf.Abs(center.x) <= 0.75f &&
                Mathf.Abs(center.y - 1.35f) <= 0.9f &&
                Mathf.Abs(center.z) <= 0.75f &&
                size.x <= 2f &&
                size.y >= 1.5f &&
                size.z >= 4f;
            if (!spansOpening)
            {
                continue;
            }

            candidate.enabled = false;
            disabledCount++;
        }

        return disabledCount;
    }

    private bool BelongsToDoor(Transform candidate)
    {
        return IsWithin(candidate, leftDoor) || IsWithin(candidate, rightDoor);
    }

    private static bool IsWithin(Transform candidate, Transform root)
    {
        return root != null && (candidate == root || candidate.IsChildOf(root));
    }

    private Bounds TransformBoundsToLocal(Bounds worldBounds)
    {
        Vector3 min = worldBounds.min;
        Vector3 max = worldBounds.max;
        Bounds localBounds = new Bounds(
            transform.InverseTransformPoint(new Vector3(min.x, min.y, min.z)),
            Vector3.zero);

        for (int corner = 1; corner < 8; corner++)
        {
            Vector3 worldCorner = new Vector3(
                (corner & 1) == 0 ? min.x : max.x,
                (corner & 2) == 0 ? min.y : max.y,
                (corner & 4) == 0 ? min.z : max.z);
            localBounds.Encapsulate(transform.InverseTransformPoint(worldCorner));
        }

        return localBounds;
    }

    private IEnumerator AnimateDoors()
    {
        float duration = Mathf.Max(0.01f, openDuration);
        Quaternion leftOpenRotation =
            leftClosedRotation * Quaternion.Euler(0f, openAngle, 0f);
        Quaternion rightOpenRotation =
            rightClosedRotation * Quaternion.Euler(0f, -openAngle, 0f);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            float easedProgress = progress * progress * (3f - 2f * progress);
            leftDoor.localRotation = Quaternion.Slerp(
                leftClosedRotation,
                leftOpenRotation,
                easedProgress);
            rightDoor.localRotation = Quaternion.Slerp(
                rightClosedRotation,
                rightOpenRotation,
                easedProgress);
            yield return null;
        }

        leftDoor.localRotation = leftOpenRotation;
        rightDoor.localRotation = rightOpenRotation;
        isOpen = true;
        isOpening = false;
        Debug.Log("As Sentinelas foram derrotadas: portão aberto e despertar do boss liberado.", this);
    }
}
