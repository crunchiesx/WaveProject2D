using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GameOverUI : MonoBehaviour
{
    [SerializeField] private Button restartButton;
    [SerializeField] private Button mainMenuButton;

    [Space]
    [SerializeField] private TextMeshProUGUI timeAliveText;
    [SerializeField] private TextMeshProUGUI enemiesKilledText;

    [Space]
    [SerializeField, Min(0f)] private float showDelay = 1f;

    [Header("Journal")]
    [SerializeField] private JournalBook journal;
    [SerializeField] private AudioClip pageTurn;

    private void Awake()
    {
        journal.Initialize(pageTurn);

        restartButton.onClick.AddListener(() =>
        {
            SceneLoader.LoadScene(SceneLoader.Scene.GameScene);
        });

        mainMenuButton.onClick.AddListener(() =>
        {
            SceneLoader.LoadScene(SceneLoader.Scene.MainMenuScene);
        });
    }

    private void Start()
    {
        GameManager.Instance.OnStateChanged += GameManager_OnStateChanged;

        Hide();
    }

    private async void GameManager_OnStateChanged(object sender, EventArgs e)
    {
        if (!GameManager.Instance.IsGameOver())
        {
            Hide();
            return;
        }

        // Delay only the panel while the death animation finishes.
        await Awaitable.WaitForSecondsAsync(showDelay, destroyCancellationToken);

        if (!GameManager.Instance.IsGameOver()) return;

        SetText();
        Show();
    }

    private void SetText()
    {
        float timer = GameManager.Instance.GetGamePlayingTimer();
        int minutes = Mathf.FloorToInt(timer / 60f);
        int seconds = Mathf.FloorToInt(timer % 60f);

        timeAliveText.text = string.Format("{0}:{1:00}", minutes, seconds);
        enemiesKilledText.text = GameManager.Instance.GetEnemiesKilled().ToString();
    }

    private void Update() => journal.Tick();

    private void Show()
    {
        gameObject.SetActive(true);
        journal.Open(restartButton);
    }

    private void Hide() => gameObject.SetActive(false);
}
