using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LUO.GameFramework
{
    // The preview accepts horizontal drags and clicks on its two arrows.
    public sealed class LuoPreviewCarousel : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private Action previous, next;
        private Vector2 start;
        private TMP_Text counter;
        private bool dragged;

        public void Bind(Action back, Action forward, int index, int count)
        {
            previous = back; next = forward;
            if (counter == null) counter = transform.Find("Counter").GetComponent<TMP_Text>();
            counter.text = $"{index + 1} / {count}";
            transform.Find("Left").GetComponent<Graphic>().color = back != null ? LuoApprovedMenuView.White : LuoApprovedMenuView.Disabled;
            transform.Find("Right").GetComponent<Graphic>().color = forward != null ? LuoApprovedMenuView.White : LuoApprovedMenuView.Disabled;
            gameObject.SetActive(count > 1 && (back != null || forward != null));
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (dragged) { dragged = false; return; }
            var rect = (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, e.position, e.pressEventCamera, out var p)) return;
            float x = (p.x - rect.rect.xMin) / rect.rect.width;
            if (x < .12f) previous?.Invoke();
            else if (x > .88f) next?.Invoke();
        }
        public void OnBeginDrag(PointerEventData e) { start = e.position; dragged = true; }
        public void OnDrag(PointerEventData e) { }
        public void OnEndDrag(PointerEventData e)
        {
            float distance = e.position.x - start.x;
            if (Mathf.Abs(distance) > 40) { if (distance > 0) previous?.Invoke(); else next?.Invoke(); }
            dragged = false;
        }
    }
}
