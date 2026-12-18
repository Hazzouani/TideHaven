using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Het centrale quest-systeem. Er is er één per scene.
/// - houdt bij welke quests niet gestart / actief / voltooid / mislukt zijn
/// - luistert naar QuestEvents (NPC gesproken, vis gevangen) en telt de doelen op
/// - geeft beloningen via PlayerStats
/// - slaat alles op als JSON en laadt het weer bij de start
/// De UI-scripts luisteren naar de events hieronder.
/// </summary>
public class QuestManager : MonoBehaviour
{
    public static QuestManager Instance { get; private set; }

    [Tooltip("Alle quests in de game. Een quest die hier niet in staat, kan niet starten of geladen worden.")]
    public List<QuestData> allQuests = new List<QuestData>();

    [Header("Opslaan")]
    public bool useSaveFile = true;
    public string saveFileName = "tidehaven_save.json";

    // Events voor de UI (en voor andere scripts die iets willen doen bij een quest).
    public event Action<QuestProgress> QuestStarted;
    public event Action<QuestProgress, int> ObjectiveProgressed;   // quest + index van het doel
    public event Action<QuestProgress, int> ObjectiveCompleted;
    public event Action<QuestProgress> QuestCompleted;
    public event Action<QuestProgress> QuestFailed;
    /// <summary>"Er is iets veranderd": handig om een lijst of tracker te verversen.</summary>
    public event Action QuestsChanged;

    readonly Dictionary<string, QuestProgress> progress = new Dictionary<string, QuestProgress>();

    public string SavePath => Path.Combine(Application.persistentDataPath, saveFileName);

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("Er staan twee QuestManagers in de scene. Deze wordt verwijderd.", this);
            Destroy(gameObject);
            return;
        }
        Instance = this;

        foreach (QuestData quest in allQuests)
        {
            if (quest == null) continue;
            if (progress.ContainsKey(quest.questId))
            {
                Debug.LogWarning($"Quest-id '{quest.questId}' komt twee keer voor. Geef elke quest een eigen id.", quest);
                continue;
            }
            progress.Add(quest.questId, new QuestProgress(quest));
        }
    }

    void OnEnable()
    {
        QuestEvents.NpcTalkedTo += HandleNpcTalkedTo;
        QuestEvents.FishCaught += HandleFishCaught;
    }

    void OnDisable()
    {
        QuestEvents.NpcTalkedTo -= HandleNpcTalkedTo;
        QuestEvents.FishCaught -= HandleFishCaught;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    IEnumerator Start()
    {
        if (useSaveFile) Load();
        QuestsChanged?.Invoke();

        // Eén frame wachten, zodat de UI al luistert en de melding van een automatische quest laat zien.
        yield return null;
        foreach (QuestProgress quest in progress.Values)
        {
            if (quest.Data.startAutomatically && quest.State == QuestState.NotStarted)
                StartQuest(quest.Data);
        }
    }

    void OnApplicationQuit()
    {
        if (useSaveFile) Save();
    }

    // ---------- Opvragen (voor UI en andere scripts) ----------

    public QuestProgress GetProgress(QuestData quest)
    {
        if (quest == null) return null;
        progress.TryGetValue(quest.questId, out QuestProgress result);
        return result;
    }

    public QuestState GetState(QuestData quest)
    {
        QuestProgress result = GetProgress(quest);
        return result != null ? result.State : QuestState.NotStarted;
    }

    /// <summary>Alle quests met een bepaalde status, in de volgorde van de lijst "All Quests".</summary>
    public List<QuestProgress> GetQuests(QuestState state)
    {
        var list = new List<QuestProgress>();
        foreach (QuestProgress quest in progress.Values)
            if (quest.State == state) list.Add(quest);
        return list;
    }

    // ---------- Quests starten / laten mislukken ----------

    /// <summary>Start een quest. Geeft false als hij al gestart (of klaar) is.</summary>
    public bool StartQuest(QuestData quest)
    {
        QuestProgress target = GetProgress(quest);
        if (target == null)
        {
            Debug.LogWarning($"Quest '{(quest != null ? quest.name : "null")}' staat niet in de lijst All Quests van de QuestManager.", this);
            return false;
        }
        if (target.State != QuestState.NotStarted) return false;

        target.ResetCounts();
        target.State = QuestState.Active;
        QuestStarted?.Invoke(target);

        TryComplete(target); // een quest zonder doelen is meteen klaar
        QuestsChanged?.Invoke();
        if (useSaveFile) Save();
        return true;
    }

    /// <summary>Laat een actieve quest mislukken (bijv. vanuit een timer of een keuze in een gesprek).</summary>
    public void FailQuest(QuestData quest)
    {
        QuestProgress target = GetProgress(quest);
        if (target == null || target.State != QuestState.Active) return;

        target.State = QuestState.Failed;
        QuestFailed?.Invoke(target);
        QuestsChanged?.Invoke();
        if (useSaveFile) Save();
    }

    // ---------- Voortgang ----------

    void HandleNpcTalkedTo(string npcId) => AddProgress(ObjectiveType.TalkToNpc, npcId);
    void HandleFishCaught(string fishId) => AddProgress(ObjectiveType.CatchFish, fishId);

    /// <summary>Telt +1 op bij elk actief doel dat bij deze gebeurtenis past.</summary>
    void AddProgress(ObjectiveType type, string targetId)
    {
        bool changed = false;

        foreach (QuestProgress quest in progress.Values)
        {
            if (quest.State != QuestState.Active) continue;

            for (int i = 0; i < quest.Counts.Length; i++)
            {
                if (quest.IsObjectiveDone(i)) continue;
                // In volgorde? Dan telt alleen het huidige doel.
                if (quest.Data.objectivesInOrder && i != quest.CurrentObjectiveIndex) continue;

                QuestObjective objective = quest.Data.objectives[i];
                if (objective.type != type) continue;
                if (!MatchesTarget(objective.targetId, targetId)) continue;

                quest.Counts[i]++;
                changed = true;
                ObjectiveProgressed?.Invoke(quest, i);
                if (quest.IsObjectiveDone(i)) ObjectiveCompleted?.Invoke(quest, i);

                // Eén gebeurtenis = één stap. Anders zou één vis meteen twee stappen afmaken.
                if (quest.Data.objectivesInOrder) break;
            }

            TryComplete(quest);
        }

        if (!changed) return;
        QuestsChanged?.Invoke();
        if (useSaveFile) Save();
    }

    // ---------- Fish delivery (DeliverFish) ----------

    /// <summary>The DeliverFish objectives this NPC is waiting for right now (quest + objective index).</summary>
    public List<KeyValuePair<QuestProgress, int>> OpenDeliveries(string npcId)
    {
        var list = new List<KeyValuePair<QuestProgress, int>>();
        foreach (QuestProgress quest in progress.Values)
        {
            if (quest.State != QuestState.Active) continue;
            for (int i = 0; i < quest.Counts.Length; i++)
            {
                if (quest.IsObjectiveDone(i)) continue;
                if (quest.Data.objectivesInOrder && i != quest.CurrentObjectiveIndex) continue;
                QuestObjective objective = quest.Data.objectives[i];
                if (objective.type == ObjectiveType.DeliverFish && MatchesTarget(objective.targetId, npcId))
                    list.Add(new KeyValuePair<QuestProgress, int>(quest, i));
            }
        }
        return list;
    }

    /// <summary>Counts handed-over fish for a DeliverFish objective (the caller already took them from the inventory).</summary>
    public void AddDelivery(QuestProgress quest, int index, int amount)
    {
        if (quest == null || quest.State != QuestState.Active || amount <= 0) return;
        quest.Counts[index] += amount;
        ObjectiveProgressed?.Invoke(quest, index);
        if (quest.IsObjectiveDone(index)) ObjectiveCompleted?.Invoke(quest, index);
        TryComplete(quest);
        QuestsChanged?.Invoke();
        if (useSaveFile) Save();
    }

    /// <summary>Does this fish species count for a fishId? Empty fishId = every fish.</summary>
    public static bool FishMatches(string fishId, string species) => MatchesTarget(fishId, species);

    static bool MatchesTarget(string wanted, string actual)
    {
        if (string.IsNullOrWhiteSpace(wanted)) return true; // leeg = alles telt
        return string.Equals(wanted.Trim(), actual?.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    void TryComplete(QuestProgress quest)
    {
        if (quest.State != QuestState.Active || !quest.AllObjectivesDone) return;

        quest.State = QuestState.Completed;
        GiveRewards(quest.Data);
        QuestCompleted?.Invoke(quest);
    }

    void GiveRewards(QuestData quest)
    {
        if (quest.rewardCoins == 0 && quest.rewardXp == 0) return;

        // coins go in Melih's Wallet (the one you spend at the shops), XP stays in PlayerStats
        if (Wallet.instance != null)
        {
            Wallet.instance.AddCoins(quest.rewardCoins);
            if (PlayerStats.Instance != null) PlayerStats.Instance.AddXp(quest.rewardXp);
            return;
        }
        if (PlayerStats.Instance == null)
        {
            Debug.LogWarning("Geen PlayerStats in de scene, dus de beloning kan nergens heen. Zet PlayerStats op hetzelfde object als de QuestManager.", this);
            return;
        }
        PlayerStats.Instance.AddCoins(quest.rewardCoins);
        PlayerStats.Instance.AddXp(quest.rewardXp);
    }

    // ---------- Opslaan en laden (JSON) ----------

    [Serializable]
    class SaveData
    {
        public int coins;
        public int xp;
        public List<QuestSave> quests = new List<QuestSave>();
    }

    [Serializable]
    class QuestSave
    {
        public string questId;
        public QuestState state;
        public int[] counts;
    }

    public void Save()
    {
        var data = new SaveData();
        if (PlayerStats.Instance != null)
        {
            data.coins = PlayerStats.Instance.Coins;
            data.xp = PlayerStats.Instance.Xp;
        }
        foreach (QuestProgress quest in progress.Values)
        {
            data.quests.Add(new QuestSave
            {
                questId = quest.Data.questId,
                state = quest.State,
                counts = (int[])quest.Counts.Clone()
            });
        }

        try
        {
            File.WriteAllText(SavePath, JsonUtility.ToJson(data, true));
        }
        catch (Exception e)
        {
            Debug.LogError($"Opslaan mislukt: {e.Message}", this);
        }
    }

    public void Load()
    {
        if (!File.Exists(SavePath)) return;

        SaveData data;
        try
        {
            data = JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));
        }
        catch (Exception e)
        {
            Debug.LogError($"Save-bestand kon niet gelezen worden: {e.Message}", this);
            return;
        }
        if (data == null) return;

        if (PlayerStats.Instance != null) PlayerStats.Instance.SetValues(data.coins, data.xp);

        foreach (QuestSave saved in data.quests)
        {
            if (!progress.TryGetValue(saved.questId, out QuestProgress quest)) continue; // quest bestaat niet meer
            quest.State = saved.state;
            // Doelen veranderd na het opslaan? Dan nemen we over wat nog past.
            int count = saved.counts == null ? 0 : Mathf.Min(saved.counts.Length, quest.Counts.Length);
            for (int i = 0; i < count; i++) quest.Counts[i] = saved.counts[i];
        }
    }

    /// <summary>Om te testen: zet alle quests terug en wist het save-bestand. (Rechtsklik op het component.)</summary>
    [ContextMenu("Reset alle quests en wis save")]
    public void ResetAll()
    {
        foreach (QuestProgress quest in progress.Values)
        {
            quest.State = QuestState.NotStarted;
            quest.ResetCounts();
        }
        if (PlayerStats.Instance != null) PlayerStats.Instance.SetValues(0, 0);
        if (File.Exists(SavePath)) File.Delete(SavePath);
        QuestsChanged?.Invoke();
        Debug.Log("Quests gereset en save gewist.", this);
    }
}
