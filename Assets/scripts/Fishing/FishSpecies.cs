using UnityEngine;

/// <summary>One kind of fish. Create via Assets > Create > TideHaven > Fish Species.</summary>
[CreateAssetMenu(fileName = "FishSpecies", menuName = "TideHaven/Fish Species")]
public class FishSpecies : ScriptableObject
{
    public string displayName = "Fish";
    public FishRarity rarity = FishRarity.Common;
    [Tooltip("The 3D model (FBX or prefab) shown when you catch it.")]
    public GameObject model;
    [Tooltip("Picture in the inventory slot.")]
    public Sprite icon;
    [Tooltip("Weight range in kg; a caught fish gets a random weight in between.")]
    public float minWeightKg = 0.5f;
    public float maxWeightKg = 3f;
}
