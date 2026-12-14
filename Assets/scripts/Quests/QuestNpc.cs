using TMPro;
using UnityEngine;

/// <summary>
/// Zet dit op een NPC. Sta dichtbij en druk op E om te "praten":
/// - de NPC zegt een van zijn zinnetjes (in het prompt-vak onderin)
/// - het quest-systeem hoort dat je met deze NPC gepraat hebt (voor doelen "Praat met ...")
/// - optioneel start er een quest (deze NPC is dan de questgever)
/// Staan er meerdere NPC's dichtbij? Dan praat je met de dichtstbijzijnde.
/// Heb je later een eigen gesprekssysteem? Roep dan Talk() aan vanuit dat systeem en zet Talk Key op None.
/// </summary>
public class QuestNpc : MonoBehaviour
{
    [Tooltip("Id dat je ook in de doelen gebruikt, bijv. \"rafi\".")]
    public string npcId = "npc";

    [Tooltip("Naam in de prompt, bijv. \"Visser Rafi\".")]
    public string displayName = "NPC";

    [Tooltip("Optioneel: deze quest start als je met deze NPC praat.")]
    public QuestData questToGive;

    [Tooltip("Wat de NPC zegt als je met hem praat (op volgorde, daarna weer van voren af aan).")]
    [TextArea(1, 3)] public string[] lines;

    [Header("Praten")]
    [Tooltip("None = deze NPC luistert zelf niet naar een toets.")]
    public KeyCode talkKey = KeyCode.E;
    [Tooltip("Hoe dichtbij (meter) je moet staan.")]
    public float talkRange = 3f;
    [Tooltip("Hoe lang (seconden) een zinnetje in beeld blijft.")]
    public float lineTime = 3.5f;

    [Header("Prompt (gedeeld door alle NPC's)")]
    [Tooltip("Tekst op het scherm voor \"Druk op E om te praten met ...\" en voor de zinnetjes.")]
    public TMP_Text promptLabel;
    [Tooltip("Optioneel: het object dat aan/uit gaat (bijv. een paneel met de tekst erin). Leeg = alleen de tekst zelf.")]
    public GameObject promptRoot;
    public string promptFormat = "Druk op E om te praten met {name}";

    // De NPC waar je nu bij staat. Alleen die toont de prompt en reageert op E.
    static QuestNpc active;

    Transform player;
    int nextLine;
    float sayingUntil;

    GameObject PromptObject => promptRoot != null ? promptRoot : (promptLabel != null ? promptLabel.gameObject : null);

    void OnDisable()
    {
        if (active == this) SetActiveNpc(null);
    }

    void Update()
    {
        // We gebruiken de camera als positie van de speler, dan hoef je niets in te stellen.
        if (player == null)
        {
            if (Camera.main == null) return;
            player = Camera.main.transform;
        }

        float distance = FlatDistance(player.position, transform.position);
        bool inRange = distance <= talkRange;

        if (inRange && active != this)
        {
            // Word de actieve NPC als er nog geen is, of als wij dichterbij staan.
            if (active == null || distance < FlatDistance(player.position, active.transform.position))
                SetActiveNpc(this);
        }
        else if (!inRange && active == this)
        {
            SetActiveNpc(null);
        }

        if (active != this) return;

        // Zinnetje voorbij? Dan weer de normale prompt.
        if (sayingUntil > 0f && Time.time >= sayingUntil)
        {
            sayingUntil = 0f;
            ShowPrompt();
        }

        if (talkKey != KeyCode.None && Input.GetKeyDown(talkKey)) Talk();
    }

    /// <summary>Praat met deze NPC: zinnetje, eventueel quest starten, en het gesprek melden.</summary>
    public void Talk()
    {
        if (lines != null && lines.Length > 0 && promptLabel != null)
        {
            string line = lines[nextLine % lines.Length];
            nextLine++;
            promptLabel.text = $"<color=#E8B44A>{displayName}:</color> {line}";
            if (PromptObject != null) PromptObject.SetActive(true);
            sayingUntil = Time.time + lineTime;
        }

        QuestManager manager = QuestManager.Instance;
        if (manager != null && questToGive != null && manager.GetState(questToGive) == QuestState.NotStarted)
            manager.StartQuest(questToGive);

        QuestEvents.ReportNpcTalkedTo(npcId);
    }

    static void SetActiveNpc(QuestNpc npc)
    {
        QuestNpc previous = active;
        active = npc;

        if (npc != null)
        {
            npc.sayingUntil = 0f;
            npc.ShowPrompt();
        }
        else if (previous != null && previous.PromptObject != null)
        {
            previous.PromptObject.SetActive(false);
        }
    }

    void ShowPrompt()
    {
        if (promptLabel == null) return;
        promptLabel.text = promptFormat.Replace("{name}", displayName);
        if (PromptObject != null) PromptObject.SetActive(true);
    }

    // Afstand zonder hoogte, zodat het niet uitmaakt hoe lang de speler is.
    static float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f;
        b.y = 0f;
        return Vector3.Distance(a, b);
    }

    // Laat de praat-afstand zien in de Scene view als de NPC geselecteerd is.
    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.37f, 0.7f, 0.63f);
        Gizmos.DrawWireSphere(transform.position, talkRange);
    }
}
