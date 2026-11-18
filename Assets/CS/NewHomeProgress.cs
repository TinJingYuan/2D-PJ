using System.Collections.Generic;
using UnityEngine;

// Shared in memory across scenes and restored at Continue by NewGameBootstrap.
public static class NewHomeProgress
{
    public static readonly HashSet<string> Wood = new HashSet<string>();
    public static bool Initialized, Arrived, Delivered, Built, Mother, Father, Ended, Returning;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Reset()
    {
        Wood.Clear();
        Initialized = Arrived = Delivered = Built = Mother = Father = Ended = Returning = false;
    }
}
