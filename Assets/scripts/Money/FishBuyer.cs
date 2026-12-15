using UnityEngine;

/// <summary>
/// Put this on Bo (next to his Interactable and NpcDialogue).
/// While you have fish in your inventory, E sells all of them and Bo says how much he paid.
/// Without fish, E just talks like normal.
/// Bo's line goes through NpcDialogue (ITalkOverride), so the order of the components doesn't matter.
/// </summary>
[RequireComponent(typeof(Interactable))]
[RequireComponent(typeof(NpcDialogue))]
public class FishBuyer : MonoBehaviour, ITalkOverride, IInteractPrompt
{
    public bool CanInteract()
    {
        return true;
    }

    public string PromptOverride()
    {
        if (Wallet.instance == null || Wallet.instance.FishCount() == 0) return null; // normal "talk to Bo"
        return "Press E to sell " + Wallet.instance.FishCount() + " fish to {name} for "
               + Wallet.Format(Wallet.instance.FishWorth()) + " coins";
    }

    public string OnTalk()
    {
        if (Wallet.instance == null || Wallet.instance.FishCount() == 0) return null; // no fish: normal lines

        int count = Wallet.instance.FishCount();
        int earned = Wallet.instance.SellAllFish();

        if (earned == 0) return "Hm, these look... fake. I'll take them, but I'm not paying for them.";
        return count + " fish? Here you go, " + Wallet.Format(earned) + " coins. Pleasure doing business!";
    }
}
