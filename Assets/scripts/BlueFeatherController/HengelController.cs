using UnityEngine;
using UnityEngine.Events;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// Fysieke hengel "Hengel-Adam" = Bluetooth-toetsenbord.
/// Een zwaai drukt toets 1..9 in (1 = zachte worp, 9 = harde worp).
/// Zet dit script op een leeg GameObject en koppel onCast in de Inspector aan de worp van de game
/// (in InteractionAlgemeen: FishingCaster.SwingCast).
///
/// Alleen toetsen van het hengel-toetsenbord tellen (naam bevat deviceName), zodat 1/2/3 op je laptop
/// gewoon de hotbar blijven bedienen. Is de hengel niet verbonden, dan werpen toetsen 4-9 van elk
/// toetsenbord (handig om te testen); 1-3 blijven dan van de hotbar.
[DefaultExecutionOrder(-50)]   // vóór Inventory/RodAnimator, zodat die weten dat deze toets een zwaai was
public class HengelController : MonoBehaviour
{
    [System.Serializable] public class IntEvent : UnityEvent<int> { }

    [Tooltip("Krijgt de worpkracht 0-100 mee")]
    public IntEvent onCast;

    [Tooltip("Deel van de naam van het Bluetooth-toetsenbord van de hengel. Leeg = elk toetsenbord.")]
    public string deviceName = "Hengel";

    public int lastCastPower { get; private set; }

    /// <summary>True in het frame waarin de hengel een zwaai gaf. Andere scripts negeren dan hun cijfertoetsen.</summary>
    public static bool CastThisFrame { get { return castFrame == Time.frameCount; } }
    static int castFrame = -1;

    void Update()
    {
        for (int n = 1; n <= 9; n++)
        {
            if (KeyDown(n))
            {
                castFrame = Time.frameCount;
                lastCastPower = Mathf.RoundToInt(n / 9f * 100f);
                Debug.Log("Hengel: CAST kracht " + lastCastPower);
                onCast?.Invoke(lastCastPower);
                break;
            }
        }
    }

    bool KeyDown(int n)
    {
#if ENABLE_INPUT_SYSTEM
        Key[] keys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5,
                       Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9 };
        bool rodFound = false;
        foreach (var device in InputSystem.devices)
        {
            var kb = device as Keyboard;
            if (kb == null || !IsRod(kb)) continue;
            rodFound = true;
            if (kb[keys[n - 1]].wasPressedThisFrame) return true;
        }
        if (rodFound) return false;
        // no rod connected: test with 4-9 on any keyboard (1-3 belong to the hotbar)
        var any = Keyboard.current;
        return n >= 4 && any != null && any[keys[n - 1]].wasPressedThisFrame;
#else
        return n >= 4 && Input.GetKeyDown(KeyCode.Alpha0 + n);
#endif
    }

#if ENABLE_INPUT_SYSTEM
    bool IsRod(Keyboard kb)
    {
        if (string.IsNullOrEmpty(deviceName)) return true;
        string want = deviceName.ToLowerInvariant();
        return (kb.name != null && kb.name.ToLowerInvariant().Contains(want))
            || (kb.displayName != null && kb.displayName.ToLowerInvariant().Contains(want))
            || (kb.description.product != null && kb.description.product.ToLowerInvariant().Contains(want));
    }
#endif
}
