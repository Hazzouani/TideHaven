using System.Text;
using TMPro;
using UnityEngine;

/// <summary>
/// De kleine tracker op het scherm: titel van de gevolgde quest + de doelen met voortgang.
/// Volgt automatisch de laatst gestarte actieve quest.
/// </summary>
public class QuestHUD : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Het paneel van de tracker. Wordt verborgen als er geen actieve quest is.")]
    public GameObject panel;
    public TMP_Text titleLabel;
    public TMP_Text objectivesLabel;
    [Tooltip("Optioneel: laat munten en XP zien.")]
    public TMP_Text statsLabel;

    [Header("Kleuren")]
    public Color openColor = new Color(0.96f, 0.91f, 0.83f);   // zand
    public Color doneColor = new Color(0.37f, 0.70f, 0.63f);   // zeegroen
    public Color hintColor = new Color(0.96f, 0.91f, 0.83f, 0.6f);

    [Tooltip("Toets van het questlog, alleen voor de hint-tekst.")]
    public string questLogKeyName = "J";

    QuestProgress tracked;

    /// <summary>The quest shown in the tracker (used by the compass).</summary>
    public QuestProgress Tracked => tracked;

    void Start()
    {
        QuestManager manager = QuestManager.Instance;
        if (manager != null)
        {
            manager.QuestsChanged += Refresh;
            manager.QuestStarted += Track; // nieuwe quest? die volgen we
        }
        if (PlayerStats.Instance != null) PlayerStats.Instance.Changed += RefreshStats;

        Refresh();
        RefreshStats();
    }

    void OnDestroy()
    {
        if (QuestManager.Instance != null)
        {
            QuestManager.Instance.QuestsChanged -= Refresh;
            QuestManager.Instance.QuestStarted -= Track;
        }
        if (PlayerStats.Instance != null) PlayerStats.Instance.Changed -= RefreshStats;
    }

    /// <summary>Laat deze quest zien in de tracker.</summary>
    public void Track(QuestProgress quest)
    {
        tracked = quest;
        Refresh();
    }

    void Refresh()
    {
        QuestManager manager = QuestManager.Instance;
        if (manager == null) return;

        var active = manager.GetQuests(QuestState.Active);

        // Gevolgde quest klaar of mislukt? Pak de volgende actieve.
        if (tracked == null || tracked.State != QuestState.Active)
            tracked = active.Count > 0 ? active[active.Count - 1] : null;

        if (panel != null) panel.SetActive(tracked != null);
        if (tracked == null) return;

        titleLabel.text = tracked.Data.title;

        var text = new StringBuilder();
        for (int i = 0; i < tracked.Counts.Length; i++)
        {
            if (!tracked.IsObjectiveVisible(i)) continue;

            if (tracked.IsObjectiveDone(i))
                text.AppendLine($"<color=#{Hex(doneColor)}><s>{tracked.GetObjectiveText(i)}</s></color>");
            else
                text.AppendLine($"<color=#{Hex(openColor)}>• {tracked.GetObjectiveText(i)}</color>");
        }

        int others = active.Count - 1;
        if (others > 0)
            text.AppendLine($"<size=80%><color=#{Hex(hintColor)}>+{others} other quest{(others == 1 ? "" : "s")} ({questLogKeyName})</color></size>");

        objectivesLabel.text = text.ToString().TrimEnd();
    }

    void RefreshStats()
    {
        if (statsLabel == null || PlayerStats.Instance == null) return;
        statsLabel.text = $"{PlayerStats.Instance.Coins} coins   {PlayerStats.Instance.Xp} XP";
    }

    static string Hex(Color color) => ColorUtility.ToHtmlStringRGBA(color);
}
