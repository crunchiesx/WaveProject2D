using System;
using UnityEngine;
using UnityEngine.UI;

#if UNITY_EDITOR
using UnityEditor;
#endif

public class PauseUI : MonoBehaviour
{
    [Header("Buttons")]
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button optionsButton;
    [SerializeField] private Button mainMenuButton;
    [SerializeField] private Button exitButton;

    [Header("References")]
    [SerializeField] private OptionsUI optionsUI;

    [Header("Journal")]
    [SerializeField] private JournalBook journal;
    [SerializeField] private AudioClip pageTurn;
    [SerializeField] private Texture2D stains;

    private RawImage cheek;
    private RawImage scarf;
    private RawImage shoulder;

    private void Awake()
    {
        journal.Initialize(pageTurn);

        cheek = AddStain("Cheek", -348, 104, 72);
        scarf = AddStain("Scarf", -340, 42, 154);
        shoulder = AddStain("Shoulder", -491, -193, 300);
        scarf.rectTransform.localRotation = Quaternion.Euler(0, 0, -68);

        resumeButton.onClick.AddListener(() =>
        {
            GameManager.Instance.TogglePauseGame();
        });
        restartButton.onClick.AddListener(() =>
        {
            SceneLoader.LoadScene(SceneLoader.Scene.GameScene);
        });
        optionsButton.onClick.AddListener(() =>
        {
            journal.TurnToOptions(OpenOptions);
        });
        mainMenuButton.onClick.AddListener(() =>
        {
            SceneLoader.LoadScene(SceneLoader.Scene.MainMenuScene);
        });

        if (Application.platform != RuntimePlatform.WebGLPlayer)
        {
            exitButton.onClick.AddListener(() =>
            {
#if UNITY_EDITOR
                EditorApplication.ExitPlaymode();
#else
                Application.Quit();
#endif
            });
        }
        else
        {
            exitButton.gameObject.SetActive(false);
            journal.CoverExit();
        }
    }

    private void OpenOptions()
    {
        Hide();
        optionsUI.Show(Show);
    }

    private RawImage AddStain(string label, float x, float y, float size)
    {
        Rect stain = new Rect(944f / 1254, 24f / 1254, 286f / 1254, 290f / 1254);
        return journal.Overlay(label, stains, stain, new Vector2(x, y), Vector2.one * size);
    }

    private void UpdatePortrait()
    {
        Damageable health = Player.Instance.GetPlayerDamageable();
        float ratio = (float)health.GetCurrentHealth() / Mathf.Max(1, health.GetMaxHealth());

        cheek.enabled = ratio <= 0.75f;
        scarf.enabled = ratio <= 0.5f;
        shoulder.enabled = ratio <= 0.25f;
    }

    private void Start()
    {
        GameManager.Instance.OnGamePaused += GameManager_OnGamePaused;
        GameManager.Instance.OnGameUnPaused += GameManager_OnGameUnPaused;

        Hide();
    }

    private void GameManager_OnGamePaused(object sender, EventArgs e) => Show();
    private void GameManager_OnGameUnPaused(object sender, EventArgs e) => Hide();

    private void Update() => journal.Tick();

    private void Show()
    {
        gameObject.SetActive(true);
        UpdatePortrait();
        journal.Open(resumeButton);
    }

    private void Hide() => gameObject.SetActive(false);
}
