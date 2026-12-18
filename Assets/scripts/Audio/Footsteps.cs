using UnityEngine;

/// <summary>
/// Footsteps for the player. Put this on the Player (with the Rigidbody).
/// Plays a step every few metres while you walk on the ground; on docks, piers and boats it sounds like wood.
/// </summary>
public class Footsteps : MonoBehaviour
{
    [Tooltip("Metres between two steps.")]
    public float stepDistance = 1.9f;
    [Tooltip("Slower than this (m/s) is standing still.")]
    public float minSpeed = 1f;
    [Tooltip("Collider names (or their parents) with one of these words sound like wood.")]
    public string[] woodWords = { "dck", "dock", "pier", "bridge", "plank", "wood", "boat", "hull", "deck", "jetty" };

    Rigidbody body;
    PlayerMovement movement;
    float halfHeight = 1f;
    float travelled;

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        movement = GetComponent<PlayerMovement>();
        CapsuleCollider capsule = GetComponent<CapsuleCollider>();
        if (capsule != null) halfHeight = capsule.height * 0.5f * transform.lossyScale.y;
    }

    void Update()
    {
        if (body == null || body.isKinematic || (movement != null && !movement.enabled)) { travelled = 0f; return; }

        Vector3 v = body.linearVelocity; v.y = 0f;
        float speed = v.magnitude;
        if (speed < minSpeed) { travelled = stepDistance * 0.6f; return; }   // first step comes quickly

        if (!Physics.Raycast(transform.position, Vector3.down, out RaycastHit hit, halfHeight + 0.3f, ~(1 << 2), QueryTriggerInteraction.Ignore)) return;

        travelled += speed * Time.deltaTime;
        if (travelled < stepDistance) return;
        travelled = 0f;
        SoundManager.Play(IsWood(hit.collider.transform) ? SfxId.FootstepWood : SfxId.Footstep, 1f, 0.12f);
    }

    bool IsWood(Transform t)
    {
        for (; t != null; t = t.parent)
        {
            string n = t.name.ToLowerInvariant();
            foreach (string w in woodWords) if (n.Contains(w)) return true;
        }
        return false;
    }
}
