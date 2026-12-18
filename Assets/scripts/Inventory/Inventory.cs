using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// The whole inventory: 3 hotbar slots + 10 inventory slots.
/// - Picking something up with E puts it in the first free hotbar slot, otherwise in the inventory.
/// - 1, 2, 3 select a hotbar slot. The item in the selected slot is held in your hand.
/// - Y opens/closes the inventory (the mouse is free while it is open).
/// - Drag items between slots. Drag an item out of the inventory to drop it on the ground.
/// - Q puts the held item back where you found it.
/// </summary>
public class Inventory : MonoBehaviour
{
    public static Inventory instance;

    [Header("Slots")]
    public Slot[] hotbarSlots;
    public Slot[] inventorySlots;

    [Header("UI")]
    [Tooltip("The panel with the 10 inventory slots. Hidden while the inventory is closed.")]
    public GameObject inventoryPanel;
    [Tooltip("Icon that follows the mouse while dragging.")]
    public Image dragIcon;

    [Header("Player")]
    public PlayerHand hand;
    [Tooltip("Turned off while the inventory is open, so the camera doesn't turn.")]
    public PlayerCam playerCam;
    [Tooltip("Turned off while the inventory is open, so E does nothing.")]
    public PlayerInteractor interactor;
    [Tooltip("Turned off while the inventory is open, so clicking doesn't cast.")]
    public FishingCaster fishingCaster;

    [Header("Keys")]
    public KeyCode openKey = KeyCode.Y;
    public KeyCode putBackKey = KeyCode.Q;

    [Header("Colours")]
    public Color slotColor = new Color(0.72f, 0.78f, 0.72f, 0.45f);
    public Color selectedColor = new Color(0.95f, 1f, 0.92f, 0.8f);

    [Header("Dropping")]
    [Tooltip("How far in front of you a dropped item lands (metres).")]
    public float dropDistance = 1.5f;

    Slot[] allSlots;      // hotbar first, then inventory
    int selected = 0;     // selected hotbar slot
    bool isOpen = false;
    Slot dragFrom;        // the slot we are dragging from (null = not dragging)

    void Awake()
    {
        instance = this;

        allSlots = new Slot[hotbarSlots.Length + inventorySlots.Length];
        hotbarSlots.CopyTo(allSlots, 0);
        inventorySlots.CopyTo(allSlots, hotbarSlots.Length);
    }

    void Start()
    {
        dragIcon.gameObject.SetActive(false);
        SetOpen(false);
        RefreshAll();
    }

    void Update()
    {
        if (Input.GetKeyDown(openKey)) SetOpen(!isOpen);

        if (!HengelController.CastThisFrame)   // 1-3 from the physical rod are a cast, not a hotbar switch
        {
            if (Input.GetKeyDown(KeyCode.Alpha1)) Select(0);
            if (Input.GetKeyDown(KeyCode.Alpha2)) Select(1);
            if (Input.GetKeyDown(KeyCode.Alpha3)) Select(2);
        }

        if (!isOpen && Input.GetKeyDown(putBackKey)) PutBackSelected();
    }

    // ---------- adding items ----------

    /// <summary>Puts an item from the world into the inventory. Returns false if there is no room.</summary>
    /// <param name="showFullMessage">The player picked this up himself: show "Inventory full" / play the pickup sound.
    /// False for caught fish (FishCatcher has its own text and sound).</param>
    public bool AddItem(PickupItem item, bool showFullMessage = true)
    {
        Slot slot = FindStack(item);
        if (slot == null) slot = FindEmptySlot();

        if (slot == null)
        {
            if (showFullMessage) { HudMessage.Show("Inventory full"); SoundManager.Play(SfxId.Error); }
            return false;
        }

        slot.items.Add(item);
        item.Hide();
        RefreshAll();
        if (showFullMessage) SoundManager.Play(SfxId.Pickup);
        return true;
    }

    /// <summary>Every item in the hotbar and the inventory (stacks count each item).</summary>
    public IEnumerable<PickupItem> AllItems()
    {
        if (allSlots == null) yield break;
        foreach (Slot slot in allSlots)
            foreach (PickupItem item in slot.items)
                yield return item;
    }

    /// <summary>How many items match (stacks count each item).</summary>
    public int CountItems(System.Predicate<PickupItem> match)
    {
        int count = 0;
        foreach (PickupItem item in AllItems()) if (item != null && match(item)) count++;
        return count;
    }

    /// <summary>Takes every item that matches out of the inventory and returns them (e.g. selling fish).</summary>
    public List<PickupItem> RemoveItems(System.Predicate<PickupItem> match)
    {
        return RemoveItems(match, int.MaxValue);
    }

    /// <summary>Takes at most max matching items out of the inventory and returns them (e.g. handing fish to an NPC).</summary>
    public List<PickupItem> RemoveItems(System.Predicate<PickupItem> match, int max)
    {
        var removed = new List<PickupItem>();
        foreach (Slot slot in allSlots)
        {
            for (int i = slot.items.Count - 1; i >= 0; i--)
            {
                if (removed.Count >= max) break;
                PickupItem item = slot.items[i];
                if (!match(item)) continue;
                if (hand.Held == item) hand.Empty();
                slot.items.RemoveAt(i);
                removed.Add(item);
            }
        }
        if (removed.Count > 0) RefreshAll();
        return removed;
    }

    /// <summary>A slot that already has this kind of item (only for stackable items).</summary>
    Slot FindStack(PickupItem item)
    {
        if (!item.stackable) return null;

        foreach (Slot slot in allSlots)
        {
            PickupItem other = slot.GetItem();
            if (other != null && other.stackable && other.itemName == item.itemName) return slot;
        }
        return null;
    }

    /// <summary>The first empty slot: hotbar first, then inventory.</summary>
    Slot FindEmptySlot()
    {
        foreach (Slot slot in allSlots)
        {
            if (slot.IsEmpty()) return slot;
        }
        return null;
    }

    // ---------- hotbar ----------

    void Select(int index)
    {
        if (index >= hotbarSlots.Length) return;
        if (index != selected) SoundManager.Play(SfxId.Select);
        selected = index;
        RefreshAll();
    }

    /// <summary>Q: puts the selected item back where it was found.</summary>
    void PutBackSelected()
    {
        Slot slot = hotbarSlots[selected];
        if (slot.IsEmpty()) return;

        // things that have no place to go back to (caught fish): drop them in front of you
        if (slot.GetItem().dropInsteadOfReturn) { DropToWorld(slot); return; }

        foreach (PickupItem item in slot.items)
        {
            if (hand.Held == item) hand.Empty();
            item.ReturnToOrigin();
        }
        slot.items.Clear();
        RefreshAll();
    }

    /// <summary>Updates every slot's picture and puts the selected hotbar item in your hand.</summary>
    void RefreshAll()
    {
        foreach (Slot slot in allSlots)
        {
            slot.UpdateUI();
            slot.background.color = slotColor;
        }
        hotbarSlots[selected].background.color = selectedColor;

        PickupItem selectedItem = hotbarSlots[selected].GetItem();
        if (selectedItem == null) hand.Empty();
        else hand.Hold(selectedItem);
    }

    // ---------- open / close ----------

    void SetOpen(bool open)
    {
        if (open != isOpen) SoundManager.Play(open ? SfxId.InventoryOpen : SfxId.InventoryClose);
        isOpen = open;
        inventoryPanel.SetActive(open);

        // free the mouse while the inventory is open
        if (open) Cursor.lockState = CursorLockMode.None;
        else Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = open;

        if (playerCam != null) playerCam.enabled = !open;
        if (interactor != null) interactor.enabled = !open;
        if (fishingCaster != null) fishingCaster.enabled = !open;

        if (!open)
        {
            dragFrom = null;
            dragIcon.gameObject.SetActive(false);
        }
    }

    // ---------- drag and drop (called by Slot) ----------

    public void StartDrag(Slot slot)
    {
        dragFrom = slot;
        dragIcon.sprite = slot.GetItem().icon;
        dragIcon.gameObject.SetActive(dragIcon.sprite != null);
    }

    public void MoveDragIcon(Vector2 mousePosition)
    {
        dragIcon.transform.position = mousePosition;
    }

    /// <summary>Released on another slot: swap the two slots (or stack them).</summary>
    public void DropOnSlot(Slot target)
    {
        if (dragFrom == null) return;

        if (target != dragFrom)
        {
            PickupItem a = dragFrom.GetItem();
            PickupItem b = target.GetItem();

            if (b != null && a.stackable && b.stackable && a.itemName == b.itemName)
            {
                // same stackable item: put them together
                target.items.AddRange(dragFrom.items);
                dragFrom.items.Clear();
            }
            else
            {
                // swap
                var temp = target.items;
                target.items = dragFrom.items;
                dragFrom.items = temp;
            }
        }

        dragFrom = null; // handled, so EndDrag won't drop it
        RefreshAll();
    }

    /// <summary>Drag finished. If it was released outside the inventory, drop the item on the ground.</summary>
    public void EndDrag(PointerEventData eventData)
    {
        dragIcon.gameObject.SetActive(false);
        if (dragFrom == null) return;

        // nothing of the UI under the mouse = dragged out of the inventory
        if (eventData.pointerCurrentRaycast.gameObject == null) DropToWorld(dragFrom);

        dragFrom = null;
    }

    /// <summary>Drops everything in a slot on the ground in front of the player.</summary>
    /// <summary>Drops one item of the slot (the top of a stack) in front of you.</summary>
    void DropToWorld(Slot slot)
    {
        Transform cam = hand.transform;
        Vector3 forward = cam.forward;
        forward.y = 0f;
        forward.Normalize();

        int mask = ~(1 << 2); // everything except Ignore Raycast (the player)
        Vector3 spot = cam.position + forward * dropDistance;
        RaycastHit hit;

        // don't drop it through a wall
        if (Physics.Raycast(cam.position, forward, out hit, dropDistance, mask, QueryTriggerInteraction.Ignore))
            spot = hit.point - forward * 0.3f;

        // find the floor under that spot
        if (Physics.Raycast(spot, Vector3.down, out hit, 20f, mask, QueryTriggerInteraction.Ignore))
            spot = hit.point;

        PickupItem item = slot.items[slot.items.Count - 1];
        if (hand.Held == item) hand.Empty();
        slot.items.RemoveAt(slot.items.Count - 1);
        item.DropAt(spot, forward);
        SoundManager.Play(SfxId.Drop);
        RefreshAll();
    }
}
