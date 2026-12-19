using System;
using TMPro;
using UnityEngine;

public class CountdownToStartUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI countdownTimerText;

    private const float FlipDuration = 0.25f;

    private RectTransform note;
    private int targetNumber;
    private int visibleNumber;
    private float elapsed;

    private void Awake()
    {
        note = (RectTransform)transform;
    }

    private void Start()
    {
        GameManager.Instance.OnStateChanged += GameManager_OnStateChanged;
        gameObject.SetActive(false);
    }

    private void GameManager_OnStateChanged(object sender, EventArgs e)
    {
        bool counting = GameManager.Instance.IsCountdownToStartActive();
        gameObject.SetActive(counting);

        if (counting)
        {
            visibleNumber = 0;
            TurnPage(CurrentNumber());
        }
    }

    private static int CurrentNumber()
    {
        return Mathf.Max(1, Mathf.CeilToInt(GameManager.Instance.GetCountdownToStartTimer()));
    }

    private void TurnPage(int number)
    {
        targetNumber = number;
        elapsed = visibleNumber == 0 ? FlipDuration * 0.5f : 0;
        AnimateNote();
    }

    private void Update()
    {
        int number = CurrentNumber();
        if (number != targetNumber) TurnPage(number);
        if (elapsed >= FlipDuration) return;

        elapsed += Time.deltaTime;
        AnimateNote();
    }

    private void AnimateNote()
    {
        float progress = Mathf.Clamp01(elapsed / FlipDuration);

        // Swap the ink only when the page is edge-on at the rings.
        if (progress >= 0.5f && visibleNumber != targetNumber)
        {
            visibleNumber = targetNumber;
            countdownTimerText.SetText("{0}", (float)visibleNumber);
        }

        float height = Mathf.Abs(Mathf.Cos(progress * Mathf.PI));
        note.localScale = new Vector3(1 + (1 - height) * 0.06f, height, 1);
    }
}
