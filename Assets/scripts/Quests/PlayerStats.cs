using System;
using UnityEngine;

/// <summary>
/// Houdt de munten en XP van de speler bij. Zet hem op hetzelfde GameObject als de QuestManager.
/// De QuestManager geeft hier de beloningen en slaat de waarden mee op.
/// </summary>
public class PlayerStats : MonoBehaviour
{
    public static PlayerStats Instance { get; private set; }

    public int Coins { get; private set; }
    public int Xp { get; private set; }

    /// <summary>Wordt aangeroepen als munten of XP veranderen (handig voor de UI).</summary>
    public event Action Changed;

    void Awake()
    {
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void AddCoins(int amount)
    {
        if (amount == 0) return;
        Coins = Mathf.Max(0, Coins + amount);
        Changed?.Invoke();
    }

    public void AddXp(int amount)
    {
        if (amount == 0) return;
        Xp = Mathf.Max(0, Xp + amount);
        Changed?.Invoke();
    }

    /// <summary>Alleen voor het laden van een save.</summary>
    public void SetValues(int coins, int xp)
    {
        Coins = Mathf.Max(0, coins);
        Xp = Mathf.Max(0, xp);
        Changed?.Invoke();
    }
}
