using UnityEngine;

// In-memory work state, restored at Continue by NewGameBootstrap.
public static class LaborDayProgress
{
    public static bool Woke, Assembled, Briefed, Reported, Ration, Finished;
    public static readonly bool[] Cleared = new bool[4];
    public static int Count => Total(Cleared);
    public static readonly bool[] Tilled = new bool[6], Sown = new bool[6];
    public static bool ResidentHeard, PatrolHeard;
    public static bool WeeksLaterCompleted;
    public static int WeeksLaterPage;
    public static int RationQuestionPage;
    public static int Total(bool[] values) { int n=0; foreach(bool v in values) if(v)n++; return n; }
    public static bool CanReport => Briefed && Count == 4 && Total(Tilled)==6 && Total(Sown)==6 && ResidentHeard && PatrolHeard;
    public static bool TryClear(int index)
    {
        if (!Briefed || index < 0 || index >= Cleared.Length || Cleared[index]) return false;
        Cleared[index] = true;
        StoryProgress.Save();
        return true;
    }
    public static bool TryReport()
    {
        if (!CanReport || Reported) return false;
        Reported = true;
        StoryProgress.Save();
        return true;
    }
    public static bool TryTakeRation()
    {
        if (!Reported || Ration) return false;
        Ration = true;
        StoryProgress.Save();
        return true;
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Reset()
    {
        Woke = Assembled = Briefed = Reported = Ration = Finished = false;
        ResidentHeard=PatrolHeard=false;
        WeeksLaterCompleted=false;WeeksLaterPage=0;RationQuestionPage=0;
        System.Array.Clear(Cleared,0,Cleared.Length);
        System.Array.Clear(Tilled,0,Tilled.Length);
        System.Array.Clear(Sown,0,Sown.Length);
    }
}
