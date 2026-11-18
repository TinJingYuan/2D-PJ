using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class GameStartMenu : MonoBehaviour
{
    [SerializeField] private Button continueButton;
    [SerializeField] private Button newGameButton;
    [SerializeField] private Button cancelButton;
    [SerializeField] private TMP_Text newGameLabel;
    [SerializeField] private TMP_Text message;

    private bool confirming, loading;

    private void Start()
    {
        continueButton.onClick.AddListener(Continue);
        newGameButton.onClick.AddListener(NewGame);
        cancelButton.onClick.AddListener(Refresh);
        Refresh();
    }

    private void Refresh()
    {
        confirming = false;
        continueButton.interactable = NewGameBootstrap.CanContinue;
        newGameLabel.text = "開始新遊戲";
        message.text = continueButton.interactable ? "從上次的場景與任務進度繼續。" : "";
        cancelButton.gameObject.SetActive(false);
    }

    private void Continue()
    {
        if (loading) return;
        loading = true;
        NewGameBootstrap.Continue();
    }

    private void NewGame()
    {
        if (loading) return;
        if (!confirming && NewGameBootstrap.HasSavedProgress)
        {
            confirming = true;
            newGameLabel.text = "確認開始新遊戲";
            message.text = "開始新遊戲會重置目前的故事進度。";
            continueButton.interactable = false;
            cancelButton.gameObject.SetActive(true);
            return;
        }

        loading = true;
        NewGameBootstrap.StartNewGame();
    }
}
