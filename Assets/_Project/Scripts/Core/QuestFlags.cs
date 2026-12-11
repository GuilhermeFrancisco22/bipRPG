using UnityEngine;

public static class QuestFlags
{
    public static bool HasCombat;
    public static bool HasLightPulse;
    public static bool BossDefeated;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        ResetForNewRun();
    }

    public static void ResetForNewRun()
    {
        HasCombat = false;
        HasLightPulse = false;
        BossDefeated = false;
    }
}
