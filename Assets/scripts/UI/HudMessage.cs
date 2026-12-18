using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Short message in the middle of the screen, e.g. "Inventory full". Fades out by itself.
/// Put this on a Text under the InteractionUI canvas. Anyone can call HudMessage.Show("...").
/// </summary>
[RequireComponent(typeof(Text))]
public class HudMessage : MonoBehaviour
{
    static HudMessage instance;

    public float showTime = 1.6f;
    public float fadeTime = 0.4f;

    Text label;
    float timer;

    void Awake()
    {
        instance = this;
        label = GetComponent<Text>();
        label.enabled = false;
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    /// <summary>Shows a message for a moment. Does nothing if there is no HudMessage in the scene.</summary>
    public static void Show(string message)
    {
        if (instance == null) { Debug.Log(message); return; }
        instance.label.text = message;
        instance.label.enabled = true;
        instance.timer = instance.showTime + instance.fadeTime;
    }

    void Update()
    {
        if (!label.enabled) return;
        timer -= Time.deltaTime;
        Color c = label.color;
        c.a = Mathf.Clamp01(timer / fadeTime);
        label.color = c;
        if (timer <= 0f) label.enabled = false;
    }
}
