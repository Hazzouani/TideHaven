using UnityEngine;

/// <summary>Put this on a rod. Tier N catches fish up to rarity N (1 = Common ... 7 = Ultra Mythic).</summary>
public class FishingRod : MonoBehaviour
{
    [Range(1, 7)] public int tier = 1;
    [Tooltip("Only catch fish of exactly this tier's rarity (e.g. a test rod that only catches Ultra Mythics).")]
    public bool onlyOwnRarity = false;
}
