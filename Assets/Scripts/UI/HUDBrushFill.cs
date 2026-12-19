using UnityEngine;
using UnityEngine.UI;

// Remember the original texture region so repeated fills never stretch the paint.
internal sealed class HUDBrushFill
{
    private readonly RawImage brush;
    private readonly Rect fullUV;
    private readonly float fullWidth;

    public HUDBrushFill(RawImage brush)
    {
        this.brush = brush;
        fullUV = brush.uvRect;
        fullWidth = brush.rectTransform.sizeDelta.x;
    }

    public void SetFill(float amount)
    {
        amount = Mathf.Clamp01(amount);
        brush.enabled = amount > 0f;

        if (!brush.enabled) return;

        Rect uv = fullUV;
        uv.width *= amount;
        brush.uvRect = uv;

        brush.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, fullWidth * amount);
    }
}
