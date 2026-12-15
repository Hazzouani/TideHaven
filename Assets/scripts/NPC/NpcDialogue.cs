using UnityEngine;

/// <summary>
/// Put this next to an Interactable. Pressing E shows the NPC's next line in the DialogueUI.
/// Pressing E while the text is still typing finishes it right away.
/// </summary>
[RequireComponent(typeof(Interactable))]
public class NpcDialogue : MonoBehaviour, IInteractHandler
{
    public NpcLines lines;

    Interactable interactable;
    QuestGiver questGiver;
    bool greeted;
    int next;

    void Awake()
    {
        interactable = GetComponent<Interactable>();
        questGiver = GetComponent<QuestGiver>();
    }

    void IInteractHandler.OnInteract()
    {
        Talk();
    }

    public void Talk()
    {
        if (lines == null || DialogueUI.Instance == null) return;

        // Still typing this NPC's line? Then E just finishes it.
        if (DialogueUI.Instance.IsTyping && DialogueUI.Instance.Speaker == transform)
        {
            DialogueUI.Instance.FinishTyping();
            return;
        }

        // A quest line (offer / reminder / thanks) goes before the normal lines.
        string line = questGiver != null ? questGiver.OnTalk() : null;
        if (string.IsNullOrEmpty(line)) line = NextLine();
        if (string.IsNullOrEmpty(line)) return;
        DialogueUI.Instance.Show(interactable.npcName, line, lines.nameColor, lines.voicePitch, transform);
    }

    string NextLine()
    {
        if (!greeted && !string.IsNullOrEmpty(lines.greeting))
        {
            greeted = true;
            return lines.greeting;
        }
        greeted = true;
        if (lines.lines == null || lines.lines.Length == 0) return lines.greeting;
        string line = lines.lines[next % lines.lines.Length];
        next++;
        return line;
    }
}
