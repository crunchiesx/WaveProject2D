using System;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public sealed class JournalBook
{
    [SerializeField] private RawImage spread;
    [SerializeField] private Texture2D paper;
    [SerializeField] private Texture2D blankPage;

    private const float TurnDuration = 0.39f;
    private const float MarkDuration = 0.17f;

    // Regions of the existing HUD paper texture, in Unity UV coordinates.
    private static readonly Rect Circle = new(792f / 1254, 40f / 1254, 457f / 1254, 312f / 1254);
    private static readonly Rect Brush = new(0.005f, 0.53f, 0.987f, 0.125f);

    private RectTransform Book => spread.rectTransform;

    private CanvasGroup controls;
    private RawImage left;
    private RawImage right;
    private RawImage ring;
    private RawImage arrow;
    private RectTransform selected;
    private AudioSource audio;
    private AudioClip pageTurn;
    private Action afterTurn;
    private float elapsed;
    private float inkTime;
    private Vector2 lastSize;
    private bool closing;

    public void Initialize(AudioClip clip)
    {
        pageTurn = clip;
        audio = Book.gameObject.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        controls = Book.gameObject.AddComponent<CanvasGroup>();

        foreach (Button button in Book.GetComponentsInChildren<Button>())
        {
            button.gameObject.AddComponent<JournalChoice>().Highlight = Highlight;
        }

        ring = Overlay("Red pencil", paper, Circle, Vector2.zero, Vector2.one);
        arrow = Overlay("Pointer", paper, Brush, Vector2.zero, new Vector2(54, 10));
        AddArrowTip(34);
        AddArrowTip(-34);

        // These halves share the printed texture. Only draw them during a turn.
        left = CreateLeaf("Left page", 0, 1);
        right = CreateLeaf("Right page", 0.5f, 0);
    }

    private RawImage CreateLeaf(string name, float u, float pivot)
    {
        RawImage leaf = Overlay(name, spread.texture, new Rect(u, 0, 0.5f, 1),
            Vector2.zero, new Vector2(768, 1024));

        leaf.rectTransform.pivot = new Vector2(pivot, 0.5f);
        leaf.gameObject.SetActive(false);
        return leaf;
    }

    public void CoverExit()
    {
        Rect blankGrid = new(882f / 1536, 520f / 1024, 103f / 1536, 103f / 1024);
        Overlay("Blank paper", spread.texture, blankGrid, new Vector2(380, -264), new Vector2(211, 103));
    }

    public RawImage Overlay(string name, Texture texture, Rect uv, Vector2 position, Vector2 size)
    {
        GameObject layer = new(name, typeof(RectTransform), typeof(RawImage));
        layer.layer = Book.gameObject.layer;
        RawImage image = layer.GetComponent<RawImage>();
        image.rectTransform.SetParent(Book, false);
        image.rectTransform.anchoredPosition = position;
        image.rectTransform.sizeDelta = size;
        image.texture = texture;
        image.uvRect = uv;
        image.raycastTarget = false;
        return image;
    }

    private void AddArrowTip(float angle)
    {
        RawImage tip = Overlay("Tip", paper, Brush, Vector2.zero, new Vector2(29, 9));
        tip.rectTransform.SetParent(arrow.transform, false);
        tip.rectTransform.pivot = new Vector2(1, 0.5f);
        tip.rectTransform.anchoredPosition = new Vector2(26, 0);
        tip.rectTransform.localRotation = Quaternion.Euler(0, 0, angle);
    }

    public void Open(Button initialChoice)
    {
        afterTurn = null;
        selected = null;
        Highlight((RectTransform)initialChoice.transform);
        FitToCanvas();
        BeginTurn(false);
    }

    public void TurnToOptions(Action onComplete)
    {
        if (closing) return;

        afterTurn = onComplete;
        BeginTurn(true);
    }

    private void BeginTurn(bool close)
    {
        closing = close;
        elapsed = 0;
        controls.interactable = false;
        controls.blocksRaycasts = false;
        spread.enabled = false;
        ring.enabled = false;
        arrow.gameObject.SetActive(false);
        left.gameObject.SetActive(true);
        right.gameObject.SetActive(true);
        SetPrintedSide(left, 0);
        SetPrintedSide(right, 0.5f);
        (closing ? right : left).transform.SetAsLastSibling();

        audio.pitch = close ? 1.06f : 1f;
        PlayPage();
        AnimateTurn(0);
    }

    private void PlayPage()
    {
        float volume = SoundManager.Instance ? SoundManager.Instance.GetSoundVolume() : 1f;
        audio.PlayOneShot(pageTurn, volume * 0.65f);
    }

    public void Tick()
    {
        if (((RectTransform)Book.parent).rect.size != lastSize) FitToCanvas();

        if (elapsed < TurnDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            AnimateTurn(Mathf.Clamp01(elapsed / TurnDuration));
            if (elapsed >= TurnDuration) FinishTurn();
            return;
        }

        if (inkTime < MarkDuration)
        {
            inkTime += Time.unscaledDeltaTime;
            DrawMark(Mathf.SmoothStep(0, 1, inkTime / MarkDuration));
        }
    }

    private void FitToCanvas()
    {
        lastSize = ((RectTransform)Book.parent).rect.size;
        FitSpread(Book, lastSize);
    }

    public static void FitSpread(RectTransform spread, Vector2 available)
    {
        float scale = Mathf.Min(available.x / spread.rect.width * 0.95f,
            available.y / spread.rect.height * 0.82f);
        spread.localScale = Vector3.one * scale;
    }

    private void SetPrintedSide(RawImage leaf, float start)
    {
        leaf.texture = spread.texture;
        leaf.uvRect = new Rect(start, 0, 0.5f, 1);
        leaf.rectTransform.localScale = Vector3.one;
        leaf.color = Color.white;
    }

    private void AnimateTurn(float progress)
    {
        float open = closing ? 1 - progress : progress;
        float angle = Mathf.SmoothStep(0, 1, open) * Mathf.PI;
        float width = Mathf.Cos(angle);
        float lift = Mathf.Sin(angle);

        // The binding stays fixed. The moving leaf briefly passes edge-on.
        RawImage moving = closing ? right : left;
        if (width > 0)
        {
            // Use the unprinted part of the countdown note for the reverse side.
            moving.texture = blankPage;
            moving.uvRect = new Rect(0.32f, 0.25f, 0.36f, 0.48f);
        }
        else if (moving.texture != spread.texture)
        {
            SetPrintedSide(moving, closing ? 0.5f : 0);
        }

        moving.rectTransform.localScale = new Vector3(-width, 1 + lift * 0.055f, 1);
        moving.color = Color.Lerp(Color.white, new Color(0.46f, 0.31f, 0.22f), lift);
        controls.alpha = Mathf.SmoothStep(0, 1, open * 4);
        Book.anchoredPosition = new Vector2(0, -45 * (1 - open));
    }

    private void FinishTurn()
    {
        if (closing)
        {
            afterTurn?.Invoke();
            afterTurn = null;
            return;
        }

        left.gameObject.SetActive(false);
        right.gameObject.SetActive(false);
        spread.enabled = true;
        controls.interactable = true;
        controls.blocksRaycasts = true;
        ring.enabled = true;
        arrow.gameObject.SetActive(true);
        selected.GetComponent<Button>().Select();
        DrawMark(0);
    }

    private void Highlight(RectTransform choice)
    {
        if (selected == choice) return;

        selected = choice;
        inkTime = 0;
        arrow.rectTransform.anchoredPosition = choice.anchoredPosition
            - Vector2.right * (choice.sizeDelta.x * 0.5f + 10);
        DrawMark(0);
    }

    private void DrawMark(float fraction)
    {
        float width = selected.sizeDelta.x;
        ring.rectTransform.sizeDelta = new Vector2(width * fraction, selected.sizeDelta.y * 1.23f);
        ring.rectTransform.anchoredPosition = selected.anchoredPosition
            - Vector2.right * (width * (1 - fraction) * 0.5f);
        ring.uvRect = new Rect(Circle.x, Circle.y, Circle.width * fraction, Circle.height);
        arrow.rectTransform.localScale = Vector3.one * fraction;
    }
}
