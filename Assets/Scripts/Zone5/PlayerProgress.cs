using System;

// Penyimpanan progres sederhana yang bertahan antar-scene (static).
// Echo Fragments = alat tukar untuk upgrade (sesuai GDD).
public static class PlayerProgress
{
    public const string ZoneUnlockedKey = "EchoBreaker_ZoneUnlocked";

    public static int EchoFragments { get; private set; }
    public static event Action<int> OnFragmentsChanged;

    public static void AddFragments(int amount)
    {
        if (amount <= 0) return;

        EchoFragments += amount;

        if (OnFragmentsChanged != null)
        {
            OnFragmentsChanged(EchoFragments);
        }
    }
}
