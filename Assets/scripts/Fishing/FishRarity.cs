using UnityEngine;

/// <summary>Fish rarities. The number is also the lowest rod tier that can catch it.</summary>
public enum FishRarity
{
    Common = 1,
    Uncommon = 2,
    Rare = 3,
    Epic = 4,
    Legendary = 5,
    Mythic = 6,
    UltraMythic = 7
}

public static class FishRarityInfo
{
    public static string DisplayName(FishRarity r)
    {
        return r == FishRarity.UltraMythic ? "Ultra Mythic" : r.ToString();
    }

    public static Color Color(FishRarity r)
    {
        switch (r)
        {
            case FishRarity.Common:      return new Color(0.75f, 0.75f, 0.75f);
            case FishRarity.Uncommon:    return new Color(0.36f, 0.85f, 0.36f);
            case FishRarity.Rare:        return new Color(0.30f, 0.62f, 1.00f);
            case FishRarity.Epic:        return new Color(0.72f, 0.38f, 1.00f);
            case FishRarity.Legendary:   return new Color(1.00f, 0.66f, 0.20f);
            case FishRarity.Mythic:      return new Color(1.00f, 0.32f, 0.45f);
            default:                     return new Color(1.00f, 0.92f, 0.40f); // Ultra Mythic (the label also shimmers)
        }
    }
}
