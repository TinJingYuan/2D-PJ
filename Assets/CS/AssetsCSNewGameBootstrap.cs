using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class NewGameBootstrap
{
    public const string FirstScene = "學校";
    public const string MenuScene = "GameStart";

    [Serializable]
    private sealed class Checkpoint
    {
        public string scene, door, broadcast;
        public string[] wood;
        public int home, labor, clearing, tilling, sowing, weeksPage, rationPage;
    }

    private static Checkpoint current;

#if UNITY_EDITOR
    public const string Stage4DebugSessionKey = "RedDust.Stage4Debug.Active";
    public const string TruthDebugModeKey = "RedDust.TruthDebug.Mode";
    public static bool IsStage4DebugSession => UnityEditor.SessionState.GetBool(Stage4DebugSessionKey, false);

    private static void InitializeStage4Debug()
    {
        GameFlag.Set(ParentsMissingController.Started);
        GameFlag.Set(ParentsMissingController.Completed);
        GameFlag.Set(ParentsMissingController.EntranceChecked);
        GameFlag.Set(OfficeInfiltrationController.Started);

        int truthMode = UnityEditor.SessionState.GetInt(TruthDebugModeKey, 0);
        if (truthMode != 0)
        {
            GameFlag.Set(OfficeInfiltrationController.RegisterRead);
            GameFlag.Set(OfficeInfiltrationController.TransferRead);
            if (truthMode == 1 || truthMode == 3) GameFlag.Set(OfficeInfiltrationController.Completed);
            else GameFlag.Set(OfficeInfiltrationController.Returned);
            if (truthMode == 3)
            {
                GameFlag.Set(TruthInvestigationController.Confirmed);
                GameFlag.Set(TruthInvestigationController.DoorChecked);
                GameFlag.Set(TruthInvestigationController.NoticeChecked);
                GameFlag.Set(TruthInvestigationController.Completed);
            }
        }

        NewHomeProgress.Initialized = true;
        NewHomeProgress.Arrived = true;
        NewHomeProgress.Delivered = true;
        NewHomeProgress.Built = true;
    }
#endif

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        current = null;
        GameBroadcast.ClearPending();
        SceneDoorTrigger.PendingArrivalDoor = null;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Application.quitting -= StoryProgress.Save;
        Application.quitting += StoryProgress.Save;
#if UNITY_EDITOR
        if (IsStage4DebugSession) InitializeStage4Debug();
#endif
    }

    public static bool CanContinue => ReadCheckpoint() != null;
    public static bool HasSavedProgress => CanContinue || StoryProgress.HasStoredProgress;

    public static void Continue()
    {
        var checkpoint = ReadCheckpoint();
        if (checkpoint == null) return;
        MigrateFood();
        Restore(checkpoint);
        SceneManager.LoadScene(checkpoint.scene);
    }

    public static void StartNewGame()
    {
        current = null;
        StoryProgress.ClearForNewGame();
        NewHomeProgress.Reset();
        LaborDayProgress.Reset();
        GameBroadcast.ClearPending();
        SceneDoorTrigger.PendingArrivalDoor = null;
        SceneManager.LoadScene(FirstScene);
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == MenuScene || mode != LoadSceneMode.Single || scene.buildIndex < 0) return;
        string door = SceneDoorTrigger.PendingArrivalDoor;
        string broadcast = GameBroadcast.Pending;
        SceneDoorTrigger.ResolvePendingArrival();
        if (scene.name == "Street_Day1" && string.IsNullOrEmpty(broadcast) &&
            GameFlag.Has("DIALOGUE_PLAYED_HOME_FATHER_DAY1"))
        {
            broadcast = "SHOW_MARKET_DOOR";
            GameBroadcast.SetPending(broadcast);
        }
        if (StoryProgress.IsTestSession) return;
        current = new Checkpoint { scene = scene.name, door = door, broadcast = broadcast };
        StoryProgress.Save();
    }

    internal static void SaveCheckpoint()
    {
        if (current == null || current.scene != SceneManager.GetActiveScene().name) return;
        current.wood = new string[NewHomeProgress.Wood.Count];
        NewHomeProgress.Wood.CopyTo(current.wood);
        current.home = Mask(NewHomeProgress.Initialized, NewHomeProgress.Arrived, NewHomeProgress.Delivered,
            NewHomeProgress.Built, NewHomeProgress.Mother, NewHomeProgress.Father, NewHomeProgress.Ended, NewHomeProgress.Returning);
        current.labor = Mask(LaborDayProgress.Woke, LaborDayProgress.Assembled, LaborDayProgress.Briefed,
            LaborDayProgress.Reported, LaborDayProgress.Ration, LaborDayProgress.Finished,
            LaborDayProgress.ResidentHeard, LaborDayProgress.PatrolHeard, LaborDayProgress.WeeksLaterCompleted);
        current.clearing = Mask(LaborDayProgress.Cleared);
        current.tilling = Mask(LaborDayProgress.Tilled);
        current.sowing = Mask(LaborDayProgress.Sown);
        current.weeksPage = LaborDayProgress.WeeksLaterPage;
        current.rationPage = LaborDayProgress.RationQuestionPage;
        StoryProgress.WriteCheckpoint(JsonUtility.ToJson(current));
    }

    private static Checkpoint ReadCheckpoint()
    {
        string data = StoryProgress.ReadCheckpoint();
        if (!string.IsNullOrEmpty(data))
        {
            try
            {
                var saved = JsonUtility.FromJson<Checkpoint>(data);
                if (saved != null && !string.IsNullOrEmpty(saved.scene) && saved.scene != MenuScene &&
                    Application.CanStreamedLevelBeLoaded(saved.scene))
                    return saved;
            }
            catch (ArgumentException)
            {
                Debug.LogWarning("無法讀取進度檢查點。");
            }
        }
        return StoryProgress.CanReadLegacy ? FindLegacyCheckpoint() : null;
    }

    private static Checkpoint FindLegacyCheckpoint()
    {
        if (GameFlag.Has(WarehouseRevoltController.Ended))
            return new Checkpoint { scene = "ManagementOfficeInterior", home = 15 };
        if (GameFlag.Has(WarehouseRevoltController.Unlocked) &&
            (!GameFlag.Has(WarehouseRevoltController.GrainSeen) || !GameFlag.Has(WarehouseRevoltController.PapersRead)))
            return new Checkpoint { scene = WarehouseRevoltController.StorageScene, home = 15 };
        if (GameFlag.Has(TruthInvestigationController.Confirmed))
            return new Checkpoint { scene = TruthInvestigationController.WarehouseScene, home = 15 };
        if (GameFlag.Has(TruthInvestigationController.GuideStarted) || GameFlag.Has(TruthInvestigationController.PorterClue))
            return new Checkpoint { scene = TruthInvestigationController.ForestScene, home = 15 };
        if (GameFlag.Has(OfficeInfiltrationController.Entered) && !GameFlag.Has(OfficeInfiltrationController.Returned))
            return new Checkpoint { scene = "ManagementOfficeInterior", home = 15 };
        if (GameFlag.Has(ParentsMissingController.Started))
            return new Checkpoint { scene = "New Home", home = 15 };
        if (GameFlag.Has(LaborDayController.RationQuestionCompletedFlag))
            return new Checkpoint { scene = "New Home Morning", home = 15, labor = (1 << 5) | (1 << 8) };
        if (GameFlag.Has("STREET_DAY2_GUIDANCE_SEEN"))
            return new Checkpoint { scene = "Street_Day2", door = "Door_HomeD2" };
        if (GameFlag.Has("HOME_DAY2_GUIDANCE_SEEN"))
            return new Checkpoint { scene = "Home_Day2" };
        if (StoryProgress.GetInt("Quest_Complete_BuyFoodQuest") == 1 || StoryProgress.GetInt("Quest_Progress_BuyFoodQuest") >= 3)
            return new Checkpoint { scene = "Home_Day1", door = "Door_outside" };
        if (StoryProgress.GetInt("Quest_Progress_BuyFoodQuest") > 0 || GameFlag.Has("SHOW_MARKET_DOOR_DAY1") ||
            GameFlag.Has("DIALOGUE_PLAYED_MARKET_FISHBALL_DAY1") || GameFlag.Has("DIALOGUE_PLAYED_MARKET_VEGETABLE_DAY1") ||
            GameFlag.Has("DIALOGUE_PLAYED_MARKET_MEAT_DAY1"))
            return new Checkpoint { scene = "市場", door = "Door_outmarket", broadcast = "SHOW_MARKET_DOOR" };
        if (GameFlag.Has("DIALOGUE_PLAYED_HOME_FATHER_DAY1") || GameFlag.Has("HOME_DIALOGUE_DAY1_TRIGGER"))
            return new Checkpoint { scene = "Home_Day1", door = "Door_outside", broadcast = "ENTER_HOME" };
        if (StoryProgress.GetInt("Quest_Progress_SchoolPickupQuest") > 0)
            return new Checkpoint { scene = FirstScene };
        return null;
    }

    private static void MigrateFood()
    {
        // Older builds saved a count, but no individual pickups. Prefer vendors already visited.
        string[] items = { "market_fishball_01", "market_vegetable_01", "market_meat_01" };
        string[] vendors = { "MARKET_FISHBALL_DAY1", "MARKET_VEGETABLE_DAY1", "MARKET_MEAT_DAY1" };
        int count = 0;
        foreach (string item in items)
            count += StoryProgress.GetInt("PickupItem_Picked_" + item);
        int remaining = Mathf.Clamp(StoryProgress.GetInt("Quest_Progress_BuyFoodQuest") - count, 0, items.Length);
        for (int pass = 0; pass < 2 && remaining > 0; pass++)
        {
            for (int i = 0; i < items.Length && remaining > 0; i++)
            {
                string key = "PickupItem_Picked_" + items[i];
                if (StoryProgress.GetInt(key) == 1 || (pass == 0 && !GameFlag.Has("DIALOGUE_PLAYED_" + vendors[i]))) continue;
                StoryProgress.SetInt(key, 1);
                remaining--;
            }
        }
        if (StoryProgress.GetInt("Quest_Progress_SchoolPickupQuest") >= 1)
            StoryProgress.SetInt("PickupItem_Picked_school_bag", 1);
    }

    private static void Restore(Checkpoint saved)
    {
        NewHomeProgress.Reset();
        LaborDayProgress.Reset();
        if (saved.wood != null) NewHomeProgress.Wood.UnionWith(saved.wood);
        NewHomeProgress.Initialized = Bit(saved.home, 0);
        NewHomeProgress.Arrived = Bit(saved.home, 1);
        NewHomeProgress.Delivered = Bit(saved.home, 2);
        NewHomeProgress.Built = Bit(saved.home, 3);
        NewHomeProgress.Mother = Bit(saved.home, 4);
        NewHomeProgress.Father = Bit(saved.home, 5);
        NewHomeProgress.Ended = Bit(saved.home, 6);
        NewHomeProgress.Returning = Bit(saved.home, 7);
        LaborDayProgress.Woke = Bit(saved.labor, 0);
        LaborDayProgress.Assembled = Bit(saved.labor, 1);
        LaborDayProgress.Briefed = Bit(saved.labor, 2);
        LaborDayProgress.Reported = Bit(saved.labor, 3);
        LaborDayProgress.Ration = Bit(saved.labor, 4);
        LaborDayProgress.Finished = Bit(saved.labor, 5);
        LaborDayProgress.ResidentHeard = Bit(saved.labor, 6);
        LaborDayProgress.PatrolHeard = Bit(saved.labor, 7);
        LaborDayProgress.WeeksLaterCompleted = Bit(saved.labor, 8);
        RestoreBits(LaborDayProgress.Cleared, saved.clearing);
        RestoreBits(LaborDayProgress.Tilled, saved.tilling);
        RestoreBits(LaborDayProgress.Sown, saved.sowing);
        LaborDayProgress.WeeksLaterPage = saved.weeksPage;
        LaborDayProgress.RationQuestionPage = saved.rationPage;
        SceneDoorTrigger.PendingArrivalDoor = saved.door;
        GameBroadcast.ClearPending();
        GameBroadcast.SetPending(saved.broadcast);
    }

    private static int Mask(params bool[] values)
    {
        int mask = 0;
        for (int i = 0; i < values.Length; i++)
            if (values[i]) mask |= 1 << i;
        return mask;
    }

    private static bool Bit(int mask, int i) => (mask & (1 << i)) != 0;
    private static void RestoreBits(bool[] values, int mask)
    {
        for (int i = 0; i < values.Length; i++) values[i] = Bit(mask, i);
    }
}
