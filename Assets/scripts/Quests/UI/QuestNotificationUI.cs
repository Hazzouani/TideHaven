using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Korte melding bovenin beeld: "Nieuwe quest", "Doel gehaald", "Quest voltooid".
/// Meerdere meldingen tegelijk? Dan komen ze netjes na elkaar.
/// </summary>
public class QuestNotificationUI : MonoBehaviour
{
    [Header("References")]
    [Tooltip("CanvasGroup op het meldingspaneel (voor het in- en uitfaden).")]
    public CanvasGroup group;
    public TMP_Text headerLabel;
    public TMP_Text bodyLabel;

    [Header("Timing")]
    public float showTime = 2.5f;
    public float fadeTime = 0.35f;

    readonly Queue<(string header, string body)> queue = new Queue<(string, string)>();
    Coroutine playing;

    void Start()
    {
        if (group != null) group.alpha = 0f;

        QuestManager manager = QuestManager.Instance;
        if (manager == null) return;
        manager.QuestStarted += OnQuestStarted;
        manager.ObjectiveCompleted += OnObjectiveCompleted;
        manager.QuestCompleted += OnQuestCompleted;
        manager.QuestFailed += OnQuestFailed;
    }

    void OnDestroy()
    {
        QuestManager manager = QuestManager.Instance;
        if (manager == null) return;
        manager.QuestStarted -= OnQuestStarted;
        manager.ObjectiveCompleted -= OnObjectiveCompleted;
        manager.QuestCompleted -= OnQuestCompleted;
        manager.QuestFailed -= OnQuestFailed;
    }

    void OnQuestStarted(QuestProgress quest) => Show("New quest", quest.Data.title);

    void OnObjectiveCompleted(QuestProgress quest, int index)
    {
        // Laatste doel? Dan komt zo "Quest voltooid", dus geen dubbele melding.
        if (quest.AllObjectivesDone) return;
        Show("Objective complete", quest.Data.objectives[index].description);
    }

    void OnQuestCompleted(QuestProgress quest)
    {
        string reward = quest.GetRewardText();
        Show("Quest complete!", reward.Length > 0 ? $"{quest.Data.title}\n{reward}" : quest.Data.title);
    }

    void OnQuestFailed(QuestProgress quest) => Show("Quest failed", quest.Data.title);

    /// <summary>Zet een melding in de rij. Kan ook vanuit andere scripts.</summary>
    public void Show(string header, string body)
    {
        queue.Enqueue((header, body));
        if (playing == null) playing = StartCoroutine(PlayQueue());
    }

    IEnumerator PlayQueue()
    {
        while (queue.Count > 0)
        {
            var (header, body) = queue.Dequeue();
            headerLabel.text = header;
            bodyLabel.text = body;

            yield return Fade(0f, 1f);
            yield return new WaitForSecondsRealtime(showTime);
            yield return Fade(1f, 0f);
        }
        playing = null;
    }

    IEnumerator Fade(float from, float to)
    {
        for (float t = 0f; t < fadeTime; t += Time.unscaledDeltaTime)
        {
            group.alpha = Mathf.Lerp(from, to, t / fadeTime);
            yield return null;
        }
        group.alpha = to;
    }
}
