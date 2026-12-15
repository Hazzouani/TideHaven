using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Zet dit op LoadingCanvas, naast FakeLoadingScreen.
public class LoadingDecor : MonoBehaviour
{
    public string gameName = "TIDEHAVEN";
    public Sprite backgroundImage; // optioneel: eigen plaatje
    public string[] tips =
    {
        "Tip: neem de tijd om de haven te verkennen.",
        "Tip: kijk goed om je heen, ook achter de golven.",
        "Tip: even pauze? De zee wacht wel op je."
    };

    FakeLoadingScreen loader;
    TMP_Text tipText;
    Sprite circle;
    readonly RectTransform[] bubbles = new RectTransform[35];
    readonly float[] speeds = new float[35];
    readonly RectTransform[] waves = new RectTransform[3 * 48];

    void Start()
    {
        loader = GetComponent<FakeLoadingScreen>();
        RectTransform bg = (RectTransform)loader.title.transform.parent;
        circle = MakeCircle();

        Image bgImage = bg.GetComponent<Image>();
        bgImage.color = Color.white;
        bgImage.sprite = backgroundImage != null ? backgroundImage : MakeGradient();

        int layer = 0;

        // Maan met gloed
        for (int i = 3; i >= 0; i--)
        {
            float size = 150 + i * 60;
            Dot(bg, layer++, new Vector2(650, 310), size, new Color(1f, 0.95f, 0.8f, i == 0 ? 1f : 0.06f));
        }

        // Bubbels
        for (int i = 0; i < bubbles.Length; i++)
        {
            Vector2 pos = new Vector2(Random.Range(-960f, 960f), Random.Range(-540f, 540f));
            bubbles[i] = Dot(bg, layer++, pos, Random.Range(5f, 18f), new Color(0.7f, 0.9f, 1f, Random.Range(0.1f, 0.4f)));
            speeds[i] = Random.Range(20f, 70f);
        }

        // Golven
        Color[] waveColors =
        {
            new Color(0.08f, 0.35f, 0.50f, 0.6f),
            new Color(0.05f, 0.25f, 0.40f, 0.8f),
            new Color(0.02f, 0.14f, 0.26f, 1f)
        };
        for (int i = 0; i < waves.Length; i++)
        {
            int row = i / 48;
            Vector2 pos = new Vector2(-1175 + (i % 48) * 50, -600 - row * 45);
            waves[i] = Dot(bg, layer++, pos, 220, waveColors[row]);
        }

        TMP_Text name = Label(bg, gameName, 130, new Vector2(0, 280), new Color(0.75f, 0.95f, 1f));
        name.fontStyle = FontStyles.Bold;
        name.characterSpacing = 12;

        tipText = Label(bg, "", 30, new Vector2(0, -330), Color.white);

        loader.loadingBar.fillRect.GetComponent<Image>().color = new Color(0.2f, 0.85f, 0.9f);
        ((RectTransform)loader.loadingBar.transform).sizeDelta = new Vector2(1000, 24);
    }

    void Update()
    {
        for (int i = 0; i < bubbles.Length; i++)
        {
            Vector2 p = bubbles[i].anchoredPosition;
            p.y += speeds[i] * Time.deltaTime;
            if (p.y > 560) p.y = -560;
            bubbles[i].anchoredPosition = p;
        }

        for (int i = 0; i < waves.Length; i++)
        {
            int row = i / 48;
            Vector2 p = waves[i].anchoredPosition;
            p.y = -500 - row * 45 + Mathf.Sin(Time.time * (1.5f + row * 0.4f) + (i % 48) * 0.45f) * 22;
            waves[i].anchoredPosition = p;
        }

        if (tips.Length > 0)
            tipText.text = tips[(int)(Time.timeSinceLevelLoad / 2f) % tips.Length];

        // Knop pulseert
        float s = 1f + Mathf.Sin(Time.time * 3f) * 0.04f;
        loader.startButton.transform.localScale = new Vector3(s, s, 1f);
    }

    RectTransform Dot(Transform parent, int index, Vector2 pos, float size, Color color)
    {
        GameObject go = new GameObject("Decor", typeof(RectTransform), typeof(Image));
        RectTransform rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.SetSiblingIndex(index);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(size, size);
        Image img = go.GetComponent<Image>();
        img.sprite = circle;
        img.color = color;
        img.raycastTarget = false;
        return rt;
    }

    TMP_Text Label(Transform parent, string text, float size, Vector2 pos, Color color)
    {
        GameObject go = new GameObject("Label", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        t.rectTransform.anchoredPosition = pos;
        t.rectTransform.sizeDelta = new Vector2(1400, 180);
        return t;
    }

    Sprite MakeGradient()
    {
        Texture2D tex = new Texture2D(1, 256);
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < 256; y++)
            tex.SetPixel(0, y, Color.Lerp(new Color(0.07f, 0.30f, 0.42f), new Color(0.02f, 0.03f, 0.12f), y / 255f));
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 1, 256), new Vector2(0.5f, 0.5f));
    }

    Sprite MakeCircle()
    {
        Texture2D tex = new Texture2D(128, 128);
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int x = 0; x < 128; x++)
            for (int y = 0; y < 128; y++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(63.5f, 63.5f));
                tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(63f - d)));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 128, 128), new Vector2(0.5f, 0.5f));
    }
}
