using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class DialogueChoicePanel : MonoBehaviour
{
    [SerializeField] private Button[] buttons;
    [SerializeField] private TextMeshProUGUI[] labels;

    private Action<int> onSelected;
    private int optionCount;
    private int openedFrame;

    public void Open(DialogueTextController.ReplyOption[] options, Action<int> select)
    {
        optionCount = options.Length;
        for (int i = 0; i < buttons.Length; i++)
        {
            bool available = i < optionCount;
            if (available)
                labels[i].text = options[i].answer;
            buttons[i].gameObject.SetActive(available);
        }

        onSelected = select;
        openedFrame = Time.frameCount;
        gameObject.SetActive(true);
        EventSystem.current?.SetSelectedGameObject(null);
    }

    public void Select(int index)
    {
        if (!isActiveAndEnabled || Time.frameCount == openedFrame || index < 0 || index >= optionCount)
            return;

        var select = onSelected;
        Close();
        select?.Invoke(index);
    }

    public void Close()
    {
        onSelected = null;
        gameObject.SetActive(false);
    }

    private void OnDisable() => onSelected = null;
}
