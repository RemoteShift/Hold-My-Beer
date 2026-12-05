using UnityEngine;

/// <summary>Small, independent light variation for the upstairs practicals.</summary>
public sealed class Z1PracticalFlicker : MonoBehaviour
{
    public Light practical;
    [Range(0f, 0.15f)] public float amplitude = 0.045f;
    public float phase;
    private float baseline;
    private void Awake()
    {
        if (!practical) practical = GetComponent<Light>();
        if (practical) baseline = practical.intensity;
    }
    private void Update()
    {
        if (!practical) return;
        float t = Time.time + phase;
        practical.intensity = baseline * (1f + amplitude *
            (0.55f * Mathf.Sin(t * 2.1f) + 0.3f * Mathf.Sin(t * 4.7f + 1.2f)
             + 0.15f * Mathf.Sin(t * 8.3f + 2.8f)));
    }
}
