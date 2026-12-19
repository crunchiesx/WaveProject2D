using System;
using UnityEngine;
using UnityEngine.EventSystems;

public sealed class JournalChoice : MonoBehaviour, IPointerEnterHandler, ISelectHandler
{
    public Action<RectTransform> Highlight { private get; set; }

    public void OnPointerEnter(PointerEventData eventData) => Highlight((RectTransform)transform);

    public void OnSelect(BaseEventData eventData) => Highlight((RectTransform)transform);
}
