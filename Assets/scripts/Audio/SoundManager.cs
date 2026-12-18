using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Plays the game's sound effects: SoundManager.Play(SfxId.Coins).
/// All sounds are generated in code (SfxSynth). Want a real sound instead? Add a slot below,
/// pick the sound and drag your AudioClip in - nothing else has to change.
/// Also plays the sea in the background and the quest jingles.
/// If a scene has no SoundManager, one is made automatically.
/// </summary>
public class SoundManager : MonoBehaviour
{
    [System.Serializable]
    public class Slot
    {
        public SfxId sound;
        [Tooltip("Leave empty to use the generated sound.")]
        public AudioClip clip;
        [Range(0f, 2f)] public float volume = 1f;
    }

    [Range(0f, 1f)] public float masterVolume = 0.8f;
    [Tooltip("Replace or tune single sounds here.")]
    public List<Slot> slots = new List<Slot>();

    [Header("Background")]
    public bool playSea = true;
    [Range(0f, 1f)] public float seaVolume = 0.22f;

    static SoundManager instance;
    static bool quitting;

    readonly Dictionary<SfxId, AudioClip> clips = new Dictionary<SfxId, AudioClip>();
    readonly Dictionary<SfxId, float> volumes = new Dictionary<SfxId, float>();
    readonly List<AudioSource> pool = new List<AudioSource>();
    AudioSource sea;
    QuestManager questsHeard;

    // default loudness per sound (the generated ones are all normalised)
    static readonly Dictionary<SfxId, float> baseVolume = new Dictionary<SfxId, float>
    {
        { SfxId.Cast, 0.55f }, { SfxId.Splash, 0.6f }, { SfxId.Thud, 0.5f }, { SfxId.Bite, 0.6f }, { SfxId.Hook, 0.7f },
        { SfxId.ReelTick, 0.25f }, { SfxId.Catch, 0.6f }, { SfxId.Escape, 0.5f }, { SfxId.Pickup, 0.45f }, { SfxId.Drop, 0.5f },
        { SfxId.InventoryOpen, 0.35f }, { SfxId.InventoryClose, 0.3f }, { SfxId.Select, 0.3f }, { SfxId.Coins, 0.6f },
        { SfxId.Buy, 0.65f }, { SfxId.Error, 0.4f }, { SfxId.QuestNew, 0.55f }, { SfxId.QuestObjective, 0.5f },
        { SfxId.QuestComplete, 0.65f }, { SfxId.Footstep, 0.3f }, { SfxId.FootstepWood, 0.32f }, { SfxId.Board, 0.55f },
        { SfxId.Leave, 0.5f }, { SfxId.Oar, 0.45f }, { SfxId.EngineLoop, 0.5f }, { SfxId.SeaLoop, 1f }
    };

    public static SoundManager Instance
    {
        get
        {
            if (instance == null && !quitting && Application.isPlaying)
            {
                instance = FindAnyObjectByType<SoundManager>();
                if (instance == null) instance = new GameObject("SoundManager").AddComponent<SoundManager>();
            }
            return instance;
        }
    }

    /// <summary>Plays a sound once (2D, not tied to a position).</summary>
    public static void Play(SfxId id, float volume = 1f, float pitchJitter = 0.04f)
    {
        SoundManager m = Instance;
        if (m != null) m.PlayOnce(id, volume, 1f + Random.Range(-pitchJitter, pitchJitter));
    }

    /// <summary>The clip for a sound: your own if you set one, else the generated one.</summary>
    public AudioClip Clip(SfxId id)
    {
        if (!clips.TryGetValue(id, out AudioClip clip) || clip == null)
        {
            clip = SfxSynth.Make(id);
            clips[id] = clip;
        }
        return clip;
    }

    /// <summary>Volume for a sound (default x your slot setting x master).</summary>
    public float Volume(SfxId id)
    {
        float v = baseVolume.TryGetValue(id, out float b) ? b : 0.5f;
        if (volumes.TryGetValue(id, out float s)) v *= s;
        return v * masterVolume;
    }

    void Awake()
    {
        if (instance != null && instance != this) { Destroy(this); return; }
        instance = this;
        quitting = false;
        foreach (Slot slot in slots)
        {
            if (slot.clip != null) clips[slot.sound] = slot.clip;
            volumes[slot.sound] = slot.volume;
        }
    }

    System.Collections.IEnumerator Start()
    {
        StartSea();
        // make every sound now (one per frame), so the first cast/coin/step doesn't stutter
        foreach (SfxId id in System.Enum.GetValues(typeof(SfxId)))
        {
            Clip(id);
            yield return null;
        }
    }

    void StartSea()
    {
        if (!playSea) return;
        sea = gameObject.AddComponent<AudioSource>();
        sea.clip = Clip(SfxId.SeaLoop);
        sea.loop = true;
        sea.spatialBlend = 0f;
        sea.volume = seaVolume * Volume(SfxId.SeaLoop);
        sea.Play();
    }

    void Update()
    {
        // quest jingles: hook into the QuestManager as soon as there is one
        QuestManager quests = QuestManager.Instance;
        if (quests != questsHeard)
        {
            if (questsHeard != null) Unhook(questsHeard);
            questsHeard = quests;
            if (quests != null)
            {
                quests.QuestStarted += OnQuestStarted;
                quests.ObjectiveCompleted += OnObjectiveCompleted;
                quests.QuestCompleted += OnQuestCompleted;
            }
        }
        if (sea != null) sea.volume = seaVolume * Volume(SfxId.SeaLoop);
    }

    void Unhook(QuestManager quests)
    {
        quests.QuestStarted -= OnQuestStarted;
        quests.ObjectiveCompleted -= OnObjectiveCompleted;
        quests.QuestCompleted -= OnQuestCompleted;
    }

    void OnQuestStarted(QuestProgress q) => Play(SfxId.QuestNew, 1f, 0f);
    void OnObjectiveCompleted(QuestProgress q, int index)
    {
        if (!q.AllObjectivesDone) Play(SfxId.QuestObjective, 1f, 0f);   // the last one gets the big fanfare instead
    }
    void OnQuestCompleted(QuestProgress q) => Play(SfxId.QuestComplete, 1f, 0f);

    void PlayOnce(SfxId id, float volume, float pitch)
    {
        AudioSource source = FreeSource();
        source.pitch = pitch;
        source.PlayOneShot(Clip(id), Volume(id) * volume);
    }

    AudioSource FreeSource()
    {
        foreach (AudioSource s in pool) if (!s.isPlaying) return s;
        if (pool.Count >= 16) return pool[Random.Range(0, pool.Count)];
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        pool.Add(source);
        return source;
    }

    void OnDestroy()
    {
        if (questsHeard != null) Unhook(questsHeard);
        if (instance == this) instance = null;
    }

    void OnApplicationQuit() { quitting = true; }
}
