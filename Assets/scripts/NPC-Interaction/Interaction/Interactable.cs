using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Implement this on a component next to an Interactable to react when the player presses E on it
/// (used by NpcDialogue and Boat). Called directly, so it never depends on event listeners.
/// </summary>
public interface IInteractHandler
{
    void OnInteract();
}

/// <summary>
/// Optional: implement this next to an Interactable to decide when it can be used
/// and to change its prompt (e.g. a boat says "take the helm" when you stand on it).
/// </summary>
public interface IInteractPrompt
{
    bool CanInteract();
    /// <summary>Return null to keep the normal prompt.</summary>
    string PromptOverride();
}

/// <summary>
/// Put this on anything the player can interact with (E key).
/// Needs a Collider on this object or a child so the PlayerInteractor raycast can hit it.
/// What happens on E: every IInteractHandler on this object (dialogue, boat, ...) plus anything hooked into OnInteract.
/// </summary>
public class Interactable : MonoBehaviour
{
    [Tooltip("Name shown in the prompt, e.g. \"Mina\"")]
    public string npcName = "NPC";

    [Tooltip("Prompt text. {name} is replaced by npcName.")]
    public string promptFormat = "Press E to talk to {name}";

    [Tooltip("How far away you can use this (m). 0 = the player's normal range. Boats use more, so you can board from a high jetty.")]
    public float reach = 0f;

    [Tooltip("Called when the player presses E while looking at this object.")]
    public UnityEvent OnInteract = new UnityEvent();

    public string PromptText
    {
        get
        {
            // not bought yet? then it shows the price
            ShopItem shop = GetComponent<ShopItem>();
            if (shop != null && !shop.owned) return shop.BuyPrompt(npcName);

            foreach (var p in GetComponents<IInteractPrompt>())
            {
                string o = p.PromptOverride();
                if (!string.IsNullOrEmpty(o)) return o.Replace("{name}", npcName);
            }
            return promptFormat.Replace("{name}", npcName);
        }
    }

    /// <summary>False when something on this object says it can't be used right now.</summary>
    public bool CanInteract
    {
        get
        {
            // something for sale can always be looked at (to buy it)
            ShopItem shop = GetComponent<ShopItem>();
            if (shop != null && !shop.owned) return true;

            foreach (var p in GetComponents<IInteractPrompt>())
                if (!p.CanInteract()) return false;
            return true;
        }
    }

    public void Interact()
    {
        Debug.Log($"Interacting with {npcName}", this);

        // not bought yet: E buys it (use it with the next E)
        ShopItem shop = GetComponent<ShopItem>();
        if (shop != null && !shop.owned)
        {
            shop.Buy();
            return;
        }

        foreach (var handler in GetComponents<IInteractHandler>())
            handler.OnInteract();
        OnInteract?.Invoke();
    }
}
