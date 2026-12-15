using UnityEngine;

/// <summary>
/// A boat you can get into with E and sail with W (forward), S (brake / backwards) and A/D (steer).
/// While aboard the player capsule sits on the seat, walking/looking/fishing are paused
/// and the camera orbits the boat in third person (move the mouse to look around).
/// Press E again near the shore to get out, or out at sea to stand on the deck (the boat drops anchor):
/// walk around and fish, then press E near the helm to sail again.
/// Put this on the boat's root object together with an Interactable and a Collider.
/// </summary>
[RequireComponent(typeof(Interactable))]
public class Boat : MonoBehaviour, IInteractHandler, IInteractPrompt
{
    [Header("Parts")]
    [Tooltip("Where the player sits. Its forward should point to the bow.")]
    public Transform seat;
    [Tooltip("Animator that plays the rowing / propeller animation (optional).")]
    public Animator animator;
    public enum AnimationMode { RowWhileSteering, SpinWithSpeed }
    [Tooltip("RowWhileSteering: oars only move while you press W/A/D.\nSpinWithSpeed: propeller idles while you're aboard and spins faster the faster you go.")]
    public AnimationMode animationMode = AnimationMode.RowWhileSteering;
    [Tooltip("Animation speed at top speed (SpinWithSpeed).")]
    public float spinAtMaxSpeed = 3f;
    [Tooltip("Stand on the seat point (motor boats) instead of sitting (rowboat).")]
    public bool standing = false;
    [Tooltip("Steering wheel that turns with A/D (optional).")]
    public Transform steeringWheel;
    [Tooltip("The wheel's axle in its own local space.")]
    public Vector3 steeringAxis = Vector3.right;
    [Tooltip("How far the wheel turns at full lock, in degrees.")]
    public float steeringWheelAngle = 120f;

    [Header("Sailing")]
    public KeyCode forwardKey = KeyCode.W;
    public KeyCode reverseKey = KeyCode.S;
    public KeyCode leftKey = KeyCode.A;
    public KeyCode rightKey = KeyCode.D;
    public KeyCode exitKey = KeyCode.E;
    [Tooltip("Top speed in m/s.")]
    public float maxSpeed = 4f;
    [Tooltip("How fast it speeds up while holding W (m/s per second).")]
    public float acceleration = 2.5f;
    [Tooltip("How fast it slows down when you let go (m/s per second).")]
    public float coastDrag = 1.1f;
    [Tooltip("Top speed backwards (S) in m/s.")]
    public float maxReverseSpeed = 1.6f;
    [Tooltip("How fast it picks up speed backwards (m/s per second).")]
    public float reverseAcceleration = 1.2f;
    [Tooltip("Braking with S while going forward (or W while going backward): speed is multiplied by e^(-brakeRate * seconds), so it drops fast at first and eases out.")]
    public float brakeRate = 2f;
    [Tooltip("Degrees per second when steering at full speed.")]
    public float turnSpeed = 55f;
    [Tooltip("Turn rate while standing still, as a fraction of turnSpeed.")]
    [Range(0f, 1f)] public float turnInPlace = 0.45f;

    [Header("Water")]
    [Tooltip("Water surface height. Found automatically from the Water layer at start.")]
    public float waterHeight = 0f;
    [Tooltip("Boat root height above the water surface.")]
    public float floatOffset = 0f;
    public float bobHeight = 0.04f;
    public float bobSpeed = 1.3f;
    public float rockAngle = 1.5f;
    [Tooltip("Degrees the boat leans while turning at speed.")]
    public float turnLean = 4f;

    [Header("Shore / obstacles")]
    [Tooltip("Ground higher than (water - draft) under the bow means you ran aground.")]
    public float draft = 0.35f;
    [Tooltip("Distance from the boat's centre to the bow / stern.")]
    public float bowDistance = 2.1f;
    public float hullRadius = 0.7f;
    [Tooltip("Things the boat bumps into. Water and Ignore Raycast are skipped automatically.")]
    public LayerMask obstacles = ~((1 << 2) | (1 << 4));

    [Header("Third-person camera")]
    public float camDistance = 6.5f;
    public float camPivotHeight = 1.2f;
    public float mouseSensitivity = 3f;
    public float minPitch = 4f;
    public float maxPitch = 60f;
    public float startPitch = 16f;
    [Tooltip("Seconds the camera takes to glide from first to third person.")]
    public float blendTime = 0.5f;
    [Tooltip("After this many seconds without moving the mouse, the camera swings back behind the boat.")]
    public float autoFollowDelay = 1f;
    [Tooltip("How fast the camera swings back behind the boat.")]
    public float autoFollowSpeed = 2.5f;

    [Header("UI")]
    [Tooltip("Hidden while you are in the boat, e.g. the crosshair.")]
    public GameObject[] hideWhileAboard;

    [Header("Standing on deck")]
    [Tooltip("Collider you walk on (the hull's MeshCollider). Without it you can only get out on land.")]
    public Collider deckCollider;
    [Tooltip("Where you appear on deck. Empty = the open deck spot closest to the helm (found automatically).")]
    public Transform deckSpot;
    [Tooltip("How close to the helm you must be to take it again.")]
    public float helmReach = 1.8f;
    public string deckPrompt = "Press E to stand on deck";
    public string helmPrompt = "Press E to take the helm";

    [Header("Getting out")]
    public float exitSearchRadius = 4.5f;
    public string exitPrompt = "Press E to get out";
    public string tooFarPrompt = "Too far from shore";

    public bool IsBoarded { get; private set; }
    /// <summary>The player is walking on this boat (anchored, not steering).</summary>
    public bool PlayerOnDeck { get; private set; }
    public float Speed { get; private set; }

    // player parts (found at runtime)
    PlayerMovement movement;
    Rigidbody body;
    Collider bodyCollider;
    MoveCamera moveCamera;
    PlayerCam playerCam;
    PlayerInteractor interactor;
    PlayerHand hand;
    FishingCaster caster;
    Transform cam;
    PickupItem hiddenItem;
    RigidbodyInterpolation savedInterpolation;
    float playerHalfHeight;

    float yaw;
    float turnInput;
    float lean;
    float wheelAngle;
    float motionWeight = 1f;      // bob / rock; fades out while you stand on deck
    Vector3 deckSpotLocal;
    Vector3 lastSafeLocal;
    float deckToHelm;             // horizontal distance from the deck spot to the helm
    Quaternion wheelBaseRotation = Quaternion.identity;
    float camYaw, camPitch;
    float blendT;
    float lastMouseTime;
    Vector3 camFromPos;
    Quaternion camFromRot;
    int boardFrame = -1;
    int leaveFrame = -1;
    float nextExitCheck;
    bool canExit;
    Vector3 exitSpot;

    void Awake()
    {
        if (animator == null) animator = GetComponent<Animator>();
        if (seat == null) seat = transform;
    }

    void Start()
    {
        yaw = transform.eulerAngles.y;
        RaycastHit hit;
        if (Physics.Raycast(transform.position + Vector3.up * 20f, Vector3.down, out hit, 60f, 1 << 4, QueryTriggerInteraction.Collide))
            waterHeight = hit.point.y;
        if (animator != null) animator.speed = 0f;
        if (steeringWheel != null) wheelBaseRotation = steeringWheel.localRotation;
        FindDeckSpot();
        Vector3 hl = transform.InverseTransformPoint(seat.position);
        deckToHelm = new Vector2(deckSpotLocal.x - hl.x, deckSpotLocal.z - hl.z).magnitude;
    }

    // ------------------------------------------------------------ board / leave

    void IInteractHandler.OnInteract()
    {
        Board();
    }

    public void Board()
    {
        if (IsBoarded || Time.frameCount == leaveFrame) return;   // same E press that got you out
        PlayerOnDeck = false;
        FindPlayer();
        if (movement == null || cam == null) return;

        if (caster != null) caster.Cancel();
        if (hand != null && hand.Held != null) { hiddenItem = hand.Held; hiddenItem.gameObject.SetActive(false); }

        SetPlayerControls(false);
        SetHidden(true);

        body.linearVelocity = Vector3.zero;
        savedInterpolation = body.interpolation;
        body.interpolation = RigidbodyInterpolation.None;
        body.isKinematic = true;
        if (bodyCollider != null) bodyCollider.enabled = false;

        Transform p = movement.transform;
        p.SetParent(seat, true);
        p.localRotation = Quaternion.identity;
        p.position = seat.position + seat.up * (standing
            ? playerHalfHeight + 0.02f                              // feet on the deck
            : Mathf.Max(0.1f, playerHalfHeight - 0.3f));            // sunk a bit = sitting

        camFromPos = cam.position;
        camFromRot = cam.rotation;
        camYaw = yaw;
        camPitch = startPitch;
        blendT = 0f;
        lastMouseTime = Time.time;

        IsBoarded = true;
        boardFrame = Time.frameCount;
        nextExitCheck = 0f;
    }

    public void TryLeave()
    {
        if (!IsBoarded) return;
        if (FindExitSpot(out exitSpot))
        {
            ReleasePlayer(exitSpot);                       // near the shore: step onto land
        }
        else if (deckCollider != null)
        {
            ReleasePlayer(transform.TransformPoint(deckSpotLocal));   // at sea: stand on deck
            PlayerOnDeck = true;
            Speed = 0f;                                    // drop anchor
            lastSafeLocal = transform.InverseTransformPoint(movement.transform.position);
        }
        else canExit = false;
    }

    void ReleasePlayer(Vector3 groundPoint)
    {
        Transform p = movement.transform;
        Vector3 target = groundPoint + Vector3.up * (playerHalfHeight + 0.05f);
        p.SetParent(null, true);
        p.SetPositionAndRotation(target, Quaternion.identity);
        // move the physics body too, otherwise interpolation snaps you back to where you sat
        body.position = target;
        body.rotation = Quaternion.identity;
        Physics.SyncTransforms();

        if (bodyCollider != null) bodyCollider.enabled = true;
        body.isKinematic = false;
        body.interpolation = savedInterpolation;
        body.linearVelocity = Vector3.zero;

        cam.localPosition = Vector3.zero;
        SetPlayerControls(true);
        SetHidden(false);
        if (hiddenItem != null) { hiddenItem.gameObject.SetActive(true); hiddenItem = null; }

        IsBoarded = false;
        Speed = 0f;
        leaveFrame = Time.frameCount;
    }

    // ------------------------------------------------------------ standing on deck

    public bool CanInteract()
    {
        if (IsBoarded) return false;
        if (!PlayerOnDeck) return true;
        // on deck: only the helm takes you back to sailing
        Vector3 a = movement.transform.position, b = seat.position;
        a.y = b.y = 0f;
        return Vector3.Distance(a, b) <= Mathf.Max(helmReach, deckToHelm + 1f);
    }

    public string PromptOverride()
    {
        return PlayerOnDeck ? helmPrompt : null;
    }

    void FixedUpdate()
    {
        if (PlayerOnDeck) GuardDeck();
    }

    // Keeps you on the boat: if there is no deck under you (you walked over the edge), you're put back.
    // Walking onto land (a jetty, the beach) is fine: then you've simply left the boat.
    void GuardDeck()
    {
        if (movement == null || !movement.enabled || body.isKinematic) { PlayerOnDeck = false; return; }

        Vector3 pos = body.position;
        if (pos.y < waterHeight - 1.5f)                     // fell anyway: back to the deck spot
        {
            body.position = transform.TransformPoint(deckSpotLocal) + Vector3.up * (playerHalfHeight + 0.05f);
            body.linearVelocity = Vector3.zero;
            return;
        }

        RaycastHit hit;
        bool hasHit = Physics.Raycast(pos, Vector3.down, out hit, playerHalfHeight + 2f, obstacles, QueryTriggerInteraction.Ignore);
        if (hasHit && hit.collider.transform.IsChildOf(transform))
        {
            lastSafeLocal = transform.InverseTransformPoint(pos);
            return;
        }
        bool underWater = !hasHit || (hit.point.y < waterHeight && WaterAt(hit.point));
        if (!underWater) { PlayerOnDeck = false; return; }  // stepped ashore

        Vector3 safe = transform.TransformPoint(lastSafeLocal);
        body.position = new Vector3(safe.x, Mathf.Max(pos.y, safe.y), safe.z);
        Vector3 v = body.linearVelocity;
        body.linearVelocity = new Vector3(0f, Mathf.Max(0f, v.y), 0f);
    }

    // Open deck spot (sky above, flat, room around you) closest to the helm.
    void FindDeckSpot()
    {
        deckSpotLocal = transform.InverseTransformPoint(seat.position);
        if (deckSpot != null) { deckSpotLocal = transform.InverseTransformPoint(deckSpot.position); return; }
        if (deckCollider == null) return;

        Bounds wb = deckCollider.bounds;
        Vector3 c = transform.InverseTransformPoint(wb.center);
        float half = Mathf.Max(wb.extents.x, wb.extents.z) + 0.5f;
        float top = c.y + wb.extents.y + 1f;
        float best = float.MaxValue;
        Vector3 seatLocal = transform.InverseTransformPoint(seat.position);
        const float step = 0.25f, r = 0.35f;

        for (float x = c.x - half; x <= c.x + half; x += step)
        for (float z = c.z - half; z <= c.z + half; z += step)
        {
            Vector3 h0;
            if (!DeckHeight(new Vector3(x, top, z), out h0)) continue;
            // open above?
            RaycastHit up;
            if (deckCollider.Raycast(new Ray(transform.TransformPoint(h0) + transform.up * 0.05f, transform.up), out up, 1.5f)) continue;
            // room around you on the same level?
            bool room = true;
            for (int i = 0; i < 4 && room; i++)
            {
                Vector3 o = Quaternion.Euler(0f, i * 90f, 0f) * Vector3.forward * r;
                Vector3 h1;
                if (!DeckHeight(new Vector3(x + o.x, top, z + o.z), out h1) || Mathf.Abs(h1.y - h0.y) > 0.08f) room = false;
            }
            if (!room) continue;
            if (h0.y > seatLocal.y + 0.6f) continue;                       // not on the cabin roof
            if (!Clear(h0)) continue;                                      // no walls / rails right next to you
            float dy = h0.y - seatLocal.y;
            float d = (new Vector2(x, z) - new Vector2(seatLocal.x, seatLocal.z)).sqrMagnitude + dy * dy * 25f; // same level as the helm first
            if (d < best) { best = d; deckSpotLocal = h0; }
        }
    }

    // Room for the player's body: nothing of the boat within ~0.45 m at knee, chest and head height.
    bool Clear(Vector3 localFeet)
    {
        Vector3 feet = transform.TransformPoint(localFeet);
        RaycastHit h;
        foreach (float y in new[] { 0.35f, 0.75f, 1.15f })
            for (int i = 0; i < 8; i++)
            {
                Vector3 dir = transform.rotation * (Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward);
                if (deckCollider.Raycast(new Ray(feet + transform.up * y, dir), out h, 0.45f)) return false;
            }
        return true;
    }

    bool DeckHeight(Vector3 localFrom, out Vector3 localHit)
    {
        localHit = Vector3.zero;
        RaycastHit h;
        if (!deckCollider.Raycast(new Ray(transform.TransformPoint(localFrom), -transform.up), out h, 20f)) return false;
        if (Vector3.Dot(h.normal, transform.up) < 0.85f) return false;   // walls, slopes
        localHit = transform.InverseTransformPoint(h.point);
        return true;
    }

    void FindPlayer()
    {
        if (movement == null) movement = FindAnyObjectByType<PlayerMovement>();
        if (movement == null) return;
        body = movement.GetComponent<Rigidbody>();
        bodyCollider = movement.GetComponent<Collider>();
        if (bodyCollider != null) playerHalfHeight = bodyCollider.bounds.extents.y;
        if (moveCamera == null) moveCamera = FindAnyObjectByType<MoveCamera>();
        if (playerCam == null) playerCam = FindAnyObjectByType<PlayerCam>();
        if (interactor == null) interactor = FindAnyObjectByType<PlayerInteractor>();
        if (hand == null) hand = FindAnyObjectByType<PlayerHand>();
        if (caster == null) caster = FindAnyObjectByType<FishingCaster>();
        if (playerCam != null) cam = playerCam.transform;
    }

    void SetHidden(bool hidden)
    {
        if (hideWhileAboard == null) return;
        foreach (var go in hideWhileAboard) if (go != null) go.SetActive(!hidden);
    }

    void SetPlayerControls(bool on)
    {
        movement.enabled = on;
        if (playerCam != null) playerCam.enabled = on;
        if (moveCamera != null) moveCamera.enabled = on;
        if (interactor != null) interactor.enabled = on;
        if (hand != null) hand.enabled = on;
        if (caster != null) caster.enabled = on;
        if (Inventory.instance != null) Inventory.instance.enabled = on;   // no hotbar keys / Y while steering
    }

    // ------------------------------------------------------------ sailing

    void Update()
    {
        float dt = Time.deltaTime;
        float throttle = 0f;
        turnInput = 0f;

        if (IsBoarded)
        {
            if (Input.GetKey(forwardKey)) throttle += 1f;
            if (Input.GetKey(reverseKey)) throttle -= 1f;
            if (Input.GetKey(leftKey)) turnInput -= 1f;
            if (Input.GetKey(rightKey)) turnInput += 1f;

            if (Input.GetKeyDown(exitKey) && Time.frameCount != boardFrame) TryLeave();
        }

        if (PlayerOnDeck) Speed = 0f;                         // anchored while you walk around
        motionWeight = Mathf.MoveTowards(motionWeight, PlayerOnDeck ? 0f : 1f, dt);

        if (throttle > 0f)
        {
            if (Speed < -0.05f) Speed *= Mathf.Exp(-brakeRate * dt);          // going backwards: brake first
            else Speed = Mathf.MoveTowards(Mathf.Max(Speed, 0f), maxSpeed, acceleration * dt);
        }
        else if (throttle < 0f)
        {
            if (Speed > 0.05f) Speed *= Mathf.Exp(-brakeRate * dt);           // going forward: exponential brake
            else Speed = Mathf.MoveTowards(Mathf.Min(Speed, 0f), -maxReverseSpeed, reverseAcceleration * dt);
        }
        else Speed = Mathf.MoveTowards(Speed, 0f, coastDrag * dt);           // no key: drift to a stop

        float speed01 = maxSpeed > 0f ? Mathf.Abs(Speed) / maxSpeed : 0f;
        yaw += turnInput * turnSpeed * Mathf.Lerp(turnInPlace, 1f, speed01) * dt;

        Vector3 forward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
        Vector3 step = forward * Speed * dt;
        Vector3 pos = transform.position;
        if (Mathf.Abs(Speed) > 0.001f)
        {
            if (Blocked(pos, Speed > 0f ? forward : -forward, step.magnitude)) Speed = 0f;   // bump: stop
            else pos += step;
        }

        float t = Time.time;
        pos.y = waterHeight + floatOffset + Mathf.Sin(t * bobSpeed) * bobHeight * motionWeight;
        lean = Mathf.Lerp(lean, -turnInput * turnLean * Mathf.Max(speed01, 0.3f), 4f * dt);
        float pitch = Mathf.Sin(t * bobSpeed * 0.8f + 1.3f) * rockAngle * motionWeight;
        float roll = (Mathf.Sin(t * bobSpeed * 0.6f) * rockAngle + lean) * motionWeight;

        transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(pitch, 0f, roll));

        if (animator != null)
        {
            bool steering = throttle != 0f || Mathf.Abs(turnInput) > 0.01f;
            float target;
            if (animationMode == AnimationMode.RowWhileSteering)
                target = steering ? Mathf.Max(speed01, 0.6f) : 0f;                  // only row while you press a key
            else
                target = IsBoarded ? Mathf.Max(speed01 * spinAtMaxSpeed, steering ? 0.6f : 0.25f) : 0f; // engine idles while aboard
            animator.speed = Mathf.Lerp(animator.speed, target, 4f * dt);
        }

        if (steeringWheel != null)
        {
            wheelAngle = Mathf.Lerp(wheelAngle, turnInput * steeringWheelAngle, 5f * dt);
            steeringWheel.localRotation = wheelBaseRotation * Quaternion.AngleAxis(wheelAngle, steeringAxis);
        }

        if (IsBoarded) UpdatePrompt();
    }

    bool Blocked(Vector3 pos, Vector3 forward, float move)
    {
        // 1) no water, or shallow water / beach under the bow
        Vector3 bow = pos + forward * (bowDistance + move);
        if (!WaterAt(bow)) return true;
        RaycastHit hit;
        if (Physics.Raycast(bow + Vector3.up * 5f, Vector3.down, out hit, 15f, obstacles, QueryTriggerInteraction.Ignore)
            && !IsMine(hit.collider) && hit.point.y > waterHeight - draft)
            return true;

        // 2) piers, rocks, anything in front
        var hits = Physics.SphereCastAll(pos + Vector3.up * 0.4f, hullRadius, forward, bowDistance - hullRadius + move,
                                         obstacles, QueryTriggerInteraction.Ignore);
        foreach (var h in hits)
            if (!IsMine(h.collider) && h.distance > 0f) return true;
        return false;
    }

    /// <summary>Is there water (a collider on the Water layer) at this spot?</summary>
    bool WaterAt(Vector3 p)
    {
        return Physics.Raycast(new Vector3(p.x, waterHeight + 3f, p.z), Vector3.down, 6f, 1 << 4, QueryTriggerInteraction.Collide);
    }

    bool IsMine(Collider c)
    {
        return c.transform.IsChildOf(transform) || (movement != null && c.transform.IsChildOf(movement.transform));
    }

    // ------------------------------------------------------------ camera

    void LateUpdate()
    {
        if (!IsBoarded || cam == null) return;

        float mx = Input.GetAxis("Mouse X"), my = Input.GetAxis("Mouse Y");
        if (Mathf.Abs(mx) > 0.01f || Mathf.Abs(my) > 0.01f) lastMouseTime = Time.time;
        camYaw += mx * mouseSensitivity;
        camPitch = Mathf.Clamp(camPitch - my * mouseSensitivity, minPitch, maxPitch);

        // not looking around and the boat is moving or turning: swing back behind it
        bool sailing = Mathf.Abs(Speed) > 0.2f || Mathf.Abs(turnInput) > 0.01f;
        if (sailing && Time.time - lastMouseTime > autoFollowDelay)
            camYaw = Mathf.LerpAngle(camYaw, yaw, 1f - Mathf.Exp(-autoFollowSpeed * Time.deltaTime));

        Vector3 pivot = transform.position + Vector3.up * camPivotHeight;
        Quaternion orbit = Quaternion.Euler(camPitch, camYaw, 0f);
        Vector3 wanted = pivot - orbit * Vector3.forward * camDistance;

        // don't go through terrain / houses
        RaycastHit hit;
        Vector3 dir = wanted - pivot;
        if (Physics.SphereCast(pivot, 0.25f, dir.normalized, out hit, dir.magnitude, obstacles, QueryTriggerInteraction.Ignore) && !IsMine(hit.collider))
            wanted = pivot + dir.normalized * Mathf.Max(1f, hit.distance - 0.1f);

        Quaternion look = Quaternion.LookRotation(pivot - wanted);

        blendT = Mathf.Min(1f, blendT + Time.deltaTime / Mathf.Max(0.01f, blendTime));
        float k = blendT * blendT * (3f - 2f * blendT);
        cam.SetPositionAndRotation(Vector3.Lerp(camFromPos, wanted, k), Quaternion.Slerp(camFromRot, look, k));
    }

    // ------------------------------------------------------------ getting out

    void UpdatePrompt()
    {
        if (Time.time >= nextExitCheck)
        {
            canExit = FindExitSpot(out exitSpot);
            nextExitCheck = Time.time + 0.25f;
        }
        if (interactor != null && interactor.promptLabel != null)
        {
            var label = interactor.promptLabel;
            if (!label.gameObject.activeSelf) label.gameObject.SetActive(true);
            label.text = canExit ? exitPrompt : (deckCollider != null ? deckPrompt : tooFarPrompt);
        }
    }

    bool FindExitSpot(out Vector3 spot)
    {
        spot = Vector3.zero;
        float best = float.MaxValue;
        float r = 0.3f, h = 1.3f;
        var cap = bodyCollider as CapsuleCollider;
        if (cap != null) { r = cap.radius * movement.transform.lossyScale.x; h = cap.height * movement.transform.lossyScale.y; }

        Vector3 centre = transform.position;
        float radius = Mathf.Max(exitSearchRadius, bowDistance + 2.5f);   // long boats: the shore can be past the bow
        for (float d = 1.6f; d <= radius; d += 0.7f)
        {
            for (int a = 0; a < 16; a++)
            {
                Vector3 dir = Quaternion.Euler(0f, a * 22.5f, 0f) * Vector3.forward;
                Vector3 p = centre + dir * d;
                RaycastHit hit;
                if (!Physics.Raycast(p + Vector3.up * 6f, Vector3.down, out hit, 14f, obstacles, QueryTriggerInteraction.Ignore)) continue;
                if (IsMine(hit.collider) || hit.normal.y < 0.6f) continue;
                if (hit.point.y < waterHeight + 0.05f && WaterAt(hit.point)) continue;   // that's under water
                Vector3 bottom = hit.point + Vector3.up * (r + 0.05f);
                Vector3 top = hit.point + Vector3.up * Mathf.Max(r + 0.06f, h - r);
                if (Physics.CheckCapsule(bottom, top, r * 0.9f, obstacles, QueryTriggerInteraction.Ignore)) continue;
                float score = (hit.point - centre).sqrMagnitude;
                if (score < best) { best = score; spot = hit.point; }
            }
            if (best < float.MaxValue) return true;   // nearest ring wins
        }
        return false;
    }

    void OnDrawGizmosSelected()
    {
        Vector3 f = transform.forward;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position + f * bowDistance, 0.15f);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, exitSearchRadius);
    }
}
