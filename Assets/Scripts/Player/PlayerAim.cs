using UnityEngine;

/// <summary>Finds what the player is looking at within arm's reach.</summary>
public class PlayerAim : MonoBehaviour
{
    [SerializeField] private float reach = 3f;
    [SerializeField] private float aimRadius = 0.3f;
    [Tooltip("Layers that can be aimed at. Leave the player's own layer out.")]
    [SerializeField] private LayerMask aimMask = ~(1 << 3);

    // Small enough that only something the camera is actually inside counts.
    private const float InsideRadius = 0.05f;
    private static readonly Collider[] Buffer = new Collider[8];

    private Collider aimedCollider;
    private int aimedFrame = -1;

    /// <summary>
    /// Camera aim projected along the floor. Falls back to player yaw when looking straight down.
    /// </summary>
    public Vector3 FlatForward
    {
        get
        {
            var camera = Camera.main;
            var forward = Vector3.ProjectOnPlane(camera ? camera.transform.forward : transform.forward, Vector3.up);
            return forward.sqrMagnitude > 0.0001f ? forward.normalized : Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        }
    }

    public T FindAimed<T>() where T : Component
    {
        var aimed = FindAimedCollider();
        return aimed ? aimed.GetComponentInParent<T>() : null;
    }

    /// <summary>What the player is looking at. Cast at most once a frame, however many scripts ask.</summary>
    public Collider FindAimedCollider()
    {
        if (aimedFrame == Time.frameCount) return aimedCollider;

        aimedFrame = Time.frameCount;
        aimedCollider = CastAim();
        return aimedCollider;
    }

    private Collider CastAim()
    {
        var mainCamera = Camera.main;
        if (!mainCamera) return null;

        var aim = mainCamera.transform;

        // A patron can crowd right into the player's face. Casts skip whatever they start inside,
        // so look for that first, or a patron pressed against the player could never be handed a beer.
        var inside = Physics.OverlapSphereNonAlloc(aim.position, InsideRadius, Buffer, aimMask,
            QueryTriggerInteraction.Ignore);
        for (var i = 0; i < inside; i++)
        {
            if (Buffer[i].GetComponentInParent<EnemyBrain>()) return Buffer[i];
        }

        var sphereFound = Physics.SphereCast(aim.position, aimRadius, aim.forward, out var sphereHit, reach, aimMask,
            QueryTriggerInteraction.Ignore);

        // The sphere also skips anything it already touches where it starts. A thin ray still sees those,
        // so it wins whenever it finds something nearer than the sphere did.
        var rayFound = Physics.Raycast(aim.position, aim.forward, out var rayHit, reach, aimMask,
            QueryTriggerInteraction.Ignore);
        if (rayFound && (!sphereFound || rayHit.distance < sphereHit.distance)) return rayHit.collider;

        return sphereFound ? sphereHit.collider : null;
    }
}
