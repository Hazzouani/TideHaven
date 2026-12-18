using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// All fish you can catch, and how likely each rarity is.
/// A rod of tier N catches rarities 1..N; the chances below are only compared among those.
/// </summary>
[CreateAssetMenu(fileName = "FishDatabase", menuName = "TideHaven/Fish Database")]
public class FishDatabase : ScriptableObject
{
    public List<FishSpecies> species = new List<FishSpecies>();

    [Tooltip("Relative chance per rarity: Common, Uncommon, Rare, Epic, Legendary, Mythic, Ultra Mythic.")]
    public float[] rarityWeights = { 50f, 25f, 13f, 7f, 3.5f, 1.2f, 0.3f };

    /// <summary>Picks a random fish this rod can catch. Null if there is none.</summary>
    public FishSpecies Pick(int rodTier, bool onlyOwnRarity = false)
    {
        rodTier = Mathf.Clamp(rodTier, 1, 7);
        if (onlyOwnRarity) return RandomOf((FishRarity)rodTier);
        float total = 0f;
        for (int r = 1; r <= rodTier; r++)
            if (Has((FishRarity)r)) total += Weight(r);
        if (total <= 0f) return null;

        float roll = Random.value * total;
        for (int r = 1; r <= rodTier; r++)
        {
            if (!Has((FishRarity)r)) continue;
            roll -= Weight(r);
            if (roll <= 0f) return RandomOf((FishRarity)r);
        }
        return RandomOf((FishRarity)rodTier);
    }

    float Weight(int rarity)
    {
        return rarityWeights != null && rarity - 1 < rarityWeights.Length ? Mathf.Max(0f, rarityWeights[rarity - 1]) : 0f;
    }

    bool Has(FishRarity r)
    {
        foreach (var s in species) if (s != null && s.rarity == r) return true;
        return false;
    }

    FishSpecies RandomOf(FishRarity r)
    {
        var pool = new List<FishSpecies>();
        foreach (var s in species) if (s != null && s.rarity == r) pool.Add(s);
        return pool.Count > 0 ? pool[Random.Range(0, pool.Count)] : null;
    }
}
