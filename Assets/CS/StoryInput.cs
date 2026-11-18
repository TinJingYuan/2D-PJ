using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

internal static class StoryInput
{
    public const string ContinueHint = "Space 下一句";
    private static int interactionFrame = -1, readingFrame = -1, modalFrame = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() => interactionFrame = readingFrame = modalFrame = -1;

    public static bool WorldBlocked => modalFrame == Time.frameCount || DialogueTextController.IsVisible ||
        IllustratedStoryPlayer.HasActiveStory;
    public static bool InteractHeld => !WorldBlocked && Keyboard.current?.fKey.isPressed == true;

    public static void BlockWorldForFrame() => modalFrame = Time.frameCount;

    public static bool TryInteract() => !WorldBlocked && Take(Keyboard.current?.fKey, ref interactionFrame);
    public static bool TryAdvance() => Take(Keyboard.current?.spaceKey, ref readingFrame);
    public static bool TryCancel() => Take(Keyboard.current?.escapeKey, ref readingFrame);

    public static bool TryChoose(int optionCount, out int selected)
    {
        selected = -1;
        var keyboard = Keyboard.current;
        if (keyboard == null || readingFrame == Time.frameCount) return false;
        if (optionCount > 0 && Take(keyboard.digit1Key, ref readingFrame)) selected = 0;
        else if (optionCount > 1 && Take(keyboard.digit2Key, ref readingFrame)) selected = 1;
        else if (optionCount > 2 && Take(keyboard.digit3Key, ref readingFrame)) selected = 2;
        return selected >= 0;
    }

    public static IEnumerator WaitForAdvance()
    {
        yield return null;
        while (!TryAdvance()) yield return null;
    }

    private static bool Take(ButtonControl key, ref int usedFrame)
    {
        if (usedFrame == Time.frameCount || key?.wasPressedThisFrame != true) return false;
        usedFrame = Time.frameCount;
        return true;
    }
}
