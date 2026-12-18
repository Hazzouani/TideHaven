using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Your coins, and what the fish in your inventory are worth.
/// - Every fish you catch goes in the inventory (FishItem, with its price).
/// - Sell them to Bo (FishBuyer) for coins: they leave the inventory.
/// - Spend coins on rods and boats (ShopItem).
/// Shows the amount top-left next to the spinning 3D coin.
/// </summary>
public class Wallet : MonoBehaviour
{
    public static Wallet instance;

    [Header("Money")]
    [Tooltip("Coins you start with.")]
    public int coins = 0;

    [Header("Fish prices")]
    [Tooltip("Price per rarity: Common, Uncommon, Rare, Epic, Legendary, Mythic, Ultra Mythic.")]
    public int[] fishPrices = { 10, 25, 70, 200, 600, 2000, 10000 };
    [Tooltip("The lightest fish of a species is worth this times its price...")]
    public float lightBonus = 0.7f;
    [Tooltip("...and the heaviest this times its price.")]
    public float heavyBonus = 1.5f;

    [Header("UI")]
    public Text coinsText;
    public Text fishText;
    [Tooltip("The 3D coin next to the number. It spins, and pops when you get coins.")]
    public Transform coinModel;
    public float spinSpeed = 90f;

    [Header("Player")]
    [Tooltip("Used to see which rod caught the fish.")]
    public PlayerHand hand;

    Vector3 coinScale;
    int shownCount = -1, shownWorth = -1;
    float pop;

    void Awake()
    {
        instance = this;
        if (coinModel != null) coinScale = coinModel.localScale;
    }

    void Start()
    {
        UpdateUI();
    }

    void Update()
    {
        // fish picked up, dropped or sold? update the "N fish · worth X" line
        if (FishCount() != shownCount || FishWorth() != shownWorth) UpdateUI();

        if (coinModel == null) return;
        coinModel.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
        pop = Mathf.MoveTowards(pop, 0f, Time.deltaTime * 2.5f);
        coinModel.localScale = coinScale * (1f + pop * 0.35f);
    }

    // ---------- fish ----------

    /// <summary>What a fish you just caught is worth. Fish from the test rod (only catches Ultra Mythics) are worthless.</summary>
    public int CatchValue(FishCatch fish)
    {
        FishingRod rod = null;
        if (hand != null && hand.Held != null) rod = hand.Held.GetComponent<FishingRod>();
        if (rod != null && rod.onlyOwnRarity) return 0;
        return FishValue(fish);
    }

    /// <summary>What a fish is worth: the price of its rarity, a bit more if it is heavy.</summary>
    public int FishValue(FishCatch fish)
    {
        int price = fishPrices[(int)fish.Rarity - 1];
        float heaviness = Mathf.InverseLerp(fish.Species.minWeightKg, fish.Species.maxWeightKg, fish.WeightKg); // 0 = lightest, 1 = heaviest
        return Mathf.RoundToInt(price * Mathf.Lerp(lightBonus, heavyBonus, heaviness));
    }

    /// <summary>Fish in the inventory.</summary>
    public int FishCount()
    {
        int count = 0;
        if (Inventory.instance == null) return 0;
        foreach (PickupItem item in Inventory.instance.AllItems())
            if (item != null && item.GetComponent<FishItem>() != null) count++;
        return count;
    }

    /// <summary>What all fish in the inventory are worth together.</summary>
    public int FishWorth()
    {
        int total = 0;
        if (Inventory.instance == null) return 0;
        foreach (PickupItem item in Inventory.instance.AllItems())
        {
            FishItem fish = item != null ? item.GetComponent<FishItem>() : null;
            if (fish != null) total += fish.value;
        }
        return total;
    }

    /// <summary>Sells every fish in the inventory (they are gone afterwards). Returns the coins you got.</summary>
    public int SellAllFish()
    {
        if (Inventory.instance == null) return 0;
        int total = 0;
        foreach (PickupItem item in Inventory.instance.RemoveItems(i => i != null && i.GetComponent<FishItem>() != null))
        {
            total += item.GetComponent<FishItem>().value;
            Destroy(item.gameObject);
        }
        AddCoins(total);
        SoundManager.Play(total > 0 ? SfxId.Coins : SfxId.Thud);
        return total;
    }

    // ---------- coins ----------

    public void AddCoins(int amount)
    {
        coins += amount;
        if (amount > 0) pop = 1f;
        UpdateUI();
    }

    public bool CanAfford(int price)
    {
        return coins >= price;
    }

    /// <summary>Pays the price if you have enough. Returns false (and pays nothing) if you don't.</summary>
    public bool Spend(int price)
    {
        if (coins < price) return false;
        coins -= price;
        UpdateUI();
        SoundManager.Play(SfxId.Buy, 1f, 0f);
        return true;
    }

    /// <summary>1250 -> "1,250"</summary>
    public static string Format(int amount)
    {
        return amount.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
    }

    void UpdateUI()
    {
        shownCount = FishCount();
        shownWorth = FishWorth();
        if (coinsText != null) coinsText.text = Format(coins);

        if (fishText != null)
        {
            if (FishCount() == 0) fishText.text = "";
            else fishText.text = FishCount() + " fish  ·  worth " + Format(FishWorth()) + "  ·  sell to Bo";
        }
    }
}
