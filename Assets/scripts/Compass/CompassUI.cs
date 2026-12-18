using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Compass bar at the top of the screen. Turns with the camera.
/// Shows N/E/S/W, NPCs that have a quest for you (!), and where your tracked quest wants you to go:
///   catching fish  -> the fishing spot
///   objectives done -> the NPC you hand it in to (?), with the distance.
/// Targets behind you stick to the edge of the bar so you always know which way to turn.
/// </summary>
public class CompassUI : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The bar. Its width is the visible part of the compass.")]
    public RectTransform bar;
    [Tooltip("Parent for the N/E/S/W letters and ticks (masked by the bar).")]
    public RectTransform scale;
    [Tooltip("Parent for the markers (not masked, so markers can sit on the edges).")]
    public RectTransform markerLayer;

    [Header("Look")]
    [Tooltip("How many degrees fit in the bar.")]
    public float visibleAngle = 180f;
    [Tooltip("Height of the N/E/S/W row and of the marker row inside the bar.")]
    public float letterY = 11f;
    public float markerY = -12f;
    [Tooltip("Markers behind you stop this far from the ends of the bar.")]
    public float edgeInset = 16f;
    public Color letterColor = new Color32(0xF4, 0xE9, 0xD3, 0xFF);
    public Color tickColor = new Color32(0xF4, 0xE9, 0xD3, 0x80);
    public Color questColor = new Color32(0xE8, 0xB4, 0x4A, 0xFF);
    public Color fishingColor = new Color32(0x5E, 0xB2, 0xA1, 0xFF);

    class Heading { public RectTransform rect; public Graphic graphic; public float angle; }
    class Marker { public RectTransform rect; public TMP_Text icon; public TMP_Text info; }

    readonly List<Heading> headings = new List<Heading>();
    readonly List<Marker> markers = new List<Marker>();

    void Start()
    {
        string[] names = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
        for (int i = 0; i < 8; i++)
        {
            TMP_Text t = NewText(scale, names[i], i % 2 == 0 ? 22 : 15, letterColor);
            t.fontStyle = i % 2 == 0 ? FontStyles.Bold : FontStyles.Normal;
            headings.Add(new Heading { rect = t.rectTransform, graphic = t, angle = i * 45f });
        }
        for (int a = 15; a < 360; a += 15)
        {
            if (a % 45 == 0) continue;
            var go = new GameObject("Tick", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(scale, false);
            var img = go.GetComponent<Image>();
            img.color = tickColor; img.raycastTarget = false;
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(2f, 10f);
            headings.Add(new Heading { rect = rt, graphic = img, angle = a });
        }
    }

    void LateUpdate()
    {
        Camera cam = Camera.main;
        if (cam == null || bar == null) return;
        float yaw = cam.transform.eulerAngles.y;
        float half = bar.rect.width * 0.5f;
        float halfAngle = visibleAngle * 0.5f;

        // letters and ticks
        foreach (Heading h in headings)
        {
            float delta = Mathf.DeltaAngle(yaw, h.angle);
            bool visible = Mathf.Abs(delta) <= halfAngle;
            h.rect.gameObject.SetActive(visible);
            if (!visible) continue;
            h.rect.anchoredPosition = new Vector2(delta / halfAngle * half, h.graphic is Image ? letterY - 2f : letterY);
            Color c = h.graphic.color;
            c.a = (h.graphic is Image ? tickColor.a : 1f) * Mathf.Clamp01((halfAngle - Mathf.Abs(delta)) / 25f);   // fade at the ends
            h.graphic.color = c;
        }

        // markers
        int used = 0;
        QuestProgress tracked = QuestPointer.Tracked();
        QuestObjective objective = QuestPointer.Current(tracked);
        Vector3 from = cam.transform.position;

        foreach (CompassTarget target in CompassTarget.All)
        {
            if (target == null) continue;
            string icon = null, info = null;
            Color color = questColor;
            bool big = false;

            if (target.kind == CompassTarget.Kind.FishingSpot)
            {
                if (objective == null || objective.type != ObjectiveType.CatchFish) continue;
                icon = "≈"; color = fishingColor; big = true; info = Meters(from, target.transform.position);
            }
            else
            {
                QuestMark mark = QuestPointer.MarkFor(target.id, target.GetComponent<QuestGiver>());
                if (mark == QuestMark.Available) { icon = "!"; info = ""; }
                else if (mark == QuestMark.TurnIn) { icon = "?"; big = true; info = target.label + "  " + Meters(from, target.transform.position); }
                else continue;
            }

            Marker m = GetMarker(used++);
            Vector3 dir = target.transform.position - from;
            float bearing = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            float delta = Mathf.Clamp(Mathf.DeltaAngle(yaw, bearing), -halfAngle, halfAngle);
            m.rect.anchoredPosition = new Vector2(Mathf.Clamp(delta / halfAngle * half, -half + edgeInset, half - edgeInset), markerY);
            m.icon.text = icon;
            m.icon.color = color;
            m.icon.fontSize = big ? 28 : 22;
            m.info.text = info;
            m.info.color = new Color(color.r, color.g, color.b, big ? 1f : 0.75f);
            if (big) m.rect.SetAsLastSibling();   // the quest target is drawn on top
        }
        for (int i = used; i < markers.Count; i++) markers[i].rect.gameObject.SetActive(false);
    }

    static string Meters(Vector3 a, Vector3 b)
    {
        a.y = 0f; b.y = 0f;
        return Mathf.RoundToInt(Vector3.Distance(a, b)) + "m";
    }

    Marker GetMarker(int index)
    {
        while (markers.Count <= index)
        {
            var go = new GameObject("Marker", typeof(RectTransform));
            go.transform.SetParent(markerLayer, false);
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(40f, 40f);
            TMP_Text icon = NewText(rt, "!", 26, questColor);
            icon.fontStyle = FontStyles.Bold;
            icon.outlineWidth = 0.25f; icon.outlineColor = new Color32(0x0E, 0x2A, 0x3A, 0xFF);
            TMP_Text info = NewText(rt, "", 16, questColor);
            info.rectTransform.anchoredPosition = new Vector2(0f, -30f);
            info.rectTransform.sizeDelta = new Vector2(220f, 22f);
            markers.Add(new Marker { rect = rt, icon = icon, info = info });
        }
        markers[index].rect.gameObject.SetActive(true);
        return markers[index];
    }

    static TMP_Text NewText(Transform parent, string value, float size, Color color)
    {
        var go = new GameObject("Text", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.text = value; t.fontSize = size; t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.rectTransform.sizeDelta = new Vector2(60f, 40f);
        return t;
    }
}
