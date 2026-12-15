using System.Collections.Generic;
using UnityEngine;

/// <summary>Soorten doelen. Nieuwe soort nodig? Voeg hem hier toe en meld hem via QuestEvents.</summary>
public enum ObjectiveType
{
    TalkToNpc,
    CatchFish,
    /// <summary>Hand fish from your inventory to an NPC (targetId = npc id, fishId = which fish, empty = any).</summary>
    DeliverFish
}

/// <summary>Eén doel van een quest, bijv. "Vang vissen" (3x).</summary>
[System.Serializable]
public class QuestObjective
{
    [Tooltip("Tekst in de tracker, bijv. \"Vang vissen\". De teller (1/3) komt er vanzelf achter.")]
    public string description = "Nieuw doel";

    public ObjectiveType type = ObjectiveType.CatchFish;

    [Tooltip("Welke NPC of vis meetelt. Moet gelijk zijn aan het id op QuestNpc of FishCatchReporter.\nLeeg = elke NPC / elke vis telt.")]
    public string targetId = "";

    [Tooltip("Only for DeliverFish: which fish (species name, e.g. \"Mackerel\"). Empty = any fish.")]
    public string fishId = "";
    [Min(1)] public int requiredAmount = 1;
}

/// <summary>
/// Eén quest. Maak er een via Assets > Create > TideHaven > Quest
/// en sleep hem daarna in de lijst "All Quests" van de QuestManager.
/// </summary>
[CreateAssetMenu(fileName = "NewQuest", menuName = "TideHaven/Quest")]
public class QuestData : ScriptableObject
{
    [Tooltip("Uniek id, gebruikt in het save-bestand. Niet meer veranderen als spelers al opgeslagen hebben.")]
    public string questId = "";

    public string title = "Nieuwe quest";

    [TextArea(2, 5)] public string description;

    [Tooltip("Aan: de doelen moeten één voor één, in volgorde.\nUit: alle doelen tellen tegelijk.")]
    public bool objectivesInOrder = true;

    public List<QuestObjective> objectives = new List<QuestObjective>();

    [Header("Beloning")]
    [Min(0)] public int rewardCoins;
    [Min(0)] public int rewardXp;

    [Header("Start")]
    [Tooltip("Start vanzelf zodra het spel begint (anders via een QuestNpc of QuestManager.StartQuest).")]
    public bool startAutomatically;

    // Leeg id? Dan nemen we de naam van het bestand, zodat er altijd een id is.
    void OnValidate()
    {
        if (string.IsNullOrWhiteSpace(questId)) questId = name;
    }
}
