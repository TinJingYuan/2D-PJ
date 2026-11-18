using UnityEngine;
using UnityEngine.InputSystem;

public class QuitGame : MonoBehaviour
{
    void Update()
    {
        var keys = Keyboard.current;
        if (keys != null && keys.ctrlKey.isPressed && keys.qKey.wasPressedThisFrame)
        {
            QuitGameNow();
        }
    }

    void QuitGameNow()
    {
        Debug.Log("離開遊戲");

        #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
        #else
        Application.Quit();
        #endif
    }
}