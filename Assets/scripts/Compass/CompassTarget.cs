using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Something the compass can point at: an NPC or a place (like the fishing spot).
/// NPCs get their id from QuestGiver.npcId, or else from their Interactable name ("rafi").
/// </summary>
public class CompassTarget : MonoBehaviour
{
    public enum Kind { Npc, FishingSpot }

    public static readonly List<CompassTarget> All = new List<CompassTarget>();

    public Kind kind = Kind.Npc;
    [Tooltip("Same id as the quests use (QuestGiver.npcId / objective targetId). Empty = filled in automatically.")]
    public string id = "";
    [Tooltip("Name shown on the compass. Empty = the NPC's name.")]
    public string label = "";
    public Color color = Color.white;

    void Awake()
    {
        Interactable interactable = GetComponent<Interactable>();
        QuestGiver giver = GetComponent<QuestGiver>();
        if (string.IsNullOrWhiteSpace(id))
        {
            if (giver != null) id = giver.npcId;
            else if (interactable != null) id = interactable.npcName.ToLowerInvariant();
        }
        if (string.IsNullOrWhiteSpace(label) && interactable != null) label = interactable.npcName;
    }

    void OnEnable() { if (!All.Contains(this)) All.Add(this); }
    void OnDisable() { All.Remove(this); }
}

/// <summary>What a quest wants from an NPC right now (used by the NPC markers and the compass).</summary>
public enum QuestMark { None, Available, InProgress, TurnIn }

/// <summary>Small helper that reads the quest state for the markers and the compass.</summary>
public static class QuestPointer
{
    static QuestHUD hud;

    /// <summary>The quest shown in the tracker (or the newest active one).</summary>
    public static QuestProgress Tracked()
    {
        QuestManager manager = QuestManager.Instance;
        if (manager == null) return null;
        if (hud == null) hud = Object.FindAnyObjectByType<QuestHUD>();
        if (hud != null && hud.Tracked != null && hud.Tracked.State == QuestState.Active) return hud.Tracked;
        var active = manager.GetQuests(QuestState.Active);
        return active.Count > 0 ? active[active.Count - 1] : null;
    }

    /// <summary>The objective of this quest you're working on now, or null.</summary>
    public static QuestObjective Current(QuestProgress quest)
    {
        if (quest == null || quest.State != QuestState.Active) return null;
        int index = quest.CurrentObjectiveIndex;
        return index >= 0 ? quest.Data.objectives[index] : null;
    }

    /// <summary>Does any active quest want you to go to this NPC now (bring fish / talk)?</summary>
    public static bool WantsYouAt(string npcId)
    {
        QuestManager manager = QuestManager.Instance;
        if (manager == null || string.IsNullOrEmpty(npcId)) return false;
        foreach (QuestProgress quest in manager.GetQuests(QuestState.Active))
        {
            QuestObjective objective = Current(quest);
            if (objective == null || objective.type == ObjectiveType.CatchFish) continue;
            if (string.Equals(objective.targetId.Trim(), npcId, System.StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }

    /// <summary>The "!" / "?" to show above an NPC.</summary>
    public static QuestMark MarkFor(string npcId, QuestGiver giver)
    {
        if (WantsYouAt(npcId)) return QuestMark.TurnIn;
        QuestManager manager = QuestManager.Instance;
        if (giver == null || giver.questToGive == null || manager == null) return QuestMark.None;
        switch (manager.GetState(giver.questToGive))
        {
            case QuestState.NotStarted: return QuestMark.Available;
            case QuestState.Active: return QuestMark.InProgress;
            default: return QuestMark.None;
        }
    }
}
