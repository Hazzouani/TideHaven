using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// One square in the inventory or the hotbar.
/// It remembers which items are in it and shows the icon + amount.
/// Dragging is passed on to the Inventory, which decides what happens.
/// </summary>
public class Slot : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
{
    public Image background;
    public Image iconImage;
    public Text amountText;

    // The items in this slot. Usually 1. More than 1 only for stackable items.
    public List<PickupItem> items = new List<PickupItem>();

    public PickupItem GetItem()
    {
        if (items.Count == 0) return null;
        return items[0];
    }

    public int GetAmount()
    {
        return items.Count;
    }

    public bool IsEmpty()
    {
        return items.Count == 0;
    }

    /// <summary>Shows the icon and amount of what is in this slot.</summary>
    public void UpdateUI()
    {
        PickupItem item = GetItem();

        if (item == null || item.icon == null)
        {
            iconImage.enabled = false;
        }
        else
        {
            iconImage.enabled = true;
            iconImage.sprite = item.icon;
        }

        if (items.Count > 1) amountText.text = items.Count.ToString();
        else amountText.text = "";
    }

    // ---------- drag and drop (called by Unity's EventSystem) ----------

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (!IsEmpty()) Inventory.instance.StartDrag(this);
    }

    public void OnDrag(PointerEventData eventData)
    {
        Inventory.instance.MoveDragIcon(eventData.position);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        Inventory.instance.EndDrag(eventData);
    }

    public void OnDrop(PointerEventData eventData)
    {
        Inventory.instance.DropOnSlot(this);
    }
}
