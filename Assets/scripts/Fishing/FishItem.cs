using UnityEngine;

/// <summary>
/// A caught fish as an item: lives in the inventory, can be held (by the tail) and dropped.
/// Created by FishCatcher when you land a fish.
/// </summary>
public class FishItem : MonoBehaviour
{
    public FishSpecies species;
    public FishRarity rarity;
    public float weightKg;
    [Tooltip("Coins Bo pays for this fish (set when it is caught).")]
    public int value;

    /// <summary>Length of a fish item in the world / in your hand (m).</summary>
    public const float ItemLength = 0.45f;
    public const float UltraMythicItemLength = 1.0f;

    [Tooltip("Where the fish's middle sits relative to the hand socket while held (socket space).")]
    public Vector3 holdOffset = new Vector3(-0.32f, 0.22f, 0.15f);

    PickupItem pickup;
    Transform model;
    bool onGround;

    void Awake()
    {
        pickup = GetComponent<PickupItem>();
        model = transform.Find("Model");
    }

    // PickupItem holds things like a rod; a fish is shown side-on instead: lying flat, head to the left.
    void LateUpdate()
    {
        if (pickup == null || model == null) return;
        if (!pickup.IsHeld)
        {
            if (!onGround && transform.parent == null) LieOnSide();   // just dropped
            return;
        }
        onGround = false;
        if (transform.parent == null) return;
        // the model stands head-up inside us; undo that and turn it round: lying flat, back up, head to the left
        transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * Quaternion.Euler(0f, 0f, -90f);
        Bounds b = new Bounds(model.position, Vector3.zero); bool first = true;
        foreach (var r in model.GetComponentsInChildren<Renderer>())
        {
            if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds);
        }
        transform.position += transform.parent.TransformPoint(holdOffset) - b.center;
    }

    // A dropped fish lies flat on its side (PickupItem would stand it up like a rod).
    void LieOnSide()
    {
        onGround = true;
        Bounds before = ModelBounds();
        Vector3 centre = before.center;
        // find the floor under it (ignoring the fish itself)
        float ground = before.min.y;
        float best = float.MaxValue;
        foreach (var hit in Physics.RaycastAll(centre + Vector3.up * 1.5f, Vector3.down, 6f, ~(1 << 2), QueryTriggerInteraction.Ignore))
            if (!hit.collider.transform.IsChildOf(transform) && hit.distance < best) { best = hit.distance; ground = hit.point.y; }
        float yaw = transform.eulerAngles.y;
        transform.rotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(-90f, 0f, 0f);   // side down, head along the ground
        Bounds after = ModelBounds();
        transform.position += new Vector3(centre.x - after.center.x, ground - after.min.y, centre.z - after.center.z);
    }

    Bounds ModelBounds()
    {
        Bounds b = new Bounds(model.position, Vector3.zero); bool first = true;
        foreach (var r in model.GetComponentsInChildren<Renderer>())
        {
            if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds);
        }
        return b;
    }

    /// <summary>Builds a pick-up-able fish object (inactive until it's put somewhere).</summary>
    public static PickupItem Create(FishCatch c, Vector3 position)
    {
        var root = new GameObject("Fish_" + c.Species.displayName);
        root.SetActive(false);                 // so PickupItem.Awake runs after everything is set up
        root.transform.position = position;

        // the model, standing on its tail (head up) - that's how PickupItem expects things on the rack
        var model = Object.Instantiate(c.Species.model, root.transform);
        model.name = "Model";
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);   // fish face +X -> head points up
        foreach (var col in model.GetComponentsInChildren<Collider>()) Object.Destroy(col);

        Bounds b = RendererBounds(model);
        float len = Mathf.Max(b.size.x, b.size.y, b.size.z);
        float want = c.Rarity == FishRarity.UltraMythic ? UltraMythicItemLength : ItemLength;
        if (len > 0.0001f) model.transform.localScale *= want / len;
        b = RendererBounds(model);
        model.transform.position += position - new Vector3(b.center.x, b.min.y, b.center.z);   // tail on the ground point
        b = RendererBounds(model);

        var box = root.AddComponent<BoxCollider>();
        box.center = root.transform.InverseTransformPoint(b.center);
        box.size = b.size;

        root.AddComponent<Interactable>();
        var item = root.AddComponent<PickupItem>();
        item.itemName = c.Species.displayName;
        item.icon = c.Species.icon;
        item.stackable = true;
        item.dropInsteadOfReturn = true;
        item.holdPitch = -70f;      // head hangs down
        item.holdYaw = 0f;
        item.gripHeight = 0.1f;     // held by the tail

        var fish = root.AddComponent<FishItem>();
        fish.species = c.Species; fish.rarity = c.Rarity; fish.weightKg = c.WeightKg;
        fish.value = Wallet.instance != null ? Wallet.instance.CatchValue(c) : 0;

        root.SetActive(true);       // PickupItem.Awake: remembers this spot and works out the grip
        return item;
    }

    static Bounds RendererBounds(GameObject go)
    {
        Bounds b = new Bounds(go.transform.position, Vector3.zero); bool first = true;
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds);
        }
        return b;
    }
}
