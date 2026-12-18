using UnityEngine;

/// <summary>
/// Fishing sounds. Put this on the camera next to FishingCaster and FishCatcher.
/// It listens to what they are doing: cast whoosh, splash when the bobber lands, reel ticking,
/// the bite "plink", hooking, the catch jingle and "it got away".
/// </summary>
public class FishingSounds : MonoBehaviour
{
    public FishingCaster caster;
    public FishCatcher catcher;
    [Tooltip("Seconds between reel ticks while reeling in.")]
    public float reelTickEvery = 0.07f;

    FishingCaster.State lastCast;
    FishCatcher.State lastCatch;
    float tick;

    void Awake()
    {
        if (caster == null) caster = GetComponent<FishingCaster>();
        if (catcher == null) catcher = GetComponent<FishCatcher>();
    }

    void Update()
    {
        if (caster != null)
        {
            FishingCaster.State now = caster.Current;
            if (now != lastCast)
            {
                if (now == FishingCaster.State.Flying) SoundManager.Play(SfxId.Cast);
                if (now == FishingCaster.State.Landed) SoundManager.Play(caster.OnWater ? SfxId.Splash : SfxId.Thud, caster.OnWater ? 1f : 0.5f, 0.08f);
                lastCast = now;
            }
            if (now == FishingCaster.State.Reeling)
            {
                tick -= Time.deltaTime;
                if (tick <= 0f) { SoundManager.Play(SfxId.ReelTick, 1f, 0.12f); tick = reelTickEvery; }
            }
        }

        if (catcher != null)
        {
            FishCatcher.State now = catcher.Current;
            if (now != lastCatch)
            {
                if (now == FishCatcher.State.Biting) SoundManager.Play(SfxId.Bite, 1f, 0.06f);
                else if (now == FishCatcher.State.Hooked) SoundManager.Play(SfxId.Hook);
                else if (now == FishCatcher.State.Showing) SoundManager.Play(SfxId.Catch, 1f, 0f);
                else if (lastCatch == FishCatcher.State.Biting) SoundManager.Play(SfxId.Escape, 1f, 0f);   // too late
                lastCatch = now;
            }
        }
    }
}
