using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>What you caught. Sent with FishCatcher.FishCaught.</summary>
public class FishCatch
{
    public FishSpecies Species;
    public FishRarity Rarity;
    public float WeightKg;
    public int RodTier;
}

/// <summary>
/// Makes fish bite while the bobber floats on water.
/// Flow: wait a random time -> the bobber dips and a "!" appears -> left click in time to hook it ->
/// the line reels in -> you hold the fish up for a moment. Too late and the fish gets away.
/// Put this on the camera next to FishingCaster.
///
/// Inventory hook (for whoever builds the inventory):
///     void OnEnable()  { FishCatcher.FishCaught += Add; }
///     void OnDisable() { FishCatcher.FishCaught -= Add; }
///     void Add(FishCatch c) { ... c.Species.displayName, c.Rarity, c.WeightKg ... }
/// </summary>
public class FishCatcher : MonoBehaviour
{
    /// <summary>Fired once for every fish you land.</summary>
    public static event Action<FishCatch> FishCaught;

    public enum State { Idle, Waiting, Biting, Hooked, Showing }

    [Header("References")]
    public FishingCaster caster;
    public PlayerHand hand;
    public FishDatabase database;
    [Tooltip("Big \"!\" shown on a bite.")]
    public Text biteIcon;
    [Tooltip("Text that shows what you caught (or that it got away).")]
    public Text catchLabel;

    [Header("Bites")]
    public float minWait = 3f;
    public float maxWait = 8f;
    [Tooltip("Seconds you have to click for a Common fish...")]
    public float commonWindow = 1.2f;
    [Tooltip("...and for an Ultra Mythic (rarities in between are in between).")]
    public float ultraMythicWindow = 0.55f;
    [Tooltip("How far the bobber is pulled under on a bite (m).")]
    public float dipDepth = 0.12f;
    [Tooltip("How far the rod tip is pulled down on a bite (degrees).")]
    public float pullAngle = 12f;

    [Header("Showing the catch")]
    public float showTime = 3.5f;
    public float showDistance = 1.5f;
    [Tooltip("Length the fish is shown at in front of you (m).")]
    public float showLength = 0.9f;
    public float ultraMythicShowLength = 1.5f;
    public string escapedText = "It got away...";
    public string inventoryFullText = "Inventory full - it swam away";

    public State Current { get; private set; } = State.Idle;

    FishSpecies biting;
    float timer;
    float window;
    float biteStart;
    GameObject shown;
    float labelHideAt;
    FishCatch lastCatch;

    void Awake()
    {
        if (caster == null) caster = GetComponent<FishingCaster>();
        if (hand == null) hand = GetComponent<PlayerHand>();
        if (biteIcon != null) biteIcon.gameObject.SetActive(false);
        if (catchLabel != null) catchLabel.gameObject.SetActive(false);
    }

    void OnEnable()  { if (caster != null) caster.clickOverride = OnClick; }
    void OnDisable()
    {
        if (caster != null && caster.clickOverride == (Func<bool>)OnClick) caster.clickOverride = null;
        ClearBite();
        if (Current != State.Showing) Current = State.Idle;
    }

    void Update()
    {
        if (caster == null) return;
        float dt = Time.deltaTime;

        switch (Current)
        {
            case State.Idle:
                if (caster.OnWater) StartWaiting();
                break;

            case State.Waiting:
                if (!caster.OnWater) { Current = State.Idle; break; }       // reeled in / rod put away
                timer -= dt;
                if (timer <= 0f) StartBite();
                break;

            case State.Biting:
                if (!caster.OnWater) { ClearBite(); Current = State.Idle; break; }
                float t = Time.time - biteStart;
                // tugging: dips and pulls in short jerks
                float tug = 0.6f + 0.4f * Mathf.Abs(Mathf.Sin(t * 18f));
                caster.bobberDip = dipDepth * tug;
                caster.rodPull = pullAngle * tug;
                if (biteIcon != null) biteIcon.transform.localScale = Vector3.one * (1f + 0.15f * Mathf.Sin(t * 20f));
                if (t > window) Escape();
                break;

            case State.Hooked:
                caster.rodPull = Mathf.Lerp(caster.rodPull, pullAngle * 0.5f, 5f * dt);
                if (caster.Current == FishingCaster.State.Idle) ShowCatch();   // line is in
                break;

            case State.Showing:
                if (shown != null) shown.transform.Rotate(0f, 25f * dt, 0f, Space.Self);
                timer -= dt;
                if (timer <= 0f) EndShow();
                break;
        }

        // shimmer the label for Ultra Mythics, hide timed messages
        if (catchLabel != null && catchLabel.gameObject.activeSelf)
        {
            if (Current == State.Showing && lastCatch != null && lastCatch.Rarity == FishRarity.UltraMythic)
                catchLabel.color = Color.HSVToRGB(Mathf.Repeat(Time.time * 0.25f, 1f), 0.35f, 1f);
            if (Current != State.Showing && Time.time > labelHideAt) catchLabel.gameObject.SetActive(false);
        }
    }

    void StartWaiting()
    {
        Current = State.Waiting;
        timer = UnityEngine.Random.Range(minWait, maxWait);
    }

    void StartBite()
    {
        var rod = HeldRod();
        int tier = rod != null ? rod.tier : 1;
        biting = database != null ? database.Pick(tier, rod != null && rod.onlyOwnRarity) : null;
        if (biting == null) { StartWaiting(); return; }

        float k = ((int)biting.rarity - 1) / 6f;
        window = Mathf.Lerp(commonWindow, ultraMythicWindow, k);
        biteStart = Time.time;
        Current = State.Biting;
        if (biteIcon != null) { biteIcon.gameObject.SetActive(true); biteIcon.color = FishRarityInfo.Color(biting.rarity); }
    }

    // FishingCaster asks us first when you click while the line is out.
    bool OnClick()
    {
        if (Current == State.Biting)
        {
            ClearBite(keepPull: true);
            Current = State.Hooked;
            caster.StartReel();
            return true;                 // we used the click
        }
        if (Current == State.Waiting) Current = State.Idle;   // normal reel in
        return false;
    }

    void Escape()
    {
        ClearBite();
        biting = null;
        ShowMessage(escapedText, Color.white, 1.8f);
        StartWaiting();                  // another fish may come
    }

    void ClearBite(bool keepPull = false)
    {
        if (caster != null)
        {
            caster.bobberDip = 0f;
            if (!keepPull) caster.rodPull = 0f;
        }
        if (biteIcon != null) biteIcon.gameObject.SetActive(false);
    }

    void ShowCatch()
    {
        caster.rodPull = 0f;
        var species = biting;
        biting = null;
        if (species == null) { Current = State.Idle; return; }

        float weight = Mathf.Round(UnityEngine.Random.Range(species.minWeightKg, species.maxWeightKg) * 100f) / 100f;
        lastCatch = new FishCatch { Species = species, Rarity = species.rarity, WeightKg = weight, RodTier = RodTier() };

        // hold it up in front of the camera
        if (shown != null) Destroy(shown);
        if (species.model != null)
        {
            shown = Instantiate(species.model, transform);
            foreach (var c in shown.GetComponentsInChildren<Collider>()) Destroy(c);
            foreach (var tr in shown.GetComponentsInChildren<Transform>()) tr.gameObject.layer = 2;
            foreach (var r in shown.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            shown.transform.localRotation = Quaternion.identity;
            shown.transform.localPosition = Vector3.zero;
            shown.transform.localScale = Vector3.one;
            Bounds b = new Bounds(); bool first = true;
            foreach (var r in shown.GetComponentsInChildren<Renderer>())
            {
                if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds);
            }
            float len = Mathf.Max(b.size.x, b.size.y, b.size.z);
            float want = species.rarity == FishRarity.UltraMythic ? ultraMythicShowLength : showLength;
            if (len > 0.0001f) shown.transform.localScale = Vector3.one * (want / len);
            // centre it in front of you, side view (the fish face +X = to the right)
            Vector3 centreLocal = transform.InverseTransformPoint(CentreOf(shown));
            shown.transform.localPosition = new Vector3(0f, -0.05f, showDistance) - centreLocal;
        }

        string hex = ColorUtility.ToHtmlStringRGB(FishRarityInfo.Color(species.rarity));
        ShowMessage(species.displayName + "\n<size=28><color=#" + hex + ">" + FishRarityInfo.DisplayName(species.rarity)
                    + "</color>  ·  " + weight.ToString("0.##") + " kg</size>", Color.white, showTime);

        Current = State.Showing;
        timer = showTime;
        if (FishCaught != null) FishCaught(lastCatch);
        QuestEvents.ReportFishCaught(species.displayName);
        if (!AddToInventory(lastCatch) && catchLabel != null)
            catchLabel.text += "\n<size=24><color=#FF8A8A>" + inventoryFullText + "</color></size>";
    }

    /// <summary>Puts the fish in the inventory (if there is one). False if it's full.</summary>
    bool AddToInventory(FishCatch c)
    {
        if (Inventory.instance == null || c.Species.model == null) return true;   // no inventory in this scene: nothing to do
        var item = FishItem.Create(c, transform.position + transform.forward * 0.8f);
        if (Inventory.instance.AddItem(item, false)) return true;   // FishCatcher shows its own "swam away" text
        Destroy(item.gameObject);
        return false;
    }

    void EndShow()
    {
        if (shown != null) Destroy(shown);
        shown = null;
        if (catchLabel != null) catchLabel.gameObject.SetActive(false);
        Current = State.Idle;
    }

    void ShowMessage(string text, Color color, float seconds)
    {
        if (catchLabel == null) return;
        catchLabel.text = text;
        catchLabel.color = color;
        catchLabel.gameObject.SetActive(true);
        labelHideAt = Time.time + seconds;
    }

    FishingRod HeldRod()
    {
        return hand != null && hand.Held != null ? hand.Held.GetComponent<FishingRod>() : null;
    }

    int RodTier()
    {
        var rod = HeldRod();
        return rod != null ? rod.tier : 1;
    }

    static Vector3 CentreOf(GameObject go)
    {
        Bounds b = new Bounds(go.transform.position, Vector3.zero); bool first = true;
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds);
        }
        return b.center;
    }
}
