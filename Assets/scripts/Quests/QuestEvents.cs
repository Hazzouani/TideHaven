using System;

/// <summary>
/// Het "meldpunt" voor gebeurtenissen in de game.
/// Andere scripts roepen hier alleen Report...() aan; ze hoeven de QuestManager of de UI niet te kennen.
/// Voorbeeld: QuestEvents.ReportFishCaught("makreel");
/// </summary>
public static class QuestEvents
{
    /// <summary>De speler heeft met een NPC gepraat. Geeft het npcId door.</summary>
    public static event Action<string> NpcTalkedTo;

    /// <summary>De speler heeft een vis gevangen. Geeft het fishId door.</summary>
    public static event Action<string> FishCaught;

    public static void ReportNpcTalkedTo(string npcId)
    {
        NpcTalkedTo?.Invoke(npcId);
    }

    public static void ReportFishCaught(string fishId)
    {
        FishCaught?.Invoke(fishId);
    }
}
