using UnityEngine;

/// <summary>
/// Meldt aan het quest-systeem dat deze vis gevangen is.
/// Roep ReportCatch() aan op het moment dat de vis echt gevangen wordt (bijv. vanuit je hengel-script).
/// Om te testen zonder hengel: zet Test Key op bijv. F.
/// </summary>
public class FishCatchReporter : MonoBehaviour
{
    [Tooltip("Soort vis, bijv. \"makreel\". Doelen met een leeg Target Id tellen elke vis.")]
    public string fishId = "vis";

    [Tooltip("Speel ook de 'aan de hengel'-animatie als er een FishFlop op dit object zit.")]
    public bool playRodAnimation = true;

    [Tooltip("Alleen om te testen: met deze toets doe je alsof je een vis vangt. Zet op None in de echte game.")]
    public KeyCode testKey = KeyCode.None;

    void Update()
    {
        if (testKey != KeyCode.None && Input.GetKeyDown(testKey)) ReportCatch();
    }

    public void ReportCatch()
    {
        if (playRodAnimation && TryGetComponent(out FishFlop flop)) flop.OnRod();
        QuestEvents.ReportFishCaught(fishId);
    }
}
