using UnityEngine;

/// <summary>
/// Mass-based floor slide. A player's push only stuns the enemy it hits: it never arms the
/// furniture's impact damage, which is kept for throws and blasts.
/// </summary>
[RequireComponent(typeof(Rigidbody), typeof(ThrowableFurniture))]
public class Pushable : MonoBehaviour
{
    [SerializeField, Min(0.1f)] private float slideDeceleration = 12f;
    private Rigidbody body;
    private ThrowableFurniture furniture;
    private Vector3 slideDirection;
    private Vector3 lastPosition;
    private float distanceLeft;
    private float expectedStep;
    private bool restoreKinematic;

    // Furniture that rests held still and weightless (tables) has no floor friction of its own.
    // Once a blast frees it, it is braked here and put back to rest, or it would drift at a touch.
    private const float SettleGraceSeconds = 0.25f;
    private const float SettledSpeed = 0.05f;
    private bool settleAfterRelease;
    private float settleNotBefore;

    public float Weight => Mathf.Max(0.01f, body.mass);
    public bool IsSliding { get; private set; }
    public bool CanPush => isActiveAndEnabled && !IsSliding && furniture && !furniture.IsHeld;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        furniture = GetComponent<ThrowableFurniture>();
        if (!furniture) furniture = gameObject.AddComponent<ThrowableFurniture>();
    }

    public bool TryPush(Vector3 direction, float pushStrength)
    {
        direction.y = 0f;
        if (!CanPush || pushStrength <= 0f || !float.IsFinite(pushStrength) || direction.sqrMagnitude < 0.0001f) return false;
        slideDirection = direction.normalized;
        distanceLeft = pushStrength / Weight;
        lastPosition = body.position;
        expectedStep = 0f;
        restoreKinematic = body.isKinematic;
        IsSliding = true;
        body.isKinematic = false;
        // Scene furniture may be set to Discrete. Continuous stops a fast slide passing through enemies.
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        return true;
    }

    /// <summary>External throws, pickups and blasts take exclusive ownership of physics.</summary>
    public void ReleaseToPhysics()
    {
        var heldStillAtRest = IsSliding ? restoreKinematic : body.isKinematic;
        if (heldStillAtRest && !body.useGravity) settleAfterRelease = true;
        // The blast's velocity only lands on the next physics step, so don't settle before it has
        if (settleAfterRelease) settleNotBefore = Time.time + SettleGraceSeconds;

        IsSliding = false;
        distanceLeft = expectedStep = 0f;
        body.isKinematic = false;
    }

    private void FixedUpdate()
    {
        if (!IsSliding)
        {
            if (settleAfterRelease) SettleAfterRelease();
            return;
        }
        if (furniture.IsHeld) { IsSliding = false; return; }
        var displacement = body.position - lastPosition;
        displacement.y = 0f;
        var moved = displacement.magnitude;
        lastPosition = body.position;
        distanceLeft -= moved;
        if (distanceLeft <= 0f || SlideMotion.IsBlocked(moved, expectedStep)) { StopSliding(); return; }
        var speed = SlideMotion.SpeedToStopWithin(distanceLeft, Mathf.Max(0.1f, slideDeceleration));
        furniture.SetSlideVelocity(slideDirection * speed + Vector3.up * body.linearVelocity.y);
        expectedStep = speed * Time.fixedDeltaTime;
    }

    private void SettleAfterRelease()
    {
        if (furniture.IsHeld) return;
        // Something else already put it back to rest
        if (body.isKinematic) { settleAfterRelease = false; return; }

        var velocity = body.linearVelocity;
        var flat = new Vector3(velocity.x, 0f, velocity.z);
        var speed = flat.magnitude;
        var braked = Mathf.Max(0f, speed - slideDeceleration * Time.fixedDeltaTime);
        if (speed > 0f) body.linearVelocity = flat * (braked / speed) + Vector3.up * velocity.y;
        if (braked > SettledSpeed || Time.time < settleNotBefore) return;

        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        body.isKinematic = true;
        settleAfterRelease = false;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!IsSliding) return;
        var enemy = collision.collider.GetComponentInParent<EnemyBrain>();
        if (!enemy) return;
        enemy.Stun();
        StopSliding();
    }

    private void StopSliding()
    {
        if (!body.isKinematic) body.linearVelocity = Vector3.up * body.linearVelocity.y;
        body.isKinematic = restoreKinematic;
        IsSliding = false;
    }
}
