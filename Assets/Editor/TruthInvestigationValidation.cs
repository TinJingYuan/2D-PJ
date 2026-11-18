using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using Story = TruthInvestigationController;

[InitializeOnLoad]
public static class TruthInvestigationValidation
{
    private const string Armed = "RedDust.TruthValidation.Armed";
    private static readonly Stack<IEnumerator> Steps = new Stack<IEnumerator>();
    private static Keyboard keyboard;
    private static double deadline;
    private static string step, runtimeError;

    static TruthInvestigationValidation()
    {
        EditorApplication.update += Tick;
        EditorApplication.playModeStateChanged += state =>
        {
            if (state != PlayModeStateChange.EnteredEditMode) return;
            SessionState.EraseBool(Armed);
            Steps.Clear();
            keyboard = null;
            Application.logMessageReceived -= OnLog;
        };
    }

    [MenuItem("Tools/RedDust/Story/Validate Stage 5 (Play Mode)")]
    private static void Start()
    {
        if (!OfficeInfiltrationSetup.PrepareDebugStart(TruthInvestigationSetup.Settlement, 2)) return;
        SessionState.SetBool(Armed, true);
        EditorApplication.isPlaying = true;
    }

    private static void Tick()
    {
        if (!EditorApplication.isPlaying || EditorApplication.isPaused) return;
        if (SessionState.GetBool(Armed, false))
        {
            SessionState.EraseBool(Armed);
            if (!NewGameBootstrap.IsStage4DebugSession)
            {
                Debug.LogError("[Stage 5 test] Missing isolated debug session.");
                EditorApplication.isPlaying = false;
                return;
            }
            runtimeError = null;
            Application.logMessageReceived += OnLog;
            keyboard = InputSystem.AddDevice<Keyboard>();
            deadline = EditorApplication.timeSinceStartup + 100;
            Steps.Push(Run());
        }
        if (Steps.Count == 0) return;
        try
        {
            Require(runtimeError == null, runtimeError);
            Require(EditorApplication.timeSinceStartup < deadline, "Timeout");
            while (Steps.Count > 0)
            {
                var next = Steps.Peek();
                if (!next.MoveNext())
                {
                    Steps.Pop();
                    continue;
                }
                if (next.Current is IEnumerator nested)
                {
                    Steps.Push(nested);
                    continue;
                }
                return;
            }
            Stop("[Stage 5 test] PASS: Stage 4 handoff, F dialogue, guide run/wait/resume, soil investigation, return/re-entry and ending.", false);
        }
        catch (Exception ex)
        {
            Stop("[Stage 5 test] FAIL at " + step + ": " + ex.Message, true);
        }
    }

    private static void OnLog(string condition, string trace, LogType type)
    {
        if (trace.Contains("UnityEditor.Search.SearchDatabase")) return;

        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            runtimeError = condition;
    }

    private static void Stop(string message, bool failed)
    {
        Steps.Clear();
        Application.logMessageReceived -= OnLog;
        if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
        keyboard = null;
        if (failed) Debug.LogError(message);
        else Debug.Log(message);
        EditorApplication.isPlaying = false;
    }

    private static IEnumerator Run()
    {
        step = "Stage 4 handoff";
        var stage = Current();
        Require(stage != null && stage.office != null, "Missing settlement/office");
        yield return WaitForControl(stage);
        Require(!GameFlag.Has(OfficeInfiltrationController.Completed) && !stage.world.activeInHierarchy, "Stage 5 started early");
        Place(stage.home, stage.office.safeZone.position);
        yield return DriveUntil(stage, () => stage.world.activeInHierarchy && stage.home.openingFinished);
        Require(GameFlag.Has(OfficeInfiltrationController.Completed) && !stage.office.stageWorld.activeInHierarchy &&
            stage.office.legacyPeople.All(person => !person.activeInHierarchy), "Stage 4 visuals remained active");
        yield return WaitForControl(stage);
        CheckArrival(stage);
        Debug.Log("[Stage 5 test] OK: Stage 4 handoff and NPC cleanup");

        step = "Porter and forest gate";
        Require(!Point(stage, Story.Action.ForestPath).CanInteract, "Forest unlocked early");
        yield return Use(stage, Story.Action.Porter);
        yield return DriveUntil(stage, () => stage.home.openingFinished);
        Require(GameFlag.Has(Story.PorterClue) && stage.objective.text.Contains("前往林邊荒地"), "Porter clue or quest missing");
        yield return Use(stage, Story.Action.ForestPath);
        yield return Until(() => SceneManager.GetActiveScene().name == Story.ForestScene);
        stage = Current();
        yield return WaitForControl(stage);
        CheckArrival(stage);
        Debug.Log("[Stage 5 test] OK: porter, F interaction and forest load");

        step = "Forest guide: run, wait, resume";
        Require(stage.porterGuide != null, "Porter guide missing");
        Require(!Point(stage, Story.Action.WarehousePath).CanInteract &&
            !Point(stage, Story.Action.Mounds).CanInteract && !Point(stage, Story.Action.MotherMound).CanInteract, "Investigation unlocked before following guide");
        var guide = stage.porterGuide;
        var actor = guide.transform;
        var animator = guide.GetComponent<Animator>();
        Vector3 start = actor.position;
        yield return Use(stage, Story.Action.GuidePorter);
        yield return DriveUntil(stage, () => stage.home.openingFinished && GameFlag.Has(Story.GuideStarted));
        yield return Until(() => animator.GetBool("IsMoving") && Vector2.Distance(actor.position, start) > .1f);
        yield return Until(() => !animator.GetBool("IsMoving"));
        Vector3 waiting = actor.position;
        float pauseUntil = Time.time + .25f;
        yield return Until(() => Time.time >= pauseUntil);
        Require(Vector2.Distance(actor.position, waiting) < .08f && !GameFlag.Has(Story.GuideArrived),
            "Guide moved while player was out of range or completed before following");
        while (!GameFlag.Has(Story.GuideArrived))
        {
            Place(stage.home, actor.position + Vector3.down * .85f);
            yield return null;
        }
        yield return DriveUntil(stage, () => stage.home.openingFinished && GameFlag.Has(Story.WitnessHeard));
        Require(!animator.GetBool("IsMoving") && Point(stage, Story.Action.GuidePorter).CanInteract &&
            string.IsNullOrEmpty(stage.objective.text) && !GameFlag.Has(Story.Confirmed),
            "Guide did not stop, HUD was not quiet, or examination was skipped");
        Debug.Log("[Stage 5 test] OK: guide moves, waits, resumes and stops for testimony");

        step = "Forest soil";
        yield return Use(stage, Story.Action.Mounds);
        yield return DriveUntil(stage, () => stage.home.openingFinished);
        Require(GameFlag.Has(Story.FatherRemembered) && !GameFlag.Has(Story.MotherRemembered) &&
            !Point(stage, Story.Action.WarehousePath).CanInteract, "One grave opened the warehouse path");
        var graveUi = UnityEngine.Object.FindAnyObjectByType<CultivationPresentation>();
        yield return Until(() => graveUi.hudGroup.alpha > .4f);
        Require(graveUi.title.text.Contains("還有一座墳墓"), "Missing subtle first-grave guidance");

        // Reload with only one grave journaled. The guide must remain at the end and must
        // not restart the testimony when the player visits the clearing again.
        SceneManager.LoadScene(Story.ForestScene);
        yield return null;
        stage = Current();
        yield return WaitForControl(stage);
        Require(GameFlag.Has(Story.FatherRemembered) && !GameFlag.Has(Story.MotherRemembered) &&
            GameFlag.Has(Story.WitnessHeard) && !stage.home.dialogueRoot.activeInHierarchy &&
            string.IsNullOrEmpty(stage.objective.text), "Partial grave progress or quiet HUD was lost");

        yield return Use(stage, Story.Action.MotherMound);
        yield return WaitForControl(stage);
        Require(GameFlag.Has(Story.MotherRemembered) && !GameFlag.Has(Story.Confirmed) &&
            string.IsNullOrEmpty(stage.objective.text) && stage.home.player.enabled &&
            Point(stage, Story.Action.WarehousePath).CanInteract, "Second grave forced a departure or did not uncover the path");
        graveUi = UnityEngine.Object.FindAnyObjectByType<CultivationPresentation>();
        yield return Until(() => graveUi.hudGroup.alpha > .4f);
        Require(graveUi.description.text.Contains("東側小路") && !graveUi.description.text.Contains("糧倉"),
            "Missing calm departure guidance");
        yield return Until(() => graveUi.hudGroup.alpha == 0f);
        Require(stage.home.player.enabled && !GameFlag.Has(Story.Confirmed), "Waiting at the graves forced departure");
        yield return Use(stage, Story.Action.Mounds);
        yield return DriveUntil(stage, () => stage.home.openingFinished);
        Require(graveUi.hudGroup.alpha == 0f, "Revisiting the same grave repeated the hint");
        yield return Use(stage, Story.Action.GuidePorter);
        yield return DriveUntil(stage, () => stage.home.openingFinished);
        Require(!GameFlag.Has(Story.Confirmed), "Rechecking a grave or talking to the guide advanced the story");
        yield return Use(stage, Story.Action.WarehousePath);
        yield return DriveUntil(stage, () => GameFlag.Has(Story.Confirmed));
        yield return Until(() => SceneManager.GetActiveScene().name == Story.WarehouseScene);
        stage = Current();
        yield return WaitForControl(stage);
        CheckArrival(stage);
        Debug.Log("[Stage 5 test] OK: testimony, examination and warehouse load");

        step = "Notice first, return, then door";
        yield return Use(stage, Story.Action.Notice);
        yield return DriveUntil(stage, () => stage.home.openingFinished);
        Require(GameFlag.Has(Story.NoticeChecked) && !GameFlag.Has(Story.DoorChecked) &&
            !GameFlag.Has(Story.Completed), "Ending advanced with only one clue");
        yield return Use(stage, Story.Action.Back);
        yield return Until(() => SceneManager.GetActiveScene().name == Story.ForestScene);
        stage = Current();
        yield return WaitForControl(stage);
        Require(GameFlag.Has(Story.Confirmed) && GameFlag.Has(Story.GuideArrived) &&
            Point(stage, Story.Action.GuidePorter).CanInteract && !stage.home.dialogueRoot.activeInHierarchy,
            "Forest replayed guide or lost progress");
        yield return Use(stage, Story.Action.WarehousePath);
        yield return Until(() => SceneManager.GetActiveScene().name == Story.WarehouseScene);
        stage = Current();
        yield return WaitForControl(stage);
        Require(GameFlag.Has(Story.NoticeChecked) && stage.objective.text.Contains("告示 已調查"), "Notice did not persist across scenes");
        yield return Use(stage, Story.Action.Door);
        yield return DriveUntil(stage, () => GameFlag.Has(Story.Completed));
        yield return Until(() => stage.home.openingFinished && stage.transition.fadePanel.alpha == 0);
        Require(GameFlag.Has(Story.DoorChecked) && stage.transition.titleGroup.alpha == 0 &&
            stage.points.All(point => !point.CanInteract) &&
            stage.home.interactionPoints.Any(point => point.warehouseStory != null && point.CanInteract) &&
            SceneManager.GetActiveScene().name == Story.WarehouseScene,
            "Warehouse story handoff failed or showed a stage title");
    }

    private static Story Current() => UnityEngine.Object.FindFirstObjectByType<Story>();
    private static NewHomeInteractionPoint Point(Story stage, Story.Action action) =>
        stage.points.Single(point => point.truthAction == action);

    private static void CheckArrival(Story stage)
    {
        var player = stage.home.player;
        var camera = Camera.main;
        Require(camera != null, "Main camera missing");
        Require(player.GetComponent<SpriteRenderer>().enabled, "Player sprite disabled");
        Require(stage.world.activeInHierarchy && player.enabled, "Stage world or player movement disabled");
        var viewport = camera.WorldToViewportPoint(player.transform.position);
        Require(viewport.z > 0 && viewport.x > 0 && viewport.x < 1 && viewport.y > 0 && viewport.y < 1,
            "Spawn outside camera");
        foreach (var collider in stage.world.GetComponentsInChildren<Collider2D>())
            Require(!collider.OverlapPoint(player.transform.position), "Spawn inside " + collider.name);
    }

    private static IEnumerator WaitForControl(Story stage)
    {
        Require(stage != null && stage.home != null, "Scene controller missing");
        yield return DriveUntil(stage, () => stage.home.openingFinished && stage.home.player.enabled &&
            stage.transition.fadePanel.alpha == 0);
    }

    private static IEnumerator Until(Func<bool> condition)
    {
        while (!condition()) yield return null;
    }

    private static IEnumerator DriveUntil(Story stage, Func<bool> condition)
    {
        while (!condition())
        {
            if (stage.home.dialogueRoot.activeInHierarchy) yield return Press(Key.Space);
            else yield return null;
        }
    }

    private static IEnumerator Use(Story stage, Story.Action action)
    {
        var point = Point(stage, action);
        Require(point.CanInteract, "Unavailable action " + action);
        Place(stage.home, point.transform.position);
        yield return NextFrames(3);
        Require(stage.home.prompt.CurrentTarget == point.transform, "Prompt targeted another object for " + action);
        if (action == Story.Action.Mounds || action == Story.Action.MotherMound)
        {
            var presentation = UnityEngine.Object.FindAnyObjectByType<CultivationPresentation>();
            Require(presentation != null && presentation.promptGroup.alpha > 0 &&
                string.IsNullOrEmpty(stage.objective.text), "The quiet HUD also hid the selected grave prompt");
        }
        if (action == Story.Action.WarehousePath && !GameFlag.Has(Story.Confirmed))
        {
            var presentation = UnityEngine.Object.FindAnyObjectByType<CultivationPresentation>();
            Require(presentation.actionText.text == "離開林邊", "Incorrect F action at forest exit");
        }
        yield return Press(Key.F);
    }

    private static void Place(NewHomeSceneController home, Vector3 position)
    {
        home.player.transform.position = position;
        var body = home.player.GetComponent<Rigidbody2D>();
        body.position = position;
        body.linearVelocity = Vector2.zero;
        Physics2D.SyncTransforms();
    }

    private static IEnumerator Press(Key key)
    {
        keyboard.MakeCurrent();
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
        yield return NextFrames(2);
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        yield return NextFrames(4);
    }

    private static IEnumerator NextFrames(int count)
    {
        int target = Time.frameCount + count;
        while (Time.frameCount < target) yield return null;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
