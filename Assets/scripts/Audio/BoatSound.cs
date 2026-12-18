using UnityEngine;

/// <summary>
/// Boat sounds. Put this on a boat next to Boat.
/// Motor: an engine that runs while you are at the helm and gets louder/higher with speed.
/// Oars: a splash for every stroke while you are moving.
/// Also a wooden knock when you step on or off.
/// </summary>
[RequireComponent(typeof(Boat))]
public class BoatSound : MonoBehaviour
{
    public enum Kind { Oars, Motor }
    public Kind kind = Kind.Motor;

    [Header("Motor")]
    [Range(0f, 1f)] public float idleVolume = 0.25f;
    [Range(0f, 1f)] public float fullVolume = 0.7f;
    public float idlePitch = 0.75f;
    public float fullPitch = 1.45f;

    [Header("Oars")]
    [Tooltip("Seconds between strokes at full speed / at slow speed.")]
    public float fastStroke = 0.9f;
    public float slowStroke = 1.6f;

    Boat boat;
    AudioSource engine;
    bool wasBoarded, wasOnDeck;
    float stroke, level;

    void Awake()
    {
        boat = GetComponent<Boat>();
    }

    void Start()
    {
        if (kind != Kind.Motor || SoundManager.Instance == null) return;
        engine = gameObject.AddComponent<AudioSource>();
        engine.clip = SoundManager.Instance.Clip(SfxId.EngineLoop);
        engine.loop = true;
        engine.playOnAwake = false;
        engine.spatialBlend = 0.6f;   // mostly 2D: you're sitting on it
        engine.volume = 0f;
    }

    void Update()
    {
        // stepping on / off
        if (boat.IsBoarded != wasBoarded) { SoundManager.Play(boat.IsBoarded ? SfxId.Board : SfxId.Leave); wasBoarded = boat.IsBoarded; }
        if (boat.PlayerOnDeck != wasOnDeck) { if (!boat.IsBoarded) SoundManager.Play(SfxId.FootstepWood, 1.5f); wasOnDeck = boat.PlayerOnDeck; }

        float speed01 = boat.maxSpeed > 0f ? Mathf.Clamp01(Mathf.Abs(boat.Speed) / boat.maxSpeed) : 0f;

        if (kind == Kind.Motor && engine != null)
        {
            float target = boat.IsBoarded ? Mathf.Lerp(idleVolume, fullVolume, speed01) : 0f;
            level = Mathf.MoveTowards(level, target, Time.deltaTime * 1.5f);
            engine.volume = level * SoundManager.Instance.Volume(SfxId.EngineLoop);
            engine.pitch = Mathf.Lerp(idlePitch, fullPitch, speed01);
            if (level > 0.001f && !engine.isPlaying) engine.Play();
            if (level <= 0.001f && engine.isPlaying) engine.Stop();
        }
        else if (kind == Kind.Oars)
        {
            if (!boat.IsBoarded || speed01 < 0.08f) { stroke = 0.2f; return; }
            stroke -= Time.deltaTime;
            if (stroke <= 0f)
            {
                SoundManager.Play(SfxId.Oar, Mathf.Lerp(0.6f, 1f, speed01), 0.1f);
                stroke = Mathf.Lerp(slowStroke, fastStroke, speed01);
            }
        }
    }
}
