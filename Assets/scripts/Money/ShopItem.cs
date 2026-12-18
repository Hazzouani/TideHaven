using UnityEngine;

/// <summary>
/// Put this on something you have to buy first: a fishing rod or a boat (next to its Interactable).
/// Until it is bought, E buys it (if you have enough coins) instead of using it.
/// After buying, press E again to use it.
/// </summary>
public class ShopItem : MonoBehaviour
{
    public int price = 300;
    [Tooltip("Already yours? (free items, or after buying)")]
    public bool owned = false;

    /// <summary>The text shown while you look at it.</summary>
    public string BuyPrompt(string itemName)
    {
        string cost = Wallet.Format(price) + " coins";
        if (Wallet.instance != null && Wallet.instance.CanAfford(price))
            return "Press E to buy " + itemName + " for " + cost;
        return itemName + " costs " + cost;
    }

    public void Buy()
    {
        if (owned || Wallet.instance == null) return;
        if (Wallet.instance.Spend(price)) owned = true;
        else SoundManager.Play(SfxId.Error);   // not enough coins
    }
}
