using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Your coins and the fish you are carrying.
/// - Every fish you catch goes in here (FishCatcher.FishCaught).
/// - Sell them to Bo (FishBuyer) for coins.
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

    List<int> fishValues = new List<int>(); // what each fish you carry is worth
    Vector3 coinScale;
    float pop;

    void Awake()
    {
        instance = this;
        if (coinModel != null) coinScale = coinModel.localScale;
    }

    void OnEnable() { FishCatcher.FishCaught += OnFishCaught; }
    void OnDisable() { FishCatcher.FishCaught -= OnFishCaught; }

    void Start()
    {
        UpdateUI();
    }

    void Update()
    {
        if (coinModel == null) return;
        coinModel.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
        pop = Mathf.MoveTowards(pop, 0f, Time.deltaTime * 2.5f);
        coinModel.localScale = coinScale * (1f + pop * 0.35f);
    }

    // ---------- fish ----------

    void OnFishCaught(FishCatch fish)
    {
        int value = FishValue(fish);

        // the test rod (only catches Ultra Mythics) gives worthless fish
        FishingRod rod = null;
        if (hand != null && hand.Held != null) rod = hand.Held.GetComponent<FishingRod>();
        if (rod != null && rod.onlyOwnRarity) value = 0;

        fishValues.Add(value);
        UpdateUI();
    }

    /// <summary>What a fish is worth: the price of its rarity, a bit more if it is heavy.</summary>
    public int FishValue(FishCatch fish)
    {
        int price = fishPrices[(int)fish.Rarity - 1];
        float heaviness = Mathf.InverseLerp(fish.Species.minWeightKg, fish.Species.maxWeightKg, fish.WeightKg); // 0 = lightest, 1 = heaviest
        return Mathf.RoundToInt(price * Mathf.Lerp(lightBonus, heavyBonus, heaviness));
    }

    public int FishCount()
    {
        return fishValues.Count;
    }

    public int FishWorth()
    {
        int total = 0;
        foreach (int value in fishValues) total += value;
        return total;
    }

    /// <summary>Sells every fish you carry. Returns the coins you got.</summary>
    public int SellAllFish()
    {
        int total = FishWorth();
        fishValues.Clear();
        AddCoins(total);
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
        return true;
    }

    /// <summary>1250 -> "1,250"</summary>
    public static string Format(int amount)
    {
        return amount.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
    }

    void UpdateUI()
    {
        if (coinsText != null) coinsText.text = Format(coins);

        if (fishText != null)
        {
            if (FishCount() == 0) fishText.text = "";
            else fishText.text = FishCount() + " fish  ·  worth " + Format(FishWorth()) + "  ·  sell to Bo";
        }
    }
}
