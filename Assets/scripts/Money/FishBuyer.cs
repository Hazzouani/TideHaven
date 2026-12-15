using UnityEngine;

/// <summary>
/// Put this on Bo (next to his Interactable and NpcDialogue).
/// While you carry fish, E sells all of them and Bo says how much he paid.
/// Without fish, E just talks like normal.
/// </summary>
[RequireComponent(typeof(Interactable))]
public class FishBuyer : MonoBehaviour, IInteractHandler, IInteractPrompt
{
    public bool CanInteract()
    {
        return true;
    }

    public string PromptOverride()
    {
        if (Wallet.instance == null || Wallet.instance.FishCount() == 0) return null; // normal "talk to Bo"
        return "Press E to sell " + Wallet.instance.FishCount() + " fish to {name} for "
               + Wallet.Format(Wallet.instance.FishWorth()) + " coins";
    }

    public void OnInteract()
    {
        if (Wallet.instance == null || Wallet.instance.FishCount() == 0) return;

        int count = Wallet.instance.FishCount();
        int earned = Wallet.instance.SellAllFish();

        string line;
        if (earned == 0) line = "Hm, these look... fake. I'll take them, but I'm not paying for them.";
        else line = count + " fish? Here you go, " + Wallet.Format(earned) + " coins. Pleasure doing business!";

        // shown after his normal line (this component comes after NpcDialogue), so this one stays on screen
        if (DialogueUI.Instance != null)
        {
            NpcDialogue dialogue = GetComponent<NpcDialogue>();
            Color nameColor = Color.white;
            float pitch = 1f;
            if (dialogue != null && dialogue.lines != null)
            {
                nameColor = dialogue.lines.nameColor;
                pitch = dialogue.lines.voicePitch;
            }
            DialogueUI.Instance.Show(GetComponent<Interactable>().npcName, line, nameColor, pitch, transform);
        }
    }
}
