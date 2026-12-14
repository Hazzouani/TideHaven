using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

/// <summary>
/// Het questlog: opent en sluit met J en laat actieve, voltooide en mislukte quests zien.
/// Zet dit script op een object dat altijd aan staat (bijv. de Canvas), niet op het paneel zelf,
/// anders kan hij de toets niet meer horen als het paneel dicht is.
/// </summary>
public class QuestLogUI : MonoBehaviour
{
    [Header("References")]
    public GameObject panel;
    public TMP_Text contentLabel;

    [Header("Instellingen")]
    public KeyCode toggleKey = KeyCode.J;

    [Header("Kleuren")]
    public Color headerColor = new Color(0.91f, 0.71f, 0.29f);  // goud
    public Color textColor = new Color(0.96f, 0.91f, 0.83f);    // zand
    public Color doneColor = new Color(0.37f, 0.70f, 0.63f);    // zeegroen
    public Color failedColor = new Color(0.85f, 0.42f, 0.38f);  // koraalrood

    public bool IsOpen => panel != null && panel.activeSelf;

    void Start()
    {
        if (panel != null) panel.SetActive(false);
        if (QuestManager.Instance != null) QuestManager.Instance.QuestsChanged += RefreshIfOpen;
    }

    void OnDestroy()
    {
        if (QuestManager.Instance != null) QuestManager.Instance.QuestsChanged -= RefreshIfOpen;
    }

    void Update()
    {
        if (Input.GetKeyDown(toggleKey)) Toggle();
    }

    public void Toggle()
    {
        if (panel == null) return;
        panel.SetActive(!panel.activeSelf);
        if (panel.activeSelf) Refresh();
    }

    void RefreshIfOpen()
    {
        if (IsOpen) Refresh();
    }

    void Refresh()
    {
        QuestManager manager = QuestManager.Instance;
        if (manager == null || contentLabel == null) return;

        var text = new StringBuilder();
        AddSection(text, "Actief", manager.GetQuests(QuestState.Active), true);
        AddSection(text, "Voltooid", manager.GetQuests(QuestState.Completed), false);
        AddSection(text, "Mislukt", manager.GetQuests(QuestState.Failed), false);

        if (text.Length == 0)
            text.Append($"<color=#{Hex(textColor)}>Nog geen quests. Praat eens met de mensen in de haven.</color>");

        contentLabel.text = text.ToString().TrimEnd();
    }

    void AddSection(StringBuilder text, string header, List<QuestProgress> quests, bool showDetails)
    {
        if (quests.Count == 0) return;

        text.AppendLine($"<size=120%><b><color=#{Hex(headerColor)}>{header}</color></b></size>");

        foreach (QuestProgress quest in quests)
        {
            Color titleColor = quest.State == QuestState.Completed ? doneColor
                             : quest.State == QuestState.Failed ? failedColor
                             : textColor;
            text.AppendLine($"<b><color=#{Hex(titleColor)}>{quest.Data.title}</color></b>");

            if (showDetails)
            {
                if (!string.IsNullOrWhiteSpace(quest.Data.description))
                    text.AppendLine($"<size=85%><i><color=#{Hex(textColor)}>{quest.Data.description}</color></i></size>");

                for (int i = 0; i < quest.Counts.Length; i++)
                {
                    if (!quest.IsObjectiveVisible(i)) continue;
                    if (quest.IsObjectiveDone(i))
                        text.AppendLine($"<color=#{Hex(doneColor)}>   <s>{quest.GetObjectiveText(i)}</s></color>");
                    else
                        text.AppendLine($"<color=#{Hex(textColor)}>   • {quest.GetObjectiveText(i)}</color>");
                }

                string reward = quest.GetRewardText();
                if (reward.Length > 0)
                    text.AppendLine($"<size=85%><color=#{Hex(headerColor)}>   Beloning: {reward}</color></size>");
            }
            text.AppendLine();
        }
    }

    static string Hex(Color color) => ColorUtility.ToHtmlStringRGBA(color);
}
