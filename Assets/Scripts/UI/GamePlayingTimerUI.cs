using TMPro;
using UnityEngine;

public sealed class GamePlayingTimerUI : MonoBehaviour
{
    [SerializeField] private TMP_Text timer;

    private int displayedSeconds = -1;

    private void LateUpdate()
    {
        GameManager game = GameManager.Instance;

        if (game.IsGamePaused()) return;

        int elapsed = Mathf.FloorToInt(game.GetGamePlayingTimer());

        if (displayedSeconds == elapsed) return;

        displayedSeconds = elapsed;
        timer.text = $"{elapsed / 60:00}:{elapsed % 60:00}";
    }
}
