using UnityEngine;

/// <summary>
/// Put this on an NPC next to NpcDialogue. Talking to the NPC (E):
///  - counts for "talk to / bring to" objectives with this npcId,
///  - gives questToGive the first time, with offerLine,
///  - says reminderLine while the quest is still running, thanksLine when it finishes here.
/// After that the NPC just uses its normal NpcLines again.
/// </summary>
public class QuestGiver : MonoBehaviour, ITalkOverride
{
    [Tooltip("Id used by TalkToNpc objectives (targetId), e.g. \"rafi\".")]
    public string npcId = "npc";
    public QuestData questToGive;

    [TextArea(1, 3)] public string offerLine = "Kun je me ergens mee helpen?";
    [TextArea(1, 3)] public string reminderLine = "Hoe gaat het? Ik wacht nog op je.";
    [TextArea(1, 3)] public string thanksLine = "Geweldig, bedankt!";

    /// <summary>Called by NpcDialogue when you talk. Returns the line to say, or null for the normal lines.</summary>
    public string OnTalk()
    {
        QuestManager manager = QuestManager.Instance;
        QuestState before = manager != null && questToGive != null ? manager.GetState(questToGive) : QuestState.NotStarted;

        QuestEvents.ReportNpcTalkedTo(npcId);

        if (manager == null || questToGive == null) return null;

        if (before == QuestState.NotStarted)
            return manager.StartQuest(questToGive) ? Pick(offerLine, questToGive.description) : null;

        if (before == QuestState.Active)
            return manager.GetState(questToGive) == QuestState.Completed ? Pick(thanksLine, null) : Pick(reminderLine, null);

        return null;
    }

    static string Pick(string line, string fallback)
    {
        return string.IsNullOrWhiteSpace(line) ? fallback : line;
    }
}
