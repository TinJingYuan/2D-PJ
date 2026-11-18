using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class PhysicalForegroundValidation
{
    private const string Armed = "RedDust.PhysicalForegroundValidation";
    private static Keyboard keyboard;
    private static int phase;
    private static double deadline;
    private static float started, initialY;
    private static PlayerMovement player;
    private static Collider2D obstacle;
    private static SpriteRenderer art;

    static PhysicalForegroundValidation()
    {
        EditorApplication.update += Tick;
        EditorApplication.playModeStateChanged += state =>
        {
            if (state != PlayModeStateChange.EnteredEditMode) return;
            SessionState.EraseBool(Armed);
            phase = 0;
            keyboard = null;
        };
    }

    [MenuItem("Tools/RedDust/Story/Validate House and Bed Collision")]
    private static void Run()
    {
        if (!OfficeInfiltrationSetup.PrepareDebugStart("Assets/Scenes/New Home.unity", 1)) return;
        SessionState.SetBool(Armed, true);
        EditorApplication.isPlaying = true;
    }

    private static void Tick()
    {
        if (!EditorApplication.isPlaying || EditorApplication.isPaused ||
            !SessionState.GetBool(Armed, false)) return;

        try
        {
            if (keyboard == null)
            {
                Require(NewGameBootstrap.IsStage4DebugSession, "Isolated debug session missing");
                keyboard = InputSystem.AddDevice<Keyboard>();
                deadline = EditorApplication.timeSinceStartup + 30;
            }
            Require(EditorApplication.timeSinceStartup < deadline, "Timed out in phase " + phase);
            if (phase == 0)
            {
                var stage = UnityEngine.Object.FindAnyObjectByType<TruthInvestigationController>();
                if (stage == null || !stage.home.openingFinished || !stage.home.player.enabled) return;
                player = stage.home.player;
                art = GameObject.Find("Residence_Hut_Art").GetComponent<SpriteRenderer>();
                obstacle = art.GetComponent<Collider2D>();
                BeginApproach();
            }
            else if (phase == 1 && Time.unscaledTime - started > 1)
            {
                VerifyFront("New Home residence");
                LaborDayProgress.Woke = true;
                phase = 2;
                SceneManager.LoadScene("New Home Morning");
            }
            else if (phase == 2 && SceneManager.GetActiveScene().name == "New Home Morning")
            {
                player = UnityEngine.Object.FindAnyObjectByType<PlayerMovement>();
                if (player == null || !player.enabled || !player.GetComponent<Rigidbody2D>().simulated) return;
                art = GameObject.Find("NewHome_Bed_Art").GetComponent<SpriteRenderer>();
                obstacle = art.transform.parent.GetComponent<Collider2D>();
                BeginApproach();
            }
            else if (phase == 3 && Time.unscaledTime - started > 1)
            {
                VerifyFront("New Home Morning bed");
                Finish("[Physical foreground] PASS: movement stopped at house and bed; player rendered in front.", false);
            }
        }
        catch (Exception ex)
        {
            Finish("[Physical foreground] FAIL: " + ex.Message, true);
        }
    }

    private static void BeginApproach()
    {
        Require(obstacle != null && obstacle.enabled && !obstacle.isTrigger, "Solid footprint missing");
        var bounds = obstacle.bounds;
        var position = new Vector2(bounds.center.x, bounds.min.y - 1.2f);
        var body = player.GetComponent<Rigidbody2D>();
        player.transform.position = position;
        body.position = position;
        body.linearVelocity = Vector2.zero;
        Physics2D.SyncTransforms();
        initialY = position.y;
        started = Time.unscaledTime;
        phase++;
        keyboard.MakeCurrent();
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
    }

    private static void VerifyFront(string name)
    {
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        var body = player.GetComponent<Collider2D>();
        var separation = body.Distance(obstacle);
        var sprite = player.GetComponent<SpriteRenderer>();
        Require(player.transform.position.y > initialY + .35f &&
            body.bounds.center.y < obstacle.bounds.min.y &&
            separation.distance > -.06f && separation.distance < .12f,
            name + " did not stop at the physical edge");
        Require(sprite.sortingLayerID == art.sortingLayerID && sprite.sortingOrder > art.sortingOrder,
            name + " still draws over the player at its front");
        Debug.Log("[Physical foreground] OK: " + name);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static void Finish(string message, bool failed)
    {
        SessionState.EraseBool(Armed);
        if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
        keyboard = null;
        if (failed) Debug.LogError(message);
        else Debug.Log(message);
        EditorApplication.isPlaying = false;
    }
}
