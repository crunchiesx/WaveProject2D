using System;
using UnityEngine;

// Keep this component on the active root so it can show the HUD after the countdown.
[DefaultExecutionOrder(100)]
public sealed class JournalHUD : MonoBehaviour
{
    [SerializeField] private GameObject content;

    private GameManager game;

    private void Start()
    {
        game = GameManager.Instance;
        game.OnStateChanged += OnGameStateChanged;

        RefreshVisibility();
    }

    private void OnDestroy()
    {
        if (game) game.OnStateChanged -= OnGameStateChanged;
    }

    private void OnGameStateChanged(object sender, EventArgs e) => RefreshVisibility();

    private void RefreshVisibility()
    {
        content.SetActive(game.IsGamePlaying());
    }
}
