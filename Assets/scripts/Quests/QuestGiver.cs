using UnityEngine;

/// <summary>
/// Put this on an NPC next to NpcDialogue. Talking to the NPC (E):
///  - the very first time the NPC just greets you (its normal greeting),
///  - then it gives questToGive, with offerLine,
///  - fish you have to bring (DeliverFish objectives) are taken from your inventory when you have enough,
///    otherwise the NPC says missingLine,
///  - while the quest runs it switches between reminderLine and its normal lines,
///  - thanksLine when the quest finishes here. After that only the normal lines.
/// Also counts for "talk to" objectives with this npcId.
/// </summary>
[RequireComponent(typeof(NpcDialogue))]
public class QuestGiver : MonoBehaviour, ITalkOverride
{
    [Tooltip("Id used by TalkToNpc / DeliverFish objectives (targetId), e.g. \"rafi\".")]
    public string npcId = "npc";
    public QuestData questToGive;

    [TextArea(1, 3)] public string offerLine = "Kun je me ergens mee helpen?";
    [TextArea(1, 3)] public string reminderLine = "Hoe gaat het? Ik wacht nog op je.";
    [TextArea(1, 3)] public string missingLine = "You don't have the fish with you yet. Come back when you do!";
    [TextArea(1, 3)] public string thanksLine = "Geweldig, bedankt!";

    NpcDialogue dialogue;
    int activeTalks;

    void Awake()
    {
        dialogue = GetComponent<NpcDialogue>();
    }

    /// <summary>Called by NpcDialogue when you talk. Returns the line to say, or null for the normal lines.</summary>
    public string OnTalk()
    {
        QuestManager manager = QuestManager.Instance;
        QuestState before = manager != null && questToGive != null ? manager.GetState(questToGive) : QuestState.NotStarted;

        bool missing = manager != null && HandDeliveries(manager);
        QuestEvents.ReportNpcTalkedTo(npcId);

        if (manager == null || questToGive == null) return null;

        if (before == QuestState.NotStarted)
        {
            // first meeting: the normal greeting first, the quest the next time you talk
            if (dialogue != null && !dialogue.Greeted) return null;
            activeTalks = 0;
            return manager.StartQuest(questToGive) ? Pick(offerLine, questToGive.description) : null;
        }

        if (before == QuestState.Active)
        {
            if (manager.GetState(questToGive) == QuestState.Completed) return Pick(thanksLine, null);
            if (missing) return Pick(missingLine, null);
            // reminder and normal lines take turns, so you still hear the NPC's tips
            activeTalks++;
            return activeTalks % 2 == 1 ? Pick(reminderLine, null) : null;
        }

        return null;
    }

    /// <summary>Hands over fish this NPC is waiting for. Returns true if it waited for fish you don't have (enough of).</summary>
    bool HandDeliveries(QuestManager manager)
    {
        bool missing = false;
        foreach (var open in manager.OpenDeliveries(npcId))
        {
            QuestProgress quest = open.Key;
            int index = open.Value;
            QuestObjective objective = quest.Data.objectives[index];
            int need = objective.requiredAmount - quest.Counts[index];

            Inventory inventory = Inventory.instance;
            System.Predicate<PickupItem> isFish = item =>
            {
                FishItem fish = item.GetComponent<FishItem>();
                return fish != null && fish.species != null && QuestManager.FishMatches(objective.fishId, fish.species.displayName);
            };
            int have = inventory != null ? inventory.CountItems(isFish) : 0;
            if (have < need) { missing = true; continue; }   // all at once, or nothing

            foreach (PickupItem item in inventory.RemoveItems(isFish, need)) Destroy(item.gameObject);
            manager.AddDelivery(quest, index, need);
        }
        return missing;
    }

    static string Pick(string line, string fallback)
    {
        return string.IsNullOrWhiteSpace(line) ? fallback : line;
    }
}
