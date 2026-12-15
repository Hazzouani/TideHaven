using UnityEngine;

/// <summary>
/// Something on an NPC that can say something else than the normal lines (a quest, selling fish...).
/// Return null to let the next one (or the normal lines) talk.
/// </summary>
public interface ITalkOverride
{
    string OnTalk();
}

/// <summary>
/// Put this next to an Interactable. Pressing E shows the NPC's next line in the DialogueUI.
/// Pressing E while the text is still typing finishes it right away.
/// </summary>
[RequireComponent(typeof(Interactable))]
public class NpcDialogue : MonoBehaviour, IInteractHandler
{
    public NpcLines lines;

    Interactable interactable;
    ITalkOverride[] overrides;
    bool greeted;

    /// <summary>Has this NPC said its greeting yet?</summary>
    public bool Greeted => greeted || lines == null || string.IsNullOrEmpty(lines.greeting);
    int next;

    void Awake()
    {
        interactable = GetComponent<Interactable>();
        overrides = GetComponents<ITalkOverride>();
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

        // A special line (quest offer / thanks, selling fish to Bo...) goes before the normal lines.
        string line = null;
        foreach (ITalkOverride o in overrides)
        {
            line = o.OnTalk();
            if (!string.IsNullOrEmpty(line)) break;
        }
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
