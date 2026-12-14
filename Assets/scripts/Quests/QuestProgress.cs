using System.Collections.Generic;

/// <summary>De status van een quest: niet gestart → actief → voltooid (of mislukt).</summary>
public enum QuestState
{
    NotStarted,
    Active,
    Completed,
    Failed
}

/// <summary>
/// De voortgang van één quest tijdens het spelen (de QuestData zelf verandert nooit).
/// De QuestManager maakt deze objecten; de UI leest ze alleen.
/// </summary>
public class QuestProgress
{
    public QuestData Data { get; }
    public QuestState State { get; set; } = QuestState.NotStarted;

    /// <summary>Teller per doel, in dezelfde volgorde als Data.objectives.</summary>
    public int[] Counts { get; }

    public QuestProgress(QuestData data)
    {
        Data = data;
        Counts = new int[data.objectives.Count];
    }

    public bool IsObjectiveDone(int index)
    {
        return Counts[index] >= Data.objectives[index].requiredAmount;
    }

    public bool AllObjectivesDone
    {
        get
        {
            for (int i = 0; i < Counts.Length; i++)
                if (!IsObjectiveDone(i)) return false;
            return true;
        }
    }

    /// <summary>Index van het eerste doel dat nog niet klaar is, of -1 als alles klaar is.</summary>
    public int CurrentObjectiveIndex
    {
        get
        {
            for (int i = 0; i < Counts.Length; i++)
                if (!IsObjectiveDone(i)) return i;
            return -1;
        }
    }

    /// <summary>Mag de speler dit doel al zien? (Bij quests "in volgorde" zie je de volgende stappen nog niet.)</summary>
    public bool IsObjectiveVisible(int index)
    {
        if (!Data.objectivesInOrder || State != QuestState.Active) return true;
        int current = CurrentObjectiveIndex;
        return current == -1 || index <= current;
    }

    /// <summary>Bijv. "Vang vissen: 2/3", of alleen "Praat met Bram" als er maar 1 nodig is.</summary>
    public string GetObjectiveText(int index)
    {
        QuestObjective objective = Data.objectives[index];
        if (objective.requiredAmount <= 1) return objective.description;
        int shown = System.Math.Min(Counts[index], objective.requiredAmount);
        return $"{objective.description}: {shown}/{objective.requiredAmount}";
    }

    /// <summary>Bijv. "+50 munten, +100 XP". Leeg als er geen beloning is.</summary>
    public string GetRewardText()
    {
        var parts = new List<string>();
        if (Data.rewardCoins > 0) parts.Add($"+{Data.rewardCoins} munten");
        if (Data.rewardXp > 0) parts.Add($"+{Data.rewardXp} XP");
        return string.Join(", ", parts);
    }

    public void ResetCounts()
    {
        for (int i = 0; i < Counts.Length; i++) Counts[i] = 0;
    }
}
