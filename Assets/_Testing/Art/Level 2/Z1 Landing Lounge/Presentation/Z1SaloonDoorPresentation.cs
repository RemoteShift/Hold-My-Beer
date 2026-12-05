using UnityEngine;

/// <summary>Presentation only: the existing RoomProgression gate remains authoritative.</summary>
[DefaultExecutionOrder(500)]
public sealed class Z1SaloonDoorPresentation : MonoBehaviour
{
    public GameObject authoritativeGate;
    public Transform westLeaf;
    public Transform eastLeaf;
    [Range(90f, 135f)] public float openAngle = 112f;
    [Min(1f)] public float degreesPerSecond = 160f;
    private Quaternion westClosed;
    private Quaternion eastClosed;

    private void Awake()
    {
        if (westLeaf) westClosed = westLeaf.localRotation;
        if (eastLeaf) eastClosed = eastLeaf.localRotation;
    }

    private void LateUpdate()
    {
        bool open = !authoritativeGate || !authoritativeGate.activeInHierarchy;
        float step = degreesPerSecond * Time.deltaTime;
        if (westLeaf)
            westLeaf.localRotation = Quaternion.RotateTowards(westLeaf.localRotation,
                westClosed * Quaternion.Euler(0f, open ? openAngle : 0f, 0f), step);
        if (eastLeaf)
            eastLeaf.localRotation = Quaternion.RotateTowards(eastLeaf.localRotation,
                eastClosed * Quaternion.Euler(0f, open ? -openAngle : 0f, 0f), step);
    }
}
