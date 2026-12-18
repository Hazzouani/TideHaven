using TMPro;
using UnityEngine;

/// <summary>
/// A little marker floating above an NPC, always turned to the camera.
///   ▼ (NPC colour)  nothing to do here
///   !  (gold)       has a quest for you
///   ?  (grey)       quest is running
///   ?  (gold)       go here: hand in fish / talk
/// </summary>
public class NpcMarker : MonoBehaviour
{
    public Color color = Color.white;
    public Color questColor = new Color32(0xE8, 0xB4, 0x4A, 0xFF);   // gold
    public Color waitingColor = new Color(0.8f, 0.8f, 0.8f, 0.9f);
    [Tooltip("Space between the top of the head and the marker (m).")]
    public float headroom = 0.35f;
    public float bobHeight = 0.06f;
    public float bobSpeed = 2.2f;
    [Tooltip("Beyond this distance (m) the marker grows, so it stays readable.")]
    public float growFrom = 6f;
    public float maxGrow = 4f;

    TextMeshPro text;
    QuestGiver giver;
    CompassTarget target;
    float height;
    QuestMark shown = (QuestMark)(-1);

    void Start()
    {
        giver = GetComponent<QuestGiver>();
        target = GetComponent<CompassTarget>();

        // the top of the head
        Bounds b = new Bounds(transform.position, Vector3.zero);
        foreach (Renderer r in GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
        height = b.max.y - transform.position.y + headroom;

        var go = new GameObject("Marker");
        go.transform.SetParent(transform, false);
        text = go.AddComponent<TextMeshPro>();
        text.alignment = TextAlignmentOptions.Center;
        text.fontStyle = FontStyles.Bold;
        text.outlineWidth = 0.2f;
        text.outlineColor = new Color32(0x0E, 0x2A, 0x3A, 0xFF);
        text.rectTransform.sizeDelta = new Vector2(1f, 1f);
    }

    void LateUpdate()
    {
        if (text == null) return;
        QuestMark mark = QuestPointer.MarkFor(target != null ? target.id : "", giver);
        if (mark != shown) Show(mark);

        Camera cam = Camera.main;
        float bob = Mathf.Sin(Time.time * bobSpeed) * bobHeight;
        text.transform.position = transform.position + Vector3.up * (height + bob);
        if (cam != null) text.transform.rotation = Quaternion.LookRotation(text.transform.position - cam.transform.position);

        // grows with distance so you can still see it from far away; "go here" pulses a little
        float distance = cam != null ? Vector3.Distance(cam.transform.position, text.transform.position) : 0f;
        float grow = Mathf.Clamp(distance / growFrom, 1f, maxGrow);
        float pulse = mark == QuestMark.TurnIn ? 1f + Mathf.Sin(Time.time * 5f) * 0.08f : 1f;
        text.transform.localScale = Vector3.one * grow * pulse;
    }

    void Show(QuestMark mark)
    {
        shown = mark;
        switch (mark)
        {
            case QuestMark.Available: text.text = "!"; text.color = questColor; text.fontSize = 6f; break;
            case QuestMark.InProgress: text.text = "?"; text.color = waitingColor; text.fontSize = 5f; break;
            case QuestMark.TurnIn: text.text = "?"; text.color = questColor; text.fontSize = 6f; break;
            default: text.text = "▼"; text.color = color; text.fontSize = 2.6f; break;
        }
    }
}
